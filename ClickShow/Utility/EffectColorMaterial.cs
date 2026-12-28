using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using ClickShow;
using ClickShow.Settings;

namespace ClickShow.Utility
{
    /// <summary>
    /// Builds colour-chip brushes from the same ramp that <see cref="GlowContour"/>
    /// rasterises. Classic is a flat fill; Glow exposes the cool tail, rim and
    /// lifted highlight instead of pretending the base hue is all the user sees.
    /// </summary>
    public static class EffectColorMaterial
    {
        private static readonly double[] Stops = { 0, .28, .55, .80, 1 };

        public static int ParseArgb(string value, int fallback = unchecked((int)0xFF3B82F6))
        {
            var text = (value ?? string.Empty).Trim().TrimStart('#');
            if (text.Length is 6 or 8
                && uint.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var parsed))
            {
                return unchecked((int)(text.Length == 6 ? parsed | 0xFF000000u : parsed));
            }
            return fallback;
        }

        public static Color[] GetDisplayStops(int argb)
        {
            var material = GlowContour.MaterialStops(argb);
            byte alpha = (byte)(argb >> 24);
            var result = new Color[material.Length];
            for (var i = 0; i < material.Length; i++)
            {
                var c = material[i];
                result[i] = Color.FromArgb(alpha, c.R, c.G, c.B);
            }
            return result;
        }

        public static Brush CreateBrush(string hex, bool glow)
        {
            var argb = ParseArgb(hex);
            var source = System.Drawing.Color.FromArgb(argb);
            var flat = Color.FromArgb(source.A, source.R, source.G, source.B);
            if (!glow)
            {
                var solid = new SolidColorBrush(flat);
                solid.Freeze();
                return solid;
            }

            var stops = GetDisplayStops(argb);
            var brush = new LinearGradientBrush
            {
                StartPoint = new System.Windows.Point(0, 1),
                EndPoint = new System.Windows.Point(1, 0)
            };
            for (var i = 0; i < stops.Length; i++)
            {
                brush.GradientStops.Add(new GradientStop(stops[i], Stops[i]));
            }
            brush.Freeze();
            return brush;
        }
    }

    /// <summary>Configured colour, global style and optional marker override.</summary>
    public sealed class EffectSwatchBrushConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            var hex = values != null && values.Length > 0 ? values[0] as string : null;
            var glow = values != null && values.Length > 1 && values[1] is bool enabled && enabled;
            if (values is [_, _, HoverDotEffect effect])
                glow = EffectStyle.ResolveHoverGlow(effect, glow);
            return EffectColorMaterial.CreateBrush(hex, glow);
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
