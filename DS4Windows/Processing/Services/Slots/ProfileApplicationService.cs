using System;
using System.Threading.Tasks;
using DS4Windows.Core.Abstractions;
using DS4Windows.Core.Logging;
using DS4Windows.Core.Settings;
using DS4Windows.Input;
using DS4Windows.Processing.Abstractions;

namespace DS4Windows.Processing.Services.Slots
{
    public class ProfileApplicationService : IProfileApplicationService
    {
        private readonly IProfileSettingsService _profileSettings;
        private readonly IProfileLoadTarget _control;   // 旧 Func<ControlService>（遅延解決）。プロファイル読込の鎖が使う窓口を直接受ける
        private readonly IProfileRepository _profileRepo;
        // Load Profile の切り替え先を、実行の直前に ID から現在の名前に引く。省略可（なければ、従来どおり details の名前）
        private readonly DS4Windows.Core.Abstractions.IProfileIdentityService? _profileIdentity;
        // スロット上限は、固定の 4 ではなく、環境（Windows 8 以上は 8）から取得する
        private readonly IEnvironmentService _environmentService;
        // 適用の核に必要な依存
        private readonly IProfileXmlStore _profileXmlStore;
        private readonly IProfileActionProvider _profileActionProvider;
        private readonly BackingStore _config;
        // 旧 Mapping.ClearKeyButtonControllersForDevice の静的呼び出し
        private readonly IKeyButtonControllerRegistry _keyButtonControllers;
        // 束縛の登録簿と、ビルダーの遅延解決（ビルダー → IProfileSwitcher → 本サービス、の循環を避ける）
        private readonly DS4Windows.Processing.Actions.IActionRegistry _actionRegistry;
        // 遅延取得のまま残す（意図的）。ActionBindingBuilder → IProfileSwitcher → IProfileApplicationService と循環する。
        // 再検討条件: 束縛の構築を ProfileApplicationService の外へ出したとき。許可リスト: 対応するテスト
        private readonly Func<DS4Windows.Processing.Actions.IActionBindingBuilder> _bindingBuilderProvider;
        // 旧 静的 ActionManager（ClearAllEntries／ClearDeviceState／PreallocateForProfileApply）の代わり
        private readonly DS4Windows.Processing.Actions.IManagedActionManager _actionManager;

        public ProfileApplicationService(
            IProfileSettingsService profileSettings,
            IProfileLoadTarget loadTarget,
            IProfileRepository profileRepo,
            IEnvironmentService environmentService,
            IProfileXmlStore profileXmlStore,
            IProfileActionProvider profileActionProvider,
            BackingStore config,
            IKeyButtonControllerRegistry keyButtonControllers,
            DS4Windows.Processing.Actions.IActionRegistry actionRegistry,
            Func<DS4Windows.Processing.Actions.IActionBindingBuilder> bindingBuilderProvider,
            DS4Windows.Processing.Actions.IManagedActionManager actionManager,
            DS4Windows.Core.Abstractions.IProfileIdentityService? profileIdentity = null)
        {
            ArgumentNullException.ThrowIfNull(actionManager);
            _actionManager = actionManager;
            _profileIdentity = profileIdentity;
            ArgumentNullException.ThrowIfNull(actionRegistry);
            _actionRegistry = actionRegistry;
            ArgumentNullException.ThrowIfNull(bindingBuilderProvider);
            _bindingBuilderProvider = bindingBuilderProvider;
            ArgumentNullException.ThrowIfNull(keyButtonControllers);
            _keyButtonControllers = keyButtonControllers;
            ArgumentNullException.ThrowIfNull(profileXmlStore);
            _profileXmlStore = profileXmlStore;
            ArgumentNullException.ThrowIfNull(profileActionProvider);
            _profileActionProvider = profileActionProvider;
            ArgumentNullException.ThrowIfNull(config);
            _config = config;
            ArgumentNullException.ThrowIfNull(profileSettings);
            _profileSettings = profileSettings;
            // 未使用だった依存 IDeviceStateService（フィールドを保持するだけ。234e20f9 で DI コンテナ化の途中に追加）を外した。
            ArgumentNullException.ThrowIfNull(loadTarget);
            _control = loadTarget;
            ArgumentNullException.ThrowIfNull(profileRepo);
            _profileRepo = profileRepo;
            ArgumentNullException.ThrowIfNull(environmentService);
            _environmentService = environmentService;
        }

