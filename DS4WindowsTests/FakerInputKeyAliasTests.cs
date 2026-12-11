#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using DS4Windows.Core.Abstractions;
using DS4Windows.Core.Logging;
using DS4Windows.Core.Model;
using DS4Windows.Core.Persistence;
using DS4Windows.Core.Platform;
using DS4Windows.Core.Settings;
using DS4Windows.Output.Kbm;
using DS4Windows.Processing.Abstractions;
using DS4Windows.Processing.Actions;
using DS4Windows.Processing.Services.Devices;
using DS4Windows.Processing.Services.Slots;
using Xunit;

namespace DS4WindowsTests
{
    /// <summary>
    /// <see cref="FakerInputMapping"/> 環境における <see cref="KeyOutputAction"/> の二重変換防止と、
    /// <see cref="ProfileApplicationService"/> 適用時の <c>RefreshActionAlias</c> 実行を検証する回帰テスト。
    /// </summary>
    [Collection(SharedHostStateCollection.Name)]
    public sealed class FakerInputKeyAliasTests : IDisposable
    {
        private const int Slot = 0;

        private sealed class RecordingDispatcher : ISyntheticDispatcher
        {
            public List<(string Kind, ushort LogicalKey, uint NativeKey)> Events { get; } = new List<(string, ushort, uint)>();

            public uint ResolveNativeKey(ushort kvpKey) => kvpKey;

            public void SendPress(int device, ushort kvpKey, uint nativeKey, bool useScanCode, IVirtualKBM? handler = null)
                => Events.Add(("Press", kvpKey, nativeKey));

            public void SendRelease(int device, ushort kvpKey, uint nativeKey, bool useScanCode, IVirtualKBM? handler = null)
                => Events.Add(("Release", kvpKey, nativeKey));

            public void ResetKeyTiming(int device, ushort kvpKey) { }
        }

        private sealed class StubOutputContext : IOutputContext
        {
            public int Device { get; init; }
            public IVirtualKBM? OutputHandler { get; init; }
            public IFrameOutput? Frame => null;
            public bool EndFrameRequested => false;
            public void RequestEndFrame() { }
        }

        private readonly VirtualKBMMapping _originalMapping;
        private readonly string _dir;
        private readonly string _originalAppData;

