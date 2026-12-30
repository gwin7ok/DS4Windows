using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using DS4Windows.Processing.Services.Conditioning;
using DS4Windows.UI.ViewModels;

namespace DS4Windows.UI.Controls
{
    /// <summary>
    /// スティック設定（LS／RS）内に常時表示するコンパクトな応答カーブ・デッドゾーン可視化部品。
    /// <see cref="StickSideViewModel"/> を DataContext として受け取り、実計算のサンプリング結果と
    /// テーマブラシ（<c>DynamicResource</c>）で描画する。
    /// </summary>
    public sealed class StickCurvePreviewControl : FrameworkElement
    {
        private StickSideViewModel? _subscribedVm;

        public StickCurvePreviewControl()
        {
            Height = 118;
            MinWidth = 180;
            ClipToBounds = true;
            SnapsToDevicePixels = true;
            DataContextChanged += OnDataContextChanged;
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        /// <summary>外部（軸別デッドゾーン変更やライブテーマ切替）から再描画を促す。</summary>
        public void Refresh()
        {
            if (IsLoaded && _subscribedVm == null && DataContext is StickSideViewModel vm)
            {
                AttachViewModel(vm);
            }

            InvalidateVisual();
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            // タブ切替で Unloaded 後に再表示された場合、DataContextChanged は再発火しないため Loaded で再購読する
            AttachViewModel(DataContext as StickSideViewModel);
            InvalidateVisual();
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            AttachViewModel(e.NewValue as StickSideViewModel);
            InvalidateVisual();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            DetachViewModel();
        }

        private void AttachViewModel(StickSideViewModel? vm)
        {
            if (ReferenceEquals(_subscribedVm, vm))
            {
                return;
            }

            DetachViewModel();
            if (vm != null)
            {
                _subscribedVm = vm;
                _subscribedVm.CurveParametersChanged += OnCurveParametersChanged;
            }
        }

        private void DetachViewModel()
        {
            if (_subscribedVm != null)
            {
                _subscribedVm.CurveParametersChanged -= OnCurveParametersChanged;
                _subscribedVm = null;
            }
        }

        private void OnCurveParametersChanged(object? sender, EventArgs e)
        {
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            double width = ActualWidth;
            double height = ActualHeight;
            if (width < 40 || height < 40)
            {
                return;
            }

            Brush cardBg = ResolveBrush("ControlBrush", SystemColors.WindowBrush);
            Brush borderBrush = ResolveBrush("BorderBrush", SystemColors.ActiveBorderBrush);
            Brush secondaryTextBrush = ResolveBrush("Modern.Text.Secondary", SystemColors.GrayTextBrush);
            Brush foregroundBrush = ResolveBrush("ForegroundBrush", SystemColors.ControlTextBrush);
            Brush accentBrush = ResolveBrush("AccentBrush", SystemColors.HighlightBrush);
            Brush secondaryAxisBrush = ResolveBrush("Readings.Calibration", Brushes.SeaGreen);

            var cardRect = new Rect(0.5, 0.5, Math.Max(0, width - 1.0), Math.Max(0, height - 1.0));
            drawingContext.DrawRoundedRectangle(cardBg, new Pen(borderBrush, 1.0), cardRect, 4, 4);

            StickSideViewModel? vm = _subscribedVm ?? DataContext as StickSideViewModel;
            StickCurvePreviewData? data = vm?.BuildCurvePreview();
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            var typeface = new Typeface(SystemFonts.MessageFontFamily, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
            var titleTypeface = new Typeface(SystemFonts.MessageFontFamily, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

            string title = Translations.Strings.ResourceManager.GetString("StickCurvePreview_Title", CultureInfo.CurrentUICulture) ?? "Response Curve";
            var titleText = new FormattedText(title, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, titleTypeface, 11.0, foregroundBrush, dpi);
            drawingContext.DrawText(titleText, new Point(8, 4));

            if (data == null)
            {
                return;
            }

            string summary = data.IsAxial && data.HasDistinctSecondaryAxis
                ? string.Format(
                    CultureInfo.InvariantCulture,
                    "X DZ {0:0.00}  Y DZ {1:0.00}",
                    data.DeadZoneX,
                    data.DeadZoneY)
                : string.Format(
                    CultureInfo.InvariantCulture,
                    "DZ {0:0.00}  ADZ {1:0.00}  MZ {2:0.00}",
                    data.DeadZoneX,
                    data.AntiDeadZoneX,
                    data.MaxZoneX);
            var summaryText = new FormattedText(summary, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, typeface, 10.5, secondaryTextBrush, dpi);
            drawingContext.DrawText(summaryText, new Point(Math.Max(titleText.Width + 16, width - summaryText.Width - 8), 4.5));

            // プロット領域
            double plotLeft = 26;
            double plotTop = 22;
            double plotRight = width - 10;
            double plotBottom = height - 16;
            double plotWidth = plotRight - plotLeft;
            double plotHeight = plotBottom - plotTop;
            if (plotWidth < 20 || plotHeight < 20)
            {
                return;
            }

            var plotRect = new Rect(plotLeft, plotTop, plotWidth, plotHeight);

            // グリッド（25%, 50%, 75%）
            Brush gridBrush = CreateTranslucentBrush(borderBrush, 0.45);
            var gridPen = new Pen(gridBrush, 1.0);
            foreach (double frac in new[] { 0.25, 0.5, 0.75 })
            {
                double gx = plotLeft + frac * plotWidth;
                double gy = plotBottom - frac * plotHeight;
                drawingContext.DrawLine(gridPen, new Point(gx, plotTop), new Point(gx, plotBottom));
                drawingContext.DrawLine(gridPen, new Point(plotLeft, gy), new Point(plotRight, gy));
            }

            // プロット外枠
            drawingContext.DrawRectangle(null, new Pen(borderBrush, 1.0), plotRect);

            // 基準線 y = x（破線）
            var refPen = new Pen(CreateTranslucentBrush(secondaryTextBrush, 0.55), 1.0)
            {
                DashStyle = DashStyles.Dash,
            };
            drawingContext.DrawLine(refPen, new Point(plotLeft, plotBottom), new Point(plotRight, plotTop));

            // MaxZone 縦線・MaxOutput 横線（1.0 未満のときのみ強調表示）
            var limitPen = new Pen(CreateTranslucentBrush(secondaryTextBrush, 0.75), 1.0)
            {
                DashStyle = DashStyles.Dot,
            };
            if (data.MaxZoneX > 0.01 && data.MaxZoneX < 0.995)
            {
                double mzX = plotLeft + data.MaxZoneX * plotWidth;
                drawingContext.DrawLine(limitPen, new Point(mzX, plotTop), new Point(mzX, plotBottom));
            }

            if (data.MaxOutputX > 0.01 && data.MaxOutputX < 0.995)
            {
                double moY = plotBottom - data.MaxOutputX * plotHeight;
                drawingContext.DrawLine(limitPen, new Point(plotLeft, moY), new Point(plotRight, moY));
            }

            // Axial で Y 軸が X 軸と異なる場合は Y 軸を緑の実線で重ねて描画する
            if (data.IsAxial && data.HasDistinctSecondaryAxis && data.SecondaryPoints.Count >= 2)
            {
                var yPen = new Pen(secondaryAxisBrush, 2.0)
                {
                    LineJoin = PenLineJoin.Round,
                };
                DrawCurve(drawingContext, data.SecondaryPoints, plotLeft, plotBottom, plotWidth, plotHeight, yPen);
            }

            // 主曲線（Radial または Axial X）
            if (data.PrimaryPoints.Count >= 2)
            {
                var primaryPen = new Pen(accentBrush, 2.0)
                {
                    LineJoin = PenLineJoin.Round,
                };
                DrawCurve(drawingContext, data.PrimaryPoints, plotLeft, plotBottom, plotWidth, plotHeight, primaryPen);
            }

            // 軸ラベル（最小限）
            var outLabel = new FormattedText("1", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 9.5, secondaryTextBrush, dpi);
            drawingContext.DrawText(outLabel, new Point(plotLeft - outLabel.Width - 4, plotTop - 2));

            var zeroLabel = new FormattedText("0", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 9.5, secondaryTextBrush, dpi);
            drawingContext.DrawText(zeroLabel, new Point(plotLeft - zeroLabel.Width - 4, plotBottom - zeroLabel.Height + 2));

            string inputAxis = Translations.Strings.ResourceManager.GetString("StickCurvePreview_InputAxis", CultureInfo.CurrentUICulture) ?? "Input";
            var inAxisLabel = new FormattedText(inputAxis, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, typeface, 9.5, secondaryTextBrush, dpi);
            drawingContext.DrawText(inAxisLabel, new Point(plotRight - inAxisLabel.Width, plotBottom + 1));

            if (data.IsAxial && data.HasDistinctSecondaryAxis)
            {
                var xTag = new FormattedText("X", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, titleTypeface, 9.5, accentBrush, dpi);
                var yTag = new FormattedText("Y", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, titleTypeface, 9.5, secondaryAxisBrush, dpi);
                drawingContext.DrawText(xTag, new Point(plotLeft + 4, plotTop + 2));
                drawingContext.DrawText(yTag, new Point(plotLeft + 16, plotTop + 2));
            }
        }

        private static void DrawCurve(
            DrawingContext dc,
            IReadOnlyList<(double Input, double Output)> points,
            double plotLeft,
            double plotBottom,
            double plotWidth,
            double plotHeight,
            Pen pen)
        {
            var geometry = new StreamGeometry();
            using (StreamGeometryContext ctx = geometry.Open())
            {
                Point start = ToPlotPoint(points[0], plotLeft, plotBottom, plotWidth, plotHeight);
                ctx.BeginFigure(start, isFilled: false, isClosed: false);
                for (int i = 1; i < points.Count; i++)
                {
                    ctx.LineTo(ToPlotPoint(points[i], plotLeft, plotBottom, plotWidth, plotHeight), isStroked: true, isSmoothJoin: true);
                }
            }

            geometry.Freeze();
            dc.DrawGeometry(null, pen, geometry);
        }

        private static Point ToPlotPoint((double Input, double Output) sample, double plotLeft, double plotBottom, double plotWidth, double plotHeight)
        {
            double x = plotLeft + Math.Clamp(sample.Input, 0.0, 1.0) * plotWidth;
            double y = plotBottom - Math.Clamp(sample.Output, 0.0, 1.0) * plotHeight;
            return new Point(x, y);
        }

        private Brush ResolveBrush(string key, Brush fallback)
        {
            return TryFindResource(key) as Brush ?? fallback;
        }

        private static Brush CreateTranslucentBrush(Brush source, double opacity)
        {
            if (source is SolidColorBrush solid)
            {
                Color c = solid.Color;
                byte a = (byte)Math.Clamp((int)Math.Round(c.A * opacity), 0, 255);
                var brush = new SolidColorBrush(Color.FromArgb(a, c.R, c.G, c.B));
                brush.Freeze();
                return brush;
            }

            return source;
        }
    }
}