        /// <summary>
        /// 旧 静的 <c>ActionManager.PreallocateForProfileApply</c>。適用するプロファイルのスペシャルアクションについて、
        /// 状態とコントローラーを先に作る。ログは従来のまま。
        /// </summary>
        private void PreallocateForProfileApply(int device)
        {
            try
            {
                var profileActions = _profileActionProvider.GetProfileActionNames(device);
                if (profileActions == null) return;

                foreach (var actionName in profileActions)
                {
                    try
                    {
                        var sa = _profileActionProvider.GetProfileAction(device, actionName);
                        if (sa == null) continue;

                        try { _actionManager.GetStateFor(sa, device); }
                        catch (Exception caught)
                        {
                            /* 失敗しても処理を続ける（呼び出し元に影響させない） */
                            if (AppLogger.IsDebugEnabled) AppLogger.LogDebug($"[ProfileApplicationService:83] ignored {caught.GetType().Name}: {caught.Message}");
                        }
                        try { _keyButtonControllers.GetOrCreateForAction(device, sa); }
                        catch (Exception caught)
                        {
                            /* 失敗しても処理を続ける（呼び出し元に影響させない） */
                            if (AppLogger.IsDebugEnabled) AppLogger.LogDebug($"[ProfileApplicationService:84] ignored {caught.GetType().Name}: {caught.Message}");
                        }
                    }
                    catch (Exception caught) { /* 失敗しても処理を続ける（呼び出し元に影響させない） */ if (AppLogger.IsDebugEnabled) AppLogger.LogDebug($"[ProfileApplicationService:86] ignored {caught.GetType().Name}: {caught.Message}"); }
                }

                if (AppLogger.IsTraceEnabled) AppLogger.LogTrace($"ActionManager.PreallocateForProfileApply: preallocated actions/controllers for device {device}");
            }
            catch (Exception caught) { /* 失敗しても処理を続ける（呼び出し元に影響させない） */ if (AppLogger.IsDebugEnabled) AppLogger.LogDebug($"[ProfileApplicationService:91] ignored {caught.GetType().Name}: {caught.Message}"); }
        }

        public void ApplyFromAction(int deviceIndex, SpecialAction action)
        {
            if (deviceIndex < 0 || deviceIndex >= _environmentService.ControllerSlotLimit || action == null)
                return;

            if (!HasLoadableTarget(action))
            {
                AppLogger.LogWarn($"[DI] ProfileApplicationService.ApplyFromAction: target profile of '{action.name}' is empty or deleted; nothing to do (slot {deviceIndex})");
                return;
            }

            InputDeviceCore device = (InputDeviceCore)_control.GetController(deviceIndex);   // IConfigurableDevice の実装は InputDeviceCore だけ

            // 切り替え先の名前は、ID があれば ID から引く（プロファイルの名前を変えたあとも、SA を作り直さずに、現在の名前で切り替える）
            string target = ResolveTarget(action)!;   // HasLoadableTarget が、空でない名前を確かめている

            string prolog = string.Format(DS4Windows.Properties.Resources.UsingProfile,
                (deviceIndex + 1).ToString(), target, device != null ? $"{device.Battery}" : "N/A");

            Task.Run(() =>
            {
                if (device != null)
                {
                    // C案: HaltReporting の区間内ではプロファイルメモリ適用のみを高速実行（1〜2ms以内）。
                    // 通知表示（独自ウィンドウ／トースト）は CompleteProfileApplication が発火する
                    // LogProfileChanged イベント → MainWindow.OnProfileChanged（Dispatcher.BeginInvoke で
                    // 非同期化済み）→ ShowProfileSwitchNotification の単一経路のみが担う。
                    // 仕様: 独自ウィンドウ通知チェックがONなら独自ウィンドウのみ、OFFかつ通知レベルが
                    // 「すべて」ならトーストのみを表示する排他分岐であり、ここで別途 LogToTray を
                    // 呼び足すと同一切替に対して二重表示になるため、以前あった追加呼び出しは撤去した。
                    device.HaltReportingRunAction(() =>
                    {
                        ApplyCore(deviceIndex, target, action.IsTemporaryProfileAction, true, _control,
                            ProfileChangeSource.MappingAction, prolog);
                    });
                }
                else
                {
                    ApplyCore(deviceIndex, target, action.IsTemporaryProfileAction, true, _control,
                        ProfileChangeSource.MappingAction, prolog);
                }
            });
        }

