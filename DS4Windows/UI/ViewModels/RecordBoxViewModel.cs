/*
DS4Windows
Copyright (C) 2023  Travis Nickles

This program is free software: you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation, either version 3 of the License, or
(at your option) any later version.

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with this program.  If not, see <https://www.gnu.org/licenses/>.
*/

using DS4Windows.Processing.Macro;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using DS4Windows.Core.Abstractions;
using DS4Windows.Core.Model;
using DS4Windows.Core.Logging;
using DS4Windows.Core.Settings;
using DS4Windows.UI.Abstractions;
using DS4Windows.Processing.Abstractions;

namespace DS4Windows.UI.ViewModels
{
    public partial class RecordBoxViewModel : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
    {
        private bool controlsEnabled = true;

        /// <summary>記録中でない（編集の操作を受け付ける）か。記録中は、一覧・保存・プリセットなどの操作を止める。画面の <c>IsEnabled</c> に結ぶ。</summary>
        public bool ControlsEnabled
        {
            get => controlsEnabled;
            set => SetProperty(ref controlsEnabled, value);
        }

        private Stopwatch sw = new Stopwatch();
        private int deviceNum;
        public int DeviceNum { get => deviceNum; }

        private DS4ControlSettings settings;
        public DS4ControlSettings Settings { get => settings; }

        private bool recordDelays;
        public bool RecordDelays { get => recordDelays; set => SetProperty(ref recordDelays, value); }

        // 繰り返し（Execute Mode）と Scan Code は、共通の MacroPlaybackOptions に持つ
        private MacroPlaybackOptions playbackOptions;
        public MacroPlaybackOptions PlaybackOptions { get => playbackOptions; }

        private bool recording;
        public bool Recording
        {
            get => recording;
            set
            {
                if (SetProperty(ref recording, value))
                {
                    UpdateRecordButtonText();
                }
            }
        }

        private string recordButtonText = "Record";
        /// <summary>記録ボタンの表示文言。記録中は "Stop"、非記録中は "Record" または "Record Before {ステップ名}"。</summary>
        public string RecordButtonText
        {
            get => recordButtonText;
            private set => SetProperty(ref recordButtonText, value);
        }

        /// <summary>現在の記録状態と選択行に合わせて <see cref="RecordButtonText"/> を更新する。</summary>
        public void UpdateRecordButtonText(bool showSelectedStep = true)
        {
            if (recording)
            {
                RecordButtonText = "Stop";
            }
            else if (showSelectedStep && macroStepIndex >= 0 && macroStepIndex < macroSteps.Count)
            {
                RecordButtonText = $"Record Before {macroSteps[macroStepIndex].Step.Name}";
            }
            else
            {
                RecordButtonText = "Record";
            }
        }

        private bool recordMouseMovement;
        /// <summary>記録中に、ほかのウィンドウの上も含めて、マウスの移動とボタンを記録する。</summary>
        public bool RecordMouseMovement
        {
            get => recordMouseMovement;
            set => SetProperty(ref recordMouseMovement, value);
        }

        private bool recordMoveBeforeClickOnly;
        /// <summary>マウス移動の記録で、通常の移動は記録せずボタンの押下・離上の直前のみ移動を記録する。</summary>
        public bool RecordMoveBeforeClickOnly
        {
            get => recordMoveBeforeClickOnly;
            set => SetProperty(ref recordMoveBeforeClickOnly, value);
        }

        /// <summary>記録する座標の基準。0＝画面の座標、1＝ポインターの下のウィンドウ内の座標（<see cref="MacroPointerMoveMode"/> と同じ番号）。</summary>
        public int PointerRecordModeIndex { get; set; }


        private int appendIndex = -1;

        private object _colLockobj = new object();
        private ObservableCollection<MacroStepItem> macroSteps =
            new ObservableCollection<MacroStepItem>();
        public ObservableCollection<MacroStepItem> MacroSteps { get => macroSteps; }