        public FakerInputKeyAliasTests()
        {
            _dir = Path.Combine(Path.GetTempPath(), "FakerAliasTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(_dir, "Profiles"));
            _originalAppData = TestGlobals.AppDataPath;
            TestGlobals.AppDataPath = _dir;

            DS4Windows.Composition.AppHost.CreateHost();
            TestHost.InitializeRuntime();
            _originalMapping = TestGlobals.ProfileSettingsServiceInstance.OutputKBMMapping;
        }

        public void Dispose()
        {
            TestGlobals.ProfileSettingsServiceInstance.OutputKBMMapping = _originalMapping;
            TestGlobals.AppDataPath = _originalAppData;
            try { Directory.Delete(_dir, true); } catch { }
        }

        private static FakerInputMapping CreateFakerMapping()
        {
            var mapping = new FakerInputMapping();
            mapping.PopulateConstants();
            mapping.PopulateMappings();
            return mapping;
        }

        private const uint HidKeyX = 27;       // USB HID Usage ID for X (0x1B == VK_ESCAPE)
        private const uint HidKeyE = 8;        // USB HID Usage ID for E (0x08 == VK_BACK)
        private const uint HidKeyF = 9;        // USB HID Usage ID for F (0x09 == VK_TAB)
        private const uint HidKeyJ = 13;       // USB HID Usage ID for J (0x0D == VK_RETURN)
        private const uint HidKeyQ = 20;       // USB HID Usage ID for Q (0x14 == VK_CAPITAL)
        private const uint HidKeyNumber3 = 32; // USB HID Usage ID for 3 (0x20 == VK_SPACE)

        [Theory]
        [InlineData((ushort)0x58, HidKeyX)]       // X: HID 27 == VK_ESCAPE（二重変換すると Escape 41 に化けていた）
        [InlineData((ushort)0x45, HidKeyE)]       // E: HID 8  == VK_BACK
        [InlineData((ushort)0x46, HidKeyF)]       // F: HID 9  == VK_TAB
        [InlineData((ushort)0x4A, HidKeyJ)]       // J: HID 13 == VK_RETURN
        [InlineData((ushort)0x51, HidKeyQ)]       // Q: HID 20 == VK_CAPITAL
        [InlineData((ushort)0x33, HidKeyNumber3)] // 3: HID 32 == VK_SPACE
        public void KeyOutputAction_WithFakerInputAlias_DoesNotDoubleConvert(ushort vk, uint expectedHidKey)
        {
            var settings = TestGlobals.ProfileSettingsServiceInstance;
            var fakerMapping = CreateFakerMapping();
            settings.OutputKBMMapping = fakerMapping;

            var dcs = new DS4ControlSettings(DS4Controls.Cross);
            dcs.actionType = DS4ControlSettings.ActionType.Key;
            dcs.action.actionKey = vk;
            settings.RefreshActionAlias(dcs);
            Assert.Equal(expectedHidKey, dcs.action.actionAlias);

            Assert.True(ControlAssignmentInterpreter.TryInterpretKey(dcs, out KeyBindingValues values));
            Assert.Equal(expectedHidKey, values.AliasKey);

            var dispatcher = new RecordingDispatcher();
            var manager = TestActions.Manager;
            var registry = new KeyButtonControllerRegistry(
                new DefaultKeyButtonActionControllerFactory(new DefaultControllerRegistry(), manager, dispatcher, new ManualTimeProvider()),
                new DefaultControllerRegistry(), manager, dispatcher, new ManualTimeProvider());
            var sa = new SpecialAction($"Synthetic_Key_0_{vk}", "Cross", "Key", vk.ToString(), 0, "");
            var action = new KeyOutputAction(sa, values, settings, manager, registry);
            var ctx = new StubOutputContext { Device = 0, OutputHandler = new MockVirtualKBM() };

            action.Execute(ctx);
            action.Stop(ctx);

            Assert.Equal(2, dispatcher.Events.Count);
            Assert.Equal(("Press", vk, expectedHidKey), dispatcher.Events[0]);
            Assert.Equal(("Release", vk, expectedHidKey), dispatcher.Events[1]);
        }

        [Fact]
        public void KeyOutputAction_WithZeroAlias_ResolvesViaFakerInputMapping()
        {
            var settings = TestGlobals.ProfileSettingsServiceInstance;
            settings.OutputKBMMapping = CreateFakerMapping();

            var dispatcher = new RecordingDispatcher();
            var manager = TestActions.Manager;
            var registry = new KeyButtonControllerRegistry(
                new DefaultKeyButtonActionControllerFactory(new DefaultControllerRegistry(), manager, dispatcher, new ManualTimeProvider()),
                new DefaultControllerRegistry(), manager, dispatcher, new ManualTimeProvider());
            var sa = new SpecialAction("SA_Key_X", "Cross", "Key", "88", 0, "");
            var values = new KeyBindingValues(logicalKey: 0x58, scanCode: false, toggle: false, aliasKey: 0);
            var action = new KeyOutputAction(sa, values, settings, manager, registry);
            var ctx = new StubOutputContext { Device = 0, OutputHandler = new MockVirtualKBM() };

            action.Execute(ctx);
            action.Stop(ctx);

            Assert.Equal(2, dispatcher.Events.Count);
            Assert.Equal(("Press", (ushort)0x58, HidKeyX), dispatcher.Events[0]);
            Assert.Equal(("Release", (ushort)0x58, HidKeyX), dispatcher.Events[1]);
        }

        [Fact]
        public void ProfileApplicationService_RefreshesActionAliases_OnProfileApply()
        {
            var settings = TestGlobals.ProfileSettingsServiceInstance;
            var target = TestHost.GetService<IProfileLoadTarget>();
            var repo = TestRepositoryFactory.CreateProfileRepository(settings);
            var service = TestRepositoryFactory.CreateProfileApplicationService(settings, target, repo, new EnvironmentService());

            string origPath = repo.ProfilePath[Slot];
            string origOlder = repo.OlderProfilePath[Slot];
            string origSelected = repo.SelectedProfile[Slot];
            var crossSetting = settings.GetDS4CSetting(Slot, DS4Controls.Cross)!;
            var origActionType = crossSetting.actionType;
            int origActionKey = crossSetting.action.actionKey;
            uint origActionAlias = crossSetting.action.actionAlias;
            const string profileName = "FakerAliasApplyTest";
            try
            {
                // まず SendInputMapping で X キーを割り当ててプロファイル保存する
                settings.OutputKBMMapping = new SendInputMapping();
                crossSetting.actionType = DS4ControlSettings.ActionType.Key;
                crossSetting.action.actionKey = 0x58; // VK_X
                settings.RefreshActionAlias(crossSetting);
                Assert.Equal(0x58u, crossSetting.action.actionAlias);
                Assert.True(TestRepositoryFactory.CreateLegacyProfileXml().SaveProfile(Slot, profileName));

                // OutputKBMMapping を FakerInputMapping へ切り替え、古い actionAlias の状態で適用する
                settings.OutputKBMMapping = CreateFakerMapping();
                crossSetting.action.actionAlias = 999;

                Assert.True(service.ApplyProfileWithoutHalt(Slot, profileName, isTemp: false, launchProgram: false, ProfileChangeSource.Manual, "prolog"));

                DS4ControlSettings applied = settings.GetDS4CSetting(Slot, DS4Controls.Cross)!;
                Assert.Equal(DS4ControlSettings.ActionType.Key, applied.actionType);
                Assert.Equal(0x58, applied.action.actionKey);
                Assert.Equal(HidKeyX, applied.action.actionAlias);
            }
            finally
            {
                crossSetting.actionType = origActionType;
                crossSetting.action.actionKey = origActionKey;
                crossSetting.action.actionAlias = origActionAlias;
                TestHost.GetService<IActionRegistry>().Clear(Slot);
                repo.ProfilePath[Slot] = origPath;
                repo.OlderProfilePath[Slot] = origOlder;
                repo.SelectedProfile[Slot] = origSelected;
                settings.SetUseTempProfile(Slot, false);
                settings.SetTempProfileName(Slot, string.Empty);
            }
        }
    }
}