        // 切り替え先が空、または ID が引けず（プロファイルが削除された）名前でも見つからないときは、読み込めない。
        // ID のない古い SA は、判定できないため従来どおり（読み込める扱い）
        public bool HasLoadableTarget(SpecialAction action)
        {
            if (action == null) return false;

            string? target = ResolveTarget(action);
            if (string.IsNullOrWhiteSpace(target)) return false;

            if (_profileIdentity != null && !string.IsNullOrEmpty(action.profileId)
                && _profileIdentity.GetName(action.profileId) == null && _profileIdentity.GetId(target) == null)
                return false;

            return true;
        }

        // Load Profile の切り替え先。SA の切り替え先の ID（profileId）が引ければ、現在の名前を返す（details も同じ名前に直す）。
        // 引けない・ID がないときは、details の名前（従来どおり）
        public string? ResolveTarget(SpecialAction action)
        {
            if (_profileIdentity != null && !string.IsNullOrEmpty(action.profileId))
            {
                string? current = _profileIdentity.GetName(action.profileId);
                if (current != null)
                {
                    if (!string.Equals(action.details, current, StringComparison.Ordinal)) action.details = current;
                    return current;
                }
            }

            return action.details;
        }

        public bool RestoreFromAction(int deviceIndex)
        {
            if (deviceIndex < 0 || deviceIndex >= _environmentService.ControllerSlotLimit)
                return false;

            string? previousProfile = _profileRepo.OlderProfilePath[deviceIndex];
            if (string.IsNullOrWhiteSpace(previousProfile))
            {
                AppLogger.LogWarn($"[DI] ProfileApplicationService.RestoreFromAction: No OlderProfilePath for device {deviceIndex}");
                return false;
            }

            return ApplyProfile(deviceIndex, previousProfile, false, false, ProfileChangeSource.MappingAction);
        }

