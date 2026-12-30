#nullable enable
using System;
using System.Windows;
using DS4Windows.Core.Settings;
using DS4Windows.UI.Services;
using Xunit;

namespace DS4WindowsTests
{
    public class WindowTitleBarThemeApplierTests
    {
        [Theory]
        [InlineData((byte)0x0B, (byte)0x0E, (byte)0x14, 0x00140E0Bu)]
        [InlineData((byte)0xF1, (byte)0xF3, (byte)0xFB, 0x00FBF3F1u)]
        [InlineData((byte)0xE6, (byte)0xE9, (byte)0xF0, 0x00F0E9E6u)]
        public void ToColorRef_EncodesBgrOrder(byte r, byte g, byte b, uint expected)
        {
            Assert.Equal(expected, WindowTitleBarThemeApplier.ToColorRef(r, g, b));
        }

        [Theory]
        [InlineData(AppThemeChoice.Default, false)]
        [InlineData(AppThemeChoice.Light, false)]
        [InlineData(AppThemeChoice.Dark, true)]
        [InlineData(AppThemeChoice.ModernLight, false)]
        [InlineData(AppThemeChoice.ModernDark, true)]
        public void IsDarkTheme_MatchesDarkAndModernDarkOnly(AppThemeChoice themeChoice, bool expected)
        {
            Assert.Equal(expected, WindowTitleBarThemeApplier.IsDarkTheme(themeChoice));
        }

        [Theory]
        [InlineData(AppThemeChoice.Default, false, WindowTitleBarThemeApplier.DwmwaColorDefault, WindowTitleBarThemeApplier.DwmwaColorDefault, WindowTitleBarThemeApplier.DwmwaColorDefault)]
        [InlineData(AppThemeChoice.Light, false, WindowTitleBarThemeApplier.DwmwaColorDefault, WindowTitleBarThemeApplier.DwmwaColorDefault, WindowTitleBarThemeApplier.DwmwaColorDefault)]
        [InlineData(AppThemeChoice.Dark, true, WindowTitleBarThemeApplier.DwmwaColorDefault, WindowTitleBarThemeApplier.DwmwaColorDefault, WindowTitleBarThemeApplier.DwmwaColorDefault)]
        [InlineData(AppThemeChoice.ModernLight, false, WindowTitleBarThemeApplier.DwmwaColorDefault, WindowTitleBarThemeApplier.DwmwaColorDefault, WindowTitleBarThemeApplier.DwmwaColorDefault)]
        [InlineData(AppThemeChoice.ModernDark, true, WindowTitleBarThemeApplier.DwmwaColorDefault, WindowTitleBarThemeApplier.DwmwaColorDefault, WindowTitleBarThemeApplier.DwmwaColorDefault)]
        public void ResolveColors_UsesSystemTitleBarColorsAcrossAllThemes(
            AppThemeChoice themeChoice,
            bool expectedUseDark,
            uint expectedCaption,
            uint expectedText,
            uint expectedBorder)
        {
            var actual = WindowTitleBarThemeApplier.ResolveColors(themeChoice);
            Assert.Equal(expectedUseDark, actual.UseDark);
            Assert.Equal(expectedCaption, actual.CaptionColorRef);
            Assert.Equal(expectedText, actual.TextColorRef);
            Assert.Equal(expectedBorder, actual.BorderColorRef);
        }

        [Theory]
        [InlineData(WindowStyle.SingleBorderWindow, false, true)]
        [InlineData(WindowStyle.None, false, false)]
        [InlineData(WindowStyle.SingleBorderWindow, true, false)]
        [InlineData(WindowStyle.None, true, false)]
        public void ShouldApplyToWindow_ExcludesNoneAndTransparentWindows(
            WindowStyle windowStyle,
            bool allowsTransparency,
            bool expected)
        {
            Assert.Equal(expected, WindowTitleBarThemeApplier.ShouldApplyToWindow(windowStyle, allowsTransparency));
        }

        [Fact]
        public void ApplyTheme_DoesNotThrow_WhenApplicationCurrentIsNull()
        {
            if (Application.Current != null)
                return;

            foreach (AppThemeChoice choice in Enum.GetValues<AppThemeChoice>())
            {
                WindowTitleBarThemeApplier.ApplyTheme(choice);
            }
        }
    }
}
