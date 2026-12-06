#nullable enable
using System;
using System.Collections.Generic;
using System.Windows;
using DS4Windows.UI.Services;
using Xunit;

namespace DS4WindowsTests
{
    /// <summary>
    /// トレイ操作時のウィンドウ前面化（<see cref="WindowActivationHelper"/>）の振る舞いを検証する。
    /// 通常表示の背面復帰、最小化からの復元、最大化の維持、および Windows のフォアグラウンドロックで
    /// <see cref="Window.Activate"/> が通らなかった場合の <c>Topmost</c> 一時切替と元の状態の復元を確認する。
    /// </summary>
    public class WindowActivationHelperTests
    {
        [Fact]
        public void VisibleNormalWindowBehindOthers_ActivatesWithoutChangingStateOrTopmost()
        {
            var probe = new FakeWindowProbe { Visible = true, State = WindowState.Normal, ActivateSucceeds = true };

            WindowActivationHelper.RestoreAndBringToFront(probe.ToOps());

            Assert.Equal(new[] { "Activate" }, probe.Calls);
            Assert.Equal(WindowState.Normal, probe.State);
            Assert.False(probe.Topmost);
        }

        [Fact]
        public void VisibleNormalWindow_WhenActivateBlockedByForegroundLock_TogglesTopmostAndRetriesActivate()
        {
            var probe = new FakeWindowProbe { Visible = true, State = WindowState.Normal, ActivateSucceeds = false };

            WindowActivationHelper.RestoreAndBringToFront(probe.ToOps());

            Assert.Equal(
                new[] { "Activate", "Topmost=True", "Topmost=False", "Activate" },
                probe.Calls);
            Assert.False(probe.Topmost);
        }

        [Fact]
        public void HiddenMinimizedWindow_ShowsRestoresAndActivates()
        {
            var probe = new FakeWindowProbe { Visible = false, State = WindowState.Minimized, ActivateSucceeds = true };

            WindowActivationHelper.RestoreAndBringToFront(probe.ToOps(), forceShow: true);

            Assert.Equal(
                new[] { "Show", "State=Normal", "Activate" },
                probe.Calls);
            Assert.True(probe.Visible);
            Assert.Equal(WindowState.Normal, probe.State);
        }

        [Fact]
        public void MaximizedWindowBehindOthers_KeepsMaximizedStateAndActivates()
        {
            var probe = new FakeWindowProbe { Visible = true, State = WindowState.Maximized, ActivateSucceeds = true };

            WindowActivationHelper.RestoreAndBringToFront(probe.ToOps());

            Assert.Equal(new[] { "Activate" }, probe.Calls);
            Assert.Equal(WindowState.Maximized, probe.State);
        }

        [Fact]
        public void AlreadyTopmostWindow_PreservesTopmostWhenFallbackRuns()
        {
            var probe = new FakeWindowProbe
            {
                Visible = true,
                State = WindowState.Normal,
                Topmost = true,
                ActivateSucceeds = false,
            };

            WindowActivationHelper.RestoreAndBringToFront(probe.ToOps());

            Assert.Equal(
                new[] { "Activate", "Topmost=True", "Topmost=True", "Activate" },
                probe.Calls);
            Assert.True(probe.Topmost);
        }

        [Fact]
        public void NullWindow_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => WindowActivationHelper.RestoreAndBringToFront((Window)null!));
        }

        private sealed class FakeWindowProbe
        {
            public bool Visible { get; set; }
            public WindowState State { get; set; }
            public bool Topmost { get; set; }
            public bool ActivateSucceeds { get; set; }
            public bool Active { get; set; }
            public List<string> Calls { get; } = new List<string>();

            public WindowActivationHelper.WindowActivationOps ToOps()
            {
                return new WindowActivationHelper.WindowActivationOps
                {
                    IsVisible = () => Visible,
                    Show = () =>
                    {
                        Visible = true;
                        Calls.Add("Show");
                    },
                    GetWindowState = () => State,
                    SetWindowState = state =>
                    {
                        State = state;
                        Calls.Add($"State={state}");
                    },
                    GetTopmost = () => Topmost,
                    SetTopmost = value =>
                    {
                        Topmost = value;
                        Calls.Add($"Topmost={value}");
                    },
                    Activate = () =>
                    {
                        Calls.Add("Activate");
                        Active = ActivateSucceeds;
                        return ActivateSucceeds;
                    },
                    IsActive = () => Active,
                };
            }
        }
    }
}
