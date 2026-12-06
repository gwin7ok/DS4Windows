#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media.Imaging;
using System.Xml.Linq;
using DS4Windows.Core.Model;
using DS4Windows.Core.Platform;
using DS4Windows.Core.Profiles;
using DS4Windows.Core.Settings;
using DS4Windows.Processing.Abstractions;
using DS4Windows.UI.Abstractions;
using DS4Windows.UI.Services;
using DS4Windows.UI.ViewModels;
using H.NotifyIcon;
using H.NotifyIcon.Core;
using Xunit;

namespace DS4WindowsTests
{
    /// <summary>
    /// システムトレイのツールチップが OS 標準ツールチップ（<c>UseStandardTooltip</c>＝<c>NIF_SHOWTIP</c>）を使い
    /// WPF の独自ポップアップ（<c>TrayToolTip</c>）を使わないこと、埋め込み <c>.ico</c> が
    /// <c>H.NotifyIcon.Wpf</c> の <c>ToIconAsync</c> で解決できること、および切断・バッテリー更新が
    /// UI スレッドへディスパッチされることを検証する。
    /// </summary>
    public class TrayIconStandardTooltipTests
    {
        [Fact]
        public void TrayIcon_DefaultsToStandardTooltip_AndUpdatesTooltipText()
        {
            using var trayIcon = new TrayIcon();

            Assert.True(trayIcon.UseStandardTooltip);

            trayIcon.UpdateToolTip("DS4Windows v4.4.0\n1: USB 100%");

            Assert.True(trayIcon.UseStandardTooltip);
            Assert.Equal("DS4Windows v4.4.0\n1: USB 100%", trayIcon.ToolTip);
        }

        [Fact]
        public void MainWindowXaml_NotifyIcon_UsesToolTipTextWithoutCustomTrayToolTip()
        {
            XDocument? doc = XamlTestHelper.Load("DS4Windows/UI/MainWindow.xaml");
            if (doc == null) return;

            XElement notifyIcon = XamlTestHelper.FindByName(doc, "notifyIcon");

            Assert.Equal("TaskbarIcon", notifyIcon.Name.LocalName);
            Assert.False(string.IsNullOrWhiteSpace(XamlTestHelper.Attr(notifyIcon, "ToolTipText")));
            Assert.Null(XamlTestHelper.Attr(notifyIcon, "TrayToolTip"));
            Assert.Null(XamlTestHelper.PropertyElement(notifyIcon, "TrayToolTip"));
        }

        [Fact]
        public void TrayIconResources_AllIcoPaths_ResolveViaHNotifyIconToIconAsync()
        {
            WpfPanelTestRunner.Run(() =>
            {
                foreach (string resourcePath in TrayIconResources.iconChoiceResources.Values.Distinct(StringComparer.Ordinal))
                {
                    var uri = new Uri("pack://application:,,," + resourcePath, UriKind.Absolute);
                    BitmapFrame frame = BitmapFrame.Create(uri);
                    using System.Drawing.Icon resolved = frame.ToIconAsync().GetAwaiter().GetResult();

                    Assert.NotNull(resolved);
                    Assert.NotEqual(IntPtr.Zero, resolved.Handle);
                }
            });
        }

        [Fact]
        public void TrayIconViewModel_CurrentDevRemoval_DispatchesTooltipUpdateToUiThread()
        {
            var slotView = new FakeSlotView { ConnectionType = ConnectionType.USB, Battery = 90 };
            var slotQuery = new FakeSlotQuery(new[] { new ControllerSlotEntry(0, slotView) });
            var dispatcher = new RecordingUiDispatcher();
            var vm = new TrayIconViewModel(
                slotQuery,
                new FakeServiceLifecycle(),
                new ProfileList(new PathService()),
                TestRepositoryFactory.CreateAppearanceSettingsService(),
                TestRepositoryFactory.CreateProfileRepository(),
                new EnvironmentService(),
                new PathService(),
                dispatcher);

            Assert.Contains("1: USB 90%", vm.TooltipText);
            Assert.Empty(dispatcher.Pending);

            slotView.RaiseRemoval();

            Assert.Single(dispatcher.Pending);
            Assert.Contains("1: USB 90%", vm.TooltipText);

            dispatcher.FlushAll();

            Assert.DoesNotContain("1: USB 90%", vm.TooltipText);
        }

