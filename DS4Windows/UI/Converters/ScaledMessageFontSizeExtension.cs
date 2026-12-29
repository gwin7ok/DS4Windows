using System;
using System.Windows;
using System.Windows.Markup;

namespace DS4Windows.UI.Converters
{
    /// <summary>
    /// Windows のシステム文字サイズ（<see cref="SystemFonts.MessageFontSize"/>）に倍率を掛けた値を返す XAML 拡張。
    /// 例: <c>FontSize="{localConverters:ScaledMessageFontSize 1.5}"</c>
    /// </summary>
    [MarkupExtensionReturnType(typeof(double))]
    public sealed class ScaledMessageFontSizeExtension : MarkupExtension
    {
        public ScaledMessageFontSizeExtension()
        {
        }

        public ScaledMessageFontSizeExtension(double factor)
        {
            Factor = factor;
        }

        public double Factor { get; set; } = 1.0;

        public static double Compute(double baseFontSize, double factor)
        {
            double safeBase = baseFontSize > 0 ? baseFontSize : 12.0;
            double safeFactor = factor > 0 ? factor : 1.0;
            return Math.Round(safeBase * safeFactor, 1, MidpointRounding.AwayFromZero);
        }

        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            return Compute(SystemFonts.MessageFontSize, Factor);
        }
    }
}
