using System;
using System.Windows;

namespace DS4Windows.UI.Services
{
    /// <summary>
    /// ウィンドウを非表示・最小化から復帰させ、他ウィンドウの背面にある場合も含めて最前面へ出す。
    /// トレイ操作直後は explorer.exe 側にフォーカスがあり <see cref="Window.Activate"/> 単体では
    /// Windows のフォアグラウンドロックにより背面のまま残ることがあるため、必要時のみ Topmost を一時切替する。
    /// </summary>
    public static class WindowActivationHelper
    {
        public readonly struct WindowActivationOps
        {
            public required Func<bool> IsVisible { get; init; }
            public required Action Show { get; init; }
            public required Func<WindowState> GetWindowState { get; init; }
            public required Action<WindowState> SetWindowState { get; init; }
            public required Func<bool> GetTopmost { get; init; }
            public required Action<bool> SetTopmost { get; init; }
            public required Func<bool> Activate { get; init; }
            public required Func<bool> IsActive { get; init; }
        }

        public static void RestoreAndBringToFront(Window window, bool forceShow = false)
        {
            ArgumentNullException.ThrowIfNull(window);

            RestoreAndBringToFront(
                new WindowActivationOps
                {
                    IsVisible = () => window.IsVisible,
                    Show = window.Show,
                    GetWindowState = () => window.WindowState,
                    SetWindowState = state => window.WindowState = state,
                    GetTopmost = () => window.Topmost,
                    SetTopmost = value => window.Topmost = value,
                    Activate = window.Activate,
                    IsActive = () => window.IsActive,
                },
                forceShow);
        }

        public static void RestoreAndBringToFront(WindowActivationOps ops, bool forceShow = false)
        {
            if (forceShow || !ops.IsVisible())
            {
                ops.Show();
            }

            if (ops.GetWindowState() == WindowState.Minimized)
            {
                ops.SetWindowState(WindowState.Normal);
            }

            bool wasTopmost = ops.GetTopmost();
            if (!ops.Activate() || !ops.IsActive())
            {
                ops.SetTopmost(true);
                ops.SetTopmost(wasTopmost);
                ops.Activate();
            }
        }
    }
}