        private int macroStepIndex;
        public int MacroStepIndex
        {
            get => macroStepIndex;
            set
            {
                if (macroStepIndex == value) return;
                macroStepIndex = value;
                OnPropertyChanged(nameof(MacroStepIndex));
                UpdateRecordButtonText();
                MacroStepIndexChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        public event EventHandler? MacroStepIndexChanged;
        public Stopwatch Sw { get => sw; }
        public int AppendIndex { get => appendIndex; set => SetProperty(ref appendIndex, value); }
        public int EditMacroIndex { get => editMacroIndex; set => SetProperty(ref editMacroIndex, value); }
        public Dictionary<int, bool> KeysdownMap { get => keysdownMap; }
        public static HashSet<int> KeydownOverrides { get => keydownOverrides!; }   // 最初の RecordBoxViewModel の生成で作られる

        private int editMacroIndex = -1;
        /// <summary>
        /// (Output value, active bool)
        /// </summary>
        private Dictionary<int, bool> keysdownMap = new Dictionary<int, bool>();
        private static HashSet<int>? keydownOverrides;

        private Dictionary<int, bool> ds4InputMap = new Dictionary<int, bool>();

        public bool Repeatable { get => playbackOptions.Repeatable; }

        /// <summary>
        /// Cached initial profile mode set for Touchpad.
        /// Needed to revert output control to Touchpad later
        /// </summary>
        private TouchpadOutMode oldTouchpadMode = TouchpadOutMode.None;
        /// <summary>
        /// 記録中の Passthru を実機（targetDevice）に設定したか。設定した場合だけ元に戻す
        /// </summary>
        private bool touchpadModeOverridden;
        private readonly IProfileSettingsService profileSettingsService;
        // スロット数の上限は、静的な ControlService.CURRENT_DS4_CONTROLLER_LIMIT ではなく、注入された環境サービスから読む
        private readonly IEnvironmentService environmentService;
        private readonly IMacroRecordingState macroRecording;
        // マクロのプリセットを置くフォルダ（プリセットの選択の初期位置）。null は指定なし（単体テスト）
        private readonly Func<string>? macrosFolder;

        // 設定の読み書き先（DeviceNum＝編集スロット）とは別に、ライトバーのプレビューと
        // 記録中のタッチパッド Passthru で実際に使うコントローラーのスロット番号を持つ。-1 は「実機なし」。
        //
        private readonly int targetDevice;
        public int TargetDevice { get => targetDevice; }

        /// <summary>
        /// 実機（targetDevice）が指定され、かつ有効なコントローラースロットの範囲内であるか。
        /// </summary>
        private bool HasTargetDevice =>
            targetDevice >= 0 && targetDevice < environmentService.ControllerSlotLimit;

        // ライトバーの強制表示の状態
        private readonly DS4Windows.Core.Model.LightbarOverrides _lightbar;
        private readonly IDialogService dialogs;

        public RecordBoxViewModel(DS4Windows.Core.Model.LightbarOverrides lightbar, int deviceNum, DS4ControlSettings controlSettings, bool repeatable,
            IProfileSettingsService profileSettingsService,
            IEnvironmentService environmentService,
            IMacroRecordingState macroRecording,
            int targetDevice = -1,
            IDialogService? dialogs = null,
            DS4Windows.UI.Abstractions.IUiDispatcher? uiDispatcher = null,
            Func<string>? macrosFolder = null,
            DS4Windows.UI.Abstractions.IImageResourceLookup? imageResources = null)
        {
            this.dialogs = dialogs!;   // 窓口は、窓を使う操作のときだけ渡される（一覧の読み書きだけなら省略できる）
            this.macrosFolder = macrosFolder;
            _lightbar = lightbar ?? throw new System.ArgumentNullException(nameof(lightbar));
            ArgumentNullException.ThrowIfNull(environmentService);
            this.environmentService = environmentService;
            this.targetDevice = targetDevice;
            ArgumentNullException.ThrowIfNull(profileSettingsService);
            this.profileSettingsService = profileSettingsService;
            // Program.rootHub への後退を廃止。ControlService は EditorWindowFactory から渡す。
            // null は「コントローラーを持たない」（単体テスト）を表し、記録中の入力の取り込み（ProcessDS4Tick）だけが使う。
            this.macroRecording = macroRecording;

            if (keydownOverrides == null)
            {
                CreateKeyDownOverrides();
            }

            this.deviceNum = deviceNum;
            settings = controlSettings;
            playbackOptions = MacroPlaybackOptions.FromKeyType(settings.keyType, repeatable);

            if (settings.actionType == DS4ControlSettings.ActionType.Macro)
            {
                LoadMacro();
            }

            uiDispatcher?.EnableCollectionSynchronization(macroSteps, _colLockobj);

            // By default RECORD button appends new steps. User must select (click) an existing step to insert new steps in front of the selected step
            this.MacroStepIndex = -1;

            MacroStepItem.CacheImgLocations(imageResources);

            // Temporarily use Passthru mode for Touchpad. Store old TouchOutMode.
            // Don't conflict Touchpad Click with default output Mouse button controls
            // 対象は実機（targetDevice）のタッチパッド。編集スロットの設定は変えない。
            // 実機なし（-1）の場合は何もしない
            if (HasTargetDevice)
            {
                oldTouchpadMode = this.profileSettingsService.ForSlot(targetDevice).Touchpad.OutputMode;
                this.profileSettingsService.ForSlot(targetDevice).Touchpad.OutputMode = TouchpadOutMode.Passthru;
                touchpadModeOverridden = true;
            }
        }

        private void CreateKeyDownOverrides()
        {
            keydownOverrides = new HashSet<int>()
            {
                44,
            };
        }

        /// <summary>編集中のプロファイルの Emulated Controller。ボタン系のステップの表記（Xbox／DS4）を決める。</summary>
        public OutContType MacroOutType => profileSettingsService.ForSlot(deviceNum).Output.OutContType;

        /// <summary>記録中か。画面が記録の開始・終了で切り替える。マクロの入力の取り込みと他の画面（割り当ての実行）が、この状態を見る。</summary>
        public void SetMacroRecordingActive(bool active)
        {
            if (macroRecording != null) macroRecording.IsRecording = active;
        }

        /// <summary>マウス移動の記録が上限に達したことを知らせる。</summary>
        public void NotifyMoveRecordLimitReached(int maxSteps)
        {
            dialogs.ShowMessage(AppLogger.UserText("RecordBox.MoveRecordLimitReached", maxSteps), null, DialogIcon.None);
        }

        public void InsertMacroStep(int index, MacroStep step)
        {
            MacroStepItem item = new MacroStepItem(step);
            macroSteps.Insert(index, item);
        }

        // ライトバー強制色のプレビューは、編集スロット（DeviceNum）ではなく実機（targetDevice）に対して行う
        public void StartForcedColor(DS4Color color)
        {
            if (HasTargetDevice)
            {
                _lightbar.forcedColor[targetDevice] = color;
                _lightbar.forcedFlash[targetDevice] = 0;
                _lightbar.forcelight[targetDevice] = true;
            }
        }

        public void EndForcedColor()
        {
            if (HasTargetDevice)
            {
                _lightbar.forcedColor[targetDevice] = new DS4Color(0, 0, 0);
                _lightbar.forcedFlash[targetDevice] = 0;
                _lightbar.forcelight[targetDevice] = false;
            }
        }

        public void UpdateForcedColor(DS4Color color)
        {
            if (HasTargetDevice)
            {
                _lightbar.forcedColor[targetDevice] = color;
                _lightbar.forcedFlash[targetDevice] = 0;
                _lightbar.forcelight[targetDevice] = true;
            }
        }

        public void ProcessDS4Tick()
        {
            if (macroRecording != null && macroRecording.CanReadInput)
            {
                for (DS4Controls dc = DS4Controls.LXNeg; dc < DS4Controls.Mute; dc++)
                {
                    int macroValue = DS4ControlNames.macroDS4Values[dc];
                    ds4InputMap.TryGetValue((int)dc, out bool isdown);
                    keysdownMap.TryGetValue(macroValue, out bool outputExists);
                    if (!isdown && macroRecording.IsPressed(dc))
                    {
                        MacroStep step = new MacroStep(macroValue, MacroParser.InputName(macroValue, MacroOutType),
                                MacroStep.StepType.ActDown, MacroStep.StepOutput.Button);
                        AddMacroStep(step);
                        ds4InputMap.Add((int)dc, true);
                        if (!outputExists)
                        {
                            keysdownMap.Add(macroValue, true);
                        }
                    }
                    else if (isdown && !macroRecording.IsPressed(dc))
                    {
                        MacroStep step = new MacroStep(macroValue, MacroParser.InputName(macroValue, MacroOutType),
                                MacroStep.StepType.ActUp, MacroStep.StepOutput.Button);
                        AddMacroStep(step);
                        ds4InputMap.Remove((int)dc);
                        if (outputExists)
                        {
                            keysdownMap.Remove(macroValue);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Revert any necessary outside 
        /// </summary>
        public void RevertControlsSettings()
        {
            // コンストラクタで実機（targetDevice）に Passthru を設定した場合だけ元に戻す。
            // Save と Cancel の両方から呼ばれ得るため、2 回目以降は何もしない
            if (touchpadModeOverridden)
            {
                profileSettingsService.ForSlot(targetDevice).Touchpad.OutputMode = oldTouchpadMode;
                touchpadModeOverridden = false;
            }
            oldTouchpadMode = TouchpadOutMode.None;
        }
    }
}