        [Fact]
        public void TrayIconViewModel_UpdateTrayBattery_DispatchesIconUpdateToUiThread()
        {
            var appearance = TestRepositoryFactory.CreateAppearanceSettingsService();
            var dispatcher = new RecordingUiDispatcher();
            var vm = new TrayIconViewModel(
                new FakeSlotQuery(Array.Empty<ControllerSlotEntry>()),
                new FakeServiceLifecycle(),
                new ProfileList(new PathService()),
                appearance,
                TestRepositoryFactory.CreateProfileRepository(),
                new EnvironmentService(),
                new PathService(),
                dispatcher);

            string initialIcon = vm.IconSource;
            Assert.Empty(dispatcher.Pending);

            appearance.InvokeBatteryChanged(55);

            Assert.Single(dispatcher.Pending);
            Assert.Equal(initialIcon, vm.IconSource);

            dispatcher.FlushAll();

            Assert.EndsWith("/50.ico", vm.IconSource);
        }

        private sealed class RecordingUiDispatcher : IUiDispatcher
        {
            public Queue<Action> Pending { get; } = new Queue<Action>();

            public bool CheckAccess() => false;

            public void Invoke(Action action) => action();

            public void BeginInvoke(Action action) => Pending.Enqueue(action);

            public void BeginInvokeIdle(Action action) => Pending.Enqueue(action);

            public void EnableCollectionSynchronization(IEnumerable collection, object lockObject) { }

            public void EnableCollectionSynchronization(IEnumerable collection, object context, Action<Action, bool> accessCallback) { }

            public void FlushAll()
            {
                while (Pending.Count > 0)
                {
                    Pending.Dequeue()();
                }
            }
        }

        private sealed class FakeSlotQuery : IControllerSlotQuery
        {
            private readonly IReadOnlyList<ControllerSlotEntry> _entries;

            public FakeSlotQuery(IReadOnlyList<ControllerSlotEntry> entries)
            {
                _entries = entries;
            }

            public int SlotCount => _entries.Count;

            public IControllerSlotView? GetSlot(int slot)
                => slot >= 0 && slot < _entries.Count ? _entries[slot].View : null;

            public IReadOnlyList<ControllerSlotEntry>? Snapshot() => _entries;

            public event EventHandler<ControllerSlotChangedEventArgs>? SlotChanged { add { } remove { } }
        }

        private sealed class FakeSlotView : IControllerSlotView
        {
            public string DisplayName => "Fake";
            public string MacAddress => "00:00:00:00:00:00";
            public ConnectionType ConnectionType { get; set; } = ConnectionType.USB;
            public int Battery { get; set; }
            public bool Charging { get; set; }
            public double Latency => 0;
            public bool Synced => true;
            public bool HasValidSerial => true;
            public bool IsRemoving => false;
            public DeviceExclusiveStatus ExclusiveStatus => DeviceExclusiveStatus.Shared;
            public ControllerOptionsStore OptionsStore => throw new NotSupportedException();

            public event EventHandler? BatteryChanged { add { } remove { } }
            public event EventHandler? ChargingChanged { add { } remove { } }
            public event EventHandler? MacAddressChanged { add { } remove { } }
            public event EventHandler? SyncChange { add { } remove { } }
            public event EventHandler? Removal;

            public void RaiseRemoval() => Removal?.Invoke(this, EventArgs.Empty);

            public bool DisconnectBluetooth() => false;
            public bool DisconnectDongle() => false;
            public void QueueEvent(Action action) => action();
            public void HaltReportingRunAction(Action action) => action();
            public bool SaveControllerConfigs() => false;
        }
    }
}
