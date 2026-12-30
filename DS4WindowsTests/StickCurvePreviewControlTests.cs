#nullable enable
using System;
using System.Windows;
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
    }
}
