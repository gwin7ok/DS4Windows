#nullable enable
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using DS4Windows.Core.Settings;
using DS4Windows.UI;
using DS4Windows.UI.Controls;
using DS4Windows.UI.ViewModels;
using Xunit;

namespace DS4WindowsTests
{
    /// <summary>
    /// <see cref="StickCurvePreviewControl"/> の <see cref="StickSideSettingsView"/> 内配置、
    /// パラメーター変更通知、および全 4 テーマでの描画を検証する。
    /// </summary>
    [Collection(SharedHostStateCollection.Name)]
    public class StickCurvePreviewControlTests
    {
        [Theory]
        [InlineData("DefaultTheme")]
        [InlineData("DarkTheme")]
        [InlineData("ModernLightTheme")]
        [InlineData("ModernDarkTheme")]
        public void StickSideSettingsView_RendersCurvePreviewAcrossAllThemes(string theme)
        {
            WpfPanelTestRunner.Run(() =>
            {
                var themeUri = new Uri($"/DS4Windows;component/UI/Themes/{theme}.xaml", UriKind.Relative);
                var themeDict = (ResourceDictionary)Application.LoadComponent(themeUri);
                var merged = Application.Current!.Resources.MergedDictionaries;
                merged.Add(themeDict);
                try
                {
                    var sticks = new StickSettingsViewModel(new StickSlotSettings(0));
                    var sideView = new StickSideSettingsView { DataContext = sticks.Left };
                    sideView.AxialStick.UseDevice(new AxialStickControlViewModel(sticks.Left.Mod));

                    var preview = Assert.IsType<StickCurvePreviewControl>(sideView.FindName("curvePreview"));

                    var win = new Window
                    {
                        Width = 420,
                        Height = 600,
                        Left = -20000,
                        Top = -20000,
                        ShowInTaskbar = false,
                        ShowActivated = false,
                        WindowStyle = WindowStyle.None,
                        Content = sideView,
                    };
                    win.Show();
                    try
                    {
                        win.UpdateLayout();
                        Assert.True(preview.ActualWidth > 0);
                        Assert.True(preview.ActualHeight > 0);

                        // Radial カーブ変更と Axial 切替・再描画で例外が起きないこと
                        sticks.Left.DeadZone = 0.20;
                        sticks.Left.OutputCurveIndex = 2;
                        sticks.Left.DeadTypeIndex = 1;
                        sideView.AxialStick.AxialVM.DeadZoneY = 0.35;
                        sideView.RefreshThemeColors();
                        win.UpdateLayout();
                    }
                    finally
                    {
                        win.Close();
                    }
                }
                finally
                {
                    merged.Remove(themeDict);
                }
            });
        }

        [Fact]
        public void StickSideViewModel_RaisesCurveParametersChanged_WithoutBreakingPropertyNotifications()
        {
            var sticks = new StickSettingsViewModel(new StickSlotSettings(0));
            int raised = 0;
            sticks.Left.CurveParametersChanged += (s, e) => raised++;

            sticks.Left.DeadZone = 0.15;
            sticks.Left.MaxZone = 0.90;
            sticks.Left.AntiDeadZone = 0.10;
            sticks.Left.MaxOutput = 0.85;
            sticks.Left.Sens = 1.25;
            sticks.Left.OutputCurveIndex = 3;
            sticks.Left.DeadTypeIndex = 1;

            Assert.Equal(7, raised);
            var data = sticks.Left.BuildCurvePreview();
            Assert.True(data.IsAxial);
            Assert.Equal(3, data.CurveMode);
        }

