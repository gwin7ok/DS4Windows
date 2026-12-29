#nullable enable
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using DS4Windows.Core.Logging;
using DS4Windows.Core.Settings;

namespace DS4Windows.UI.Services
{
    /// <summary>
    /// Applies DWM immersive dark mode and title bar/border colors to standard WPF windows
    /// in sync with <see cref="AppThemeChoice"/>.
    /// </summary>
    public static class WindowTitleBarThemeApplier
    {
        public const uint DwmwaColorDefault = 0xFFFFFFFFu;

        private const int DwmwaUseImmersiveDarkModeBefore20H1 = 19;
        private const int DwmwaUseImmersiveDarkMode = 20;
        private const int DwmwaBorderColor = 34;
        private const int DwmwaCaptionColor = 35;
        private const int DwmwaTextColor = 36;

        private static readonly object HandlerLock = new object();
        private static bool _classHandlerRegistered;
        private static AppThemeChoice _currentTheme = AppThemeChoice.Default;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref uint pvAttribute, int cbAttribute);

        public static bool IsDarkTheme(AppThemeChoice themeChoice)
        {
            return themeChoice == AppThemeChoice.Dark || themeChoice == AppThemeChoice.ModernDark;
        }

        public static bool ShouldApplyToWindow(WindowStyle windowStyle, bool allowsTransparency)
        {
            return windowStyle != WindowStyle.None && !allowsTransparency;
        }

        public static uint ToColorRef(byte r, byte g, byte b)
        {
            return ((uint)b << 16) | ((uint)g << 8) | r;
        }

        public static (bool UseDark, uint CaptionColorRef, uint TextColorRef, uint BorderColorRef) ResolveColors(AppThemeChoice themeChoice)
        {
            return themeChoice switch
            {
                AppThemeChoice.ModernDark => (true, ToColorRef(0x0B, 0x0E, 0x14), ToColorRef(0xE6, 0xE9, 0xF0), ToColorRef(0x2B, 0x31, 0x3F)),
                AppThemeChoice.ModernLight => (false, ToColorRef(0xF1, 0xF3, 0xFB), ToColorRef(0x18, 0x1C, 0x21), ToColorRef(0xC3, 0xC6, 0xD7)),
                AppThemeChoice.Dark => (true, DwmwaColorDefault, DwmwaColorDefault, DwmwaColorDefault),
                _ => (false, DwmwaColorDefault, DwmwaColorDefault, DwmwaColorDefault),
            };
        }

        public static void EnsureClassHandlerRegistered()
        {
            lock (HandlerLock)
            {
                if (_classHandlerRegistered)
                    return;

                _classHandlerRegistered = true;
                EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler(OnWindowLoaded));
            }
        }

        public static void ApplyTheme(AppThemeChoice themeChoice)
        {
            lock (HandlerLock)
            {
                _currentTheme = themeChoice;
            }

            if (Application.Current == null)
                return;

            EnsureClassHandlerRegistered();

            foreach (object item in Application.Current.Windows)
            {
                if (item is Window window)
                {
                    ApplyToWindow(window, themeChoice);
                }
            }
        }

        public static void ApplyToWindow(Window window, AppThemeChoice themeChoice)
        {
            ArgumentNullException.ThrowIfNull(window);

            if (!ShouldApplyToWindow(window.WindowStyle, window.AllowsTransparency))
                return;

            IntPtr hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero)
                return;

            var (useDark, captionColorRef, textColorRef, borderColorRef) = ResolveColors(themeChoice);

            try
            {
                int darkMode = useDark ? 1 : 0;
                int hr = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref darkMode, sizeof(int));
                if (hr != 0)
                {
                    _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkModeBefore20H1, ref darkMode, sizeof(int));
                }

                uint caption = captionColorRef;
                uint text = textColorRef;
                uint border = borderColorRef;
                _ = DwmSetWindowAttribute(hwnd, DwmwaCaptionColor, ref caption, sizeof(uint));
                _ = DwmSetWindowAttribute(hwnd, DwmwaTextColor, ref text, sizeof(uint));
                _ = DwmSetWindowAttribute(hwnd, DwmwaBorderColor, ref border, sizeof(uint));
            }
            catch (Exception caught) when (caught is DllNotFoundException or EntryPointNotFoundException or ExternalException)
            {
                // Non-fatal on older Windows versions or environments without dwmapi.dll.
                AppLogger.LogDebug($"WindowTitleBarThemeApplier skipped DWM attributes for hwnd=0x{hwnd.ToInt64():X}: {caught.GetType().Name}: {caught.Message}");
            }
        }

        private static void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            if (sender is not Window window)
                return;

            AppThemeChoice currentTheme;
            lock (HandlerLock)
            {
                currentTheme = _currentTheme;
            }

            ApplyToWindow(window, currentTheme);
        }
    }
}