        public bool ApplyProfile(int deviceIndex, string profileName, bool isTemp = false,
                    bool launchProgram = false, ProfileChangeSource source = ProfileChangeSource.Manual,
                    string? prolog = null)
        {
            if (string.IsNullOrWhiteSpace(profileName))
            {
                AppLogger.LogWarn($"[DI] ProfileApplicationService.ApplyProfile FAILED: profileName is null or whitespace for slot {deviceIndex}");
                return false;
            }

            if (deviceIndex < 0 || deviceIndex >= _environmentService.ControllerSlotLimit)
            {
                AppLogger.LogWarn($"[DI] ProfileApplicationService.ApplyProfile FAILED: deviceIndex {deviceIndex} is out of bounds");
                return false;
            }

            bool success = false;
            try
            {
                InputDeviceCore device = (InputDeviceCore)_control.GetController(deviceIndex);   // IConfigurableDevice の実装は InputDeviceCore だけ

                Action applyAction = () =>
                {
                    success = ApplyCore(deviceIndex, profileName, isTemp, launchProgram,
                        _control, source, prolog);
                };

                if (device != null)
                {
                    if (source == ProfileChangeSource.MappingAction)
                    {
                        applyAction();
                    }
                    else
                    {
                        device.HaltReportingRunAction(applyAction);
                    }
                }
                else
                {
                    applyAction();
                }

                if (AppLogger.IsTraceEnabled) AppLogger.LogTrace($"[DI] ProfileApplicationService.ApplyProfile: Slot {deviceIndex}, Profile '{profileName}', isTemp={isTemp}, success={success}");
                if (!success)
                {
                    AppLogger.LogWarn($"[DI] ProfileApplicationService.ApplyProfile Result: FAILED for Slot {deviceIndex}, Profile '{profileName}', isTemp={isTemp}, source={source}");
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError($"[DI] ProfileApplicationService.ApplyProfile failed: {ex}");
                success = false;
            }

            return success;
        }

        // ---- 旧 Global.ApplyProfile／LoadProfile／CompleteProfileApplication の処理 ----
        // 手順・ログ・順序は旧 Global と同一。W4 で、呼び出し元（ProfileSlotApplier／Mapping／本サービスの既存の入口）をここへ切り替え、旧 Global の該当メンバーを削除した。
        // 静的な ActionManager／Mapping の呼び出しは、それぞれ Phase8／Phase7-Step7〜9 で解消するまで残す。

        private bool ApplyCore(int device, string profileName, bool isTemp, bool launchProgram,
            IProfileLoadTarget control, ProfileChangeSource source, string? prolog)
        {
            // Debug: ApplyProfile呼び出しログ
            string stackTrace = new System.Diagnostics.StackTrace(1, true).ToString();
            if (AppLogger.IsDebugEnabled) AppLogger.LogDebug($"ApplyProfile CALLED: device={device}, profile={profileName}, isTemp={isTemp}, source={source}");
            AppLogger.LogTrace($"ApplyProfile CallStack:\n{stackTrace}");

            bool result;

            // プロファイル読み込み
            if (isTemp)
            {
                if (AppLogger.IsDebugEnabled) AppLogger.LogDebug($"ApplyProfile: Loading TEMP profile '{profileName}' for device {device}");
                result = _profileRepo.LoadTempProfile(device, profileName, control);
            }
            else
            {
                if (AppLogger.IsDebugEnabled) AppLogger.LogDebug($"ApplyProfile: Loading NORMAL profile '{profileName}' for device {device}");
                // 通常プロファイルの場合、ProfilePathを更新してからLoadProfile
                _profileRepo.ProfilePath[device] = profileName;
                result = LoadNormalProfile(device, control);
            }

            if (result)
            {
                CompleteProfileApplication(device, profileName, isTemp, control, source, prolog);
                // 起動するプログラムは、読み込みではなく、適用の完了のあとにここで起動する（動いていれば起動しない）
                if (launchProgram) control.LaunchProfileProgram(device);
            }
            else
            {
                AppLogger.LogWarn($"ApplyProfile: Profile load FAILED for '{profileName}'");
            }

            if (AppLogger.IsDebugEnabled) AppLogger.LogDebug($"ApplyProfile COMPLETED: device={device}, profile={profileName}, result={result}");
            return result;
        }

        // 旧 Global.LoadProfile（ProfilePath[device] のプロファイルを読み込み、一時プロファイルの状態を戻す）
        private bool LoadNormalProfile(int device, IProfileLoadTarget control)
        {
            _config.loggedInvalidActions.Clear();
            bool result = _profileXmlStore.LoadProfileXml(device, control, "", true, true);
            _profileSettings.SetTempProfileName(device, string.Empty);
            _profileSettings.SetUseTempProfile(device, false);
            _profileSettings.SetTempProfileDistance(device, false);

            return result;
        }

        private void CompleteProfileApplication(int device, string profileName, bool isTemp,
            IProfileLoadTarget control, ProfileChangeSource source, string? prolog)
        {
            if (AppLogger.IsDebugEnabled) AppLogger.LogDebug($"ApplyProfile: Profile loaded successfully. Updating state...");
            _profileRepo.SelectedProfile[device] = profileName;

            if (!isTemp)
            {
                _profileRepo.OlderProfilePath[device] = profileName;
                if (AppLogger.IsDebugEnabled) AppLogger.LogDebug($"ApplyProfile: OlderProfilePath updated to '{profileName}'");
            }
            else
            {
                if (AppLogger.IsDebugEnabled) AppLogger.LogDebug($"ApplyProfile: OlderProfilePath NOT updated (isTemp=true). Current value: '{_profileRepo.OlderProfilePath[device]}'");
            }

            if (prolog == null)
            {
                InputDeviceCore ds4Device = (InputDeviceCore)control.GetController(device);   // IConfigurableDevice の実装は InputDeviceCore だけ
                string battery = ds4Device != null ? $"{ds4Device.Battery}" : "N/A";
                prolog = AppLogger.UserText("Log_Profile_NowUsing", device + 1, profileName, battery);
                AppLogger.LogUser(AppLogLevel.Info, "Log_Profile_NowUsing", device + 1, profileName, battery);
            }
            else
            {
                AppLogger.Log(AppLogLevel.Info, prolog, LogOptions.UserFacing);
            }
            if (AppLogger.IsDebugEnabled) AppLogger.LogDebug($"ApplyProfile: Calling LogProfileChanged...");
            try
            {
                AppLogger.LogProfileChanged(device, profileName, isTemp, source, prolog, DateTime.UtcNow);
            }
            catch (Exception ex)
            {
                AppLogger.LogError($"[Profile] Failed to log profile change: {ex.Message}");
            }

            if (AppLogger.IsDebugEnabled) AppLogger.LogDebug($"ApplyProfile: Raising SelectedProfileChanged event");
            _profileRepo.RaiseSelectedProfileChanged(device, profileName);

            try
            {
                try { _actionManager.ClearAllEntries(); } catch { /* 後始末・解放の失敗は無視してよい（解放済み・切断済みでも続ける） */ }
                if (AppLogger.IsDebugEnabled) AppLogger.LogDebug($"ApplyProfile: Cleared ActionManager global entries to force re-creation of Action instances for new profile");
            }
            catch (Exception ex)
            {
                AppLogger.LogWarn($"ApplyProfile: Failed to clear ActionManager entries: {ex}");
            }

            try
            {
                _keyButtonControllers.ClearForDevice(device);
                try { _actionManager.ClearDeviceState(device); } catch { /* 後始末・解放の失敗は無視してよい（解放済み・切断済みでも続ける） */ }
                if (AppLogger.IsDebugEnabled) AppLogger.LogDebug($"ApplyProfile: Cleared per-device SpecialAction controllers and ActionManager state for device {device}");
            }
            catch (Exception ex)
            {
                AppLogger.LogWarn($"ApplyProfile: Failed to clear per-device controllers: {ex}");
            }

            try { PreallocateForProfileApply(device); }
            catch (Exception caught)
            {
                /* 失敗しても処理を続ける（呼び出し元に影響させない） */
                if (AppLogger.IsDebugEnabled) AppLogger.LogDebug($"[ProfileApplicationService:360] ignored {caught.GetType().Name}: {caught.Message}");
            }

            try
            {
                bool foundToggle = false;
                bool foundPress = false;
                var profileActionNames = _profileRepo.ProfileActions[device];
                if (profileActionNames != null)
                {
                    foreach (var actionName in profileActionNames)
                    {
                        try
                        {
                            var sa = _profileActionProvider.GetProfileAction(device, actionName);
                            if (sa == null) continue;
                            if (sa.typeID == SpecialAction.ActionTypeId.Key || sa.typeID == SpecialAction.ActionTypeId.Button)
                            {
                                if (sa.KeyButtonSwitchMode.HasValue)
                                {
                                    if (sa.KeyButtonSwitchMode.Value == SpecialAction.KeyButtonSwitchModeEnum.Toggle) foundToggle = true; else foundPress = true;
                                }
                                else
                                {
                                    bool isToggle = false;
                                    try { isToggle = sa.keyType.HasFlag(DS4KeyType.Toggle); }
                                    catch (Exception caught)
                                    {
                                        /* 失敗しても処理を続ける（呼び出し元に影響させない） */
                                        if (AppLogger.IsDebugEnabled) AppLogger.LogDebug($"[ProfileApplicationService:384] ignored {caught.GetType().Name}: {caught.Message}");
                                    }
                                    if (isToggle) foundToggle = true; else foundPress = true;
                                }
                            }
                        }
                        catch (Exception caught) { /* 失敗しても処理を続ける（呼び出し元に影響させない） */ if (AppLogger.IsDebugEnabled) AppLogger.LogDebug($"[ProfileApplicationService:389] ignored {caught.GetType().Name}: {caught.Message}"); }
                        if (foundToggle && foundPress) break;
                    }
                }

                AppLogger.LogDebug("ApplyProfile: Controller activation handled per-SpecialAction SwitchMode");
            }
            catch (Exception ex)
            {
                AppLogger.LogWarn($"ApplyProfile: Controller activation check failed: {ex}");
            }

            // 後始末（掃除）の最後に、現在の OutputKBMMapping で全コントロールの actionAlias を更新してから、
            // このプロファイルの束縛を組み立てて登録簿へ差し替える。
            // 掃除の順序（ClearAllEntries → ClearForDevice → ClearDeviceState → PreallocateForProfileApply。対応するテスト）は変えない
            RefreshActionAliases(device);
            PublishBindings(device);
        }

        private void RefreshActionAliases(int device)
        {
            if (_profileSettings.OutputKBMMapping == null) return;
            var settings = _config.ds4settings[device];
            if (settings == null) return;
            for (int i = 0; i < settings.Count; i++)
            {
                _profileSettings.RefreshActionAlias(settings[i]);
            }
        }

        // 移行のスイッチは削除した。ここで差し替える束縛は、プロファイルの全種別の束縛。OnProfileApplied（適用時の抑制の集合の消去）の接続は、Step7.1 で判断する（Step5 計画書 Q4）。
        public void PublishBindings(int deviceIndex)
        {
            if (deviceIndex < 0 || deviceIndex >= _environmentService.ControllerSlotLimit)
                return;

            try
            {
                _actionRegistry.Replace(deviceIndex, _bindingBuilderProvider().Build(deviceIndex));
                if (AppLogger.IsDebugEnabled) AppLogger.LogDebug($"[DI] ProfileApplicationService.PublishBindings: replaced the bindings of device {deviceIndex}");
            }
            catch (Exception ex)
            {
                // Q5＝A: 組み立ての失敗で、プロファイルの適用を失敗にしない。そのデバイスの束縛は空にする
                AppLogger.LogError($"[DI] ProfileApplicationService.PublishBindings FAILED for device {deviceIndex}: {ex.Message}");
                try { _actionRegistry.Clear(deviceIndex); } catch { /* 後始末・解放の失敗は無視してよい（解放済み・切断済みでも続ける） */ }
            }
        }

        /// <summary>
        /// 入力の読み取りを一時停止（Halt）せずに適用する。接続処理中など、呼び出し元がすでに停止している経路で使う。
        /// </summary>
        public bool ApplyProfileWithoutHalt(int deviceIndex, string profileName, bool isTemp = false,
                    bool launchProgram = false, ProfileChangeSource source = ProfileChangeSource.Manual,
                    string? prolog = null)
        {
            if (string.IsNullOrWhiteSpace(profileName))
            {
                AppLogger.LogWarn($"[DI] ProfileApplicationService.ApplyProfileWithoutHalt FAILED: profileName is null or whitespace for slot {deviceIndex}");
                return false;
            }

            if (deviceIndex < 0 || deviceIndex >= _environmentService.ControllerSlotLimit)
            {
                AppLogger.LogWarn($"[DI] ProfileApplicationService.ApplyProfileWithoutHalt FAILED: deviceIndex {deviceIndex} is out of bounds");
                return false;
            }

            return ApplyCore(deviceIndex, profileName, isTemp, launchProgram, _control, source, prolog);
        }

    }
}