        [Fact]
        public void StickCurvePreviewControl_ReSubscribesAndUpdatesAfterTabSwitch()
        {
            WpfPanelTestRunner.Run(() =>
            {
                var themeUri = new Uri("/DS4Windows;component/UI/Themes/ModernLightTheme.xaml", UriKind.Relative);
                var themeDict = (ResourceDictionary)Application.LoadComponent(themeUri);
                var merged = Application.Current!.Resources.MergedDictionaries;
                merged.Add(themeDict);
                try
                {
                    var sticks = new StickSettingsViewModel(new StickSlotSettings(0));
                    var sideView = new StickSideSettingsView { DataContext = sticks.Left };
                    sideView.AxialStick.UseDevice(new AxialStickControlViewModel(sticks.Left.Mod));
                    var preview = Assert.IsType<StickCurvePreviewControl>(sideView.FindName("curvePreview"));

                    var tabControl = new TabControl();
                    tabControl.Items.Add(new TabItem { Header = "Axis Config", Content = sideView });
                    tabControl.Items.Add(new TabItem { Header = "Other", Content = new TextBlock { Text = "Other" } });
                    tabControl.SelectedIndex = 0;

                    var win = new Window
                    {
                        Width = 460,
                        Height = 640,
                        Left = -20000,
                        Top = -20000,
                        ShowInTaskbar = false,
                        ShowActivated = false,
                        WindowStyle = WindowStyle.None,
                        Content = tabControl,
                    };
                    win.Show();
                    try
                    {
                        FlushRender(win);
                        Assert.True(preview.IsLoaded);
                        Assert.True(CountCurveGeometries(VisualTreeHelper.GetDrawing(preview)) >= 1);

                        // 別タブへ切り替えて Unloaded を発生させた後、Axis Config タブへ戻す（Loaded のみ再発火、DataContextChanged は起きない）
                        tabControl.SelectedIndex = 1;
                        FlushRender(win);
                        Assert.False(preview.IsLoaded);

                        tabControl.SelectedIndex = 0;
                        FlushRender(win);
                        Assert.True(preview.IsLoaded);

                        DrawingGroup? beforeRadial = VisualTreeHelper.GetDrawing(preview);
                        Assert.NotNull(beforeRadial);
                        Assert.True(CountCurveGeometries(beforeRadial) >= 1);

                        // Radial 設定値変更（RS 側で変化しなくなっていた不具合の回帰検証）
                        sticks.Left.DeadZone = 0.35;
                        FlushRender(win);
                        DrawingGroup? afterRadial = VisualTreeHelper.GetDrawing(preview);
                        Assert.NotNull(afterRadial);
                        Assert.False(ReferenceEquals(beforeRadial, afterRadial));
                        Assert.True(CountCurveGeometries(afterRadial) >= 1);

                        // Axial 切替＋軸別設定値変更（LS 側で真っ白になっていた不具合の回帰検証）
                        sticks.Left.DeadTypeIndex = 1;
                        sideView.AxialStick.AxialVM.DeadZoneX = 0.25;
                        sideView.AxialStick.AxialVM.DeadZoneY = 0.45;
                        FlushRender(win);
                        DrawingGroup? afterAxial = VisualTreeHelper.GetDrawing(preview);
                        Assert.NotNull(afterAxial);
                        Assert.False(ReferenceEquals(afterRadial, afterAxial));
                        Assert.True(CountCurveGeometries(afterAxial) >= 2);
                    }
                    finally
                    {
                        win.Close();
                    }
                }
                finally
                {
                    merged.Remove(themeDict);
                }
            });
        }

        private static void FlushRender(Window window)
        {
            window.UpdateLayout();
            window.Dispatcher.Invoke(static () => { }, DispatcherPriority.Render);
            window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ContextIdle);
        }

        private static int CountCurveGeometries(Drawing? root)
        {
            if (root == null)
            {
                return 0;
            }

            int count = 0;
            var stack = new Stack<Drawing>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                Drawing current = stack.Pop();
                if (current is GeometryDrawing gd && gd.Geometry is StreamGeometry)
                {
                    count++;
                }
                else if (current is DrawingGroup group)
                {
                    foreach (Drawing child in group.Children)
                    {
                        stack.Push(child);
                    }
                }
            }

            return count;
        }
    }
}
