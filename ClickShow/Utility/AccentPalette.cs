using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;

namespace ClickShow.Utility
{
    public sealed class AccentPreset
    {
        public AccentPreset(string key, string labelKey, Color light, Color dark)
        {
            Key = key;
            LabelKey = labelKey;
            Light = light;
            Dark = dark;
        }

        public string Key { get; }
        public string LabelKey { get; }
        public Color Light { get; }
        public Color Dark { get; }
    }

    public static class AccentPalette
    {
        public const string DefaultKey = "TechBlue";
        public const string CustomKey = "Custom";

        public static readonly IReadOnlyList<AccentPreset> All = new List<AccentPreset>
        {
            new AccentPreset("TechBlue", "accentTechBlue", Color.FromRgb(0x3B, 0x82, 0xF6), Color.FromRgb(0x60, 0xA5, 0xFA)),
            new AccentPreset("Indigo", "accentIndigo", Color.FromRgb(0x4F, 0x46, 0xE5), Color.FromRgb(0x81, 0x8C, 0xF8)),
            new AccentPreset("Sky", "accentSky", Color.FromRgb(0x0E, 0xA5, 0xE9), Color.FromRgb(0x38, 0xBD, 0xF8)),
            new AccentPreset("Violet", "accentViolet", Color.FromRgb(0x8B, 0x5C, 0xF6), Color.FromRgb(0xA7, 0x8B, 0xFA)),
            new AccentPreset("Coral", "accentCoral", Color.FromRgb(0xF9, 0x73, 0x5B), Color.FromRgb(0xFF, 0x8A, 0x73)),
            new AccentPreset("Emerald", "accentEmerald", Color.FromRgb(0x10, 0xB9, 0x81), Color.FromRgb(0x34, 0xD3, 0x99)),
            new AccentPreset("Amber", "accentAmber", Color.FromRgb(0xF5, 0x9E, 0x0B), Color.FromRgb(0xFB, 0xBF, 0x24)),
            new AccentPreset("Rose", "accentRose", Color.FromRgb(0xEC, 0x48, 0x99), Color.FromRgb(0xF4, 0x72, 0xB1))
        };

        public static AccentPreset Find(string key)
        {
            return All.FirstOrDefault(item => string.Equals(item.Key, key, StringComparison.OrdinalIgnoreCase))
                ?? All[0];
        }

        public static bool IsKnown(string key)
        {
            return string.Equals(key, CustomKey, StringComparison.OrdinalIgnoreCase)
                || All.Any(item => string.Equals(item.Key, key, StringComparison.OrdinalIgnoreCase));
        }

        // Keep the swatch intact. Glyphs, text on a solid face and text on a tint have different contrast budgets.
        internal static (Color Control, Color Action, Color Ink, Color Wash, Color Hover, Color Soft)
            ForInterface(Color accent, Color background, Color face, bool light)
        {
            var control = ReadableOn(accent, light ? background : face, light, 3);
            var soft = Blend(control, background, light ? 0.90 : 0.85);
            control = ReadableOn(control, soft, light, 3);
            var action = ReadableOn(control, face, light);
            var ink = ReadableOn(action, soft, light);
            var hover = Shade(control, light, 0.10);
            var wash = Color.FromArgb((byte)(light ? 24 : 36), control.R, control.G, control.B);
            return (control, action, ink, wash, hover, soft);
        }

        private static Color ReadableOn(Color accent, Color surface, bool light, double ratio = 4.5)
        {
            double background = Luminance(surface);
            bool Readable(Color color)
            {
                double foreground = Luminance(color);
                return light
                    ? background + 0.05 >= ratio * (foreground + 0.05)
                    : foreground + 0.05 >= ratio * (background + 0.05);
            }

            if (Readable(accent)) return accent;
            double low = 0, high = 1;
            for (int i = 0; i < 10; i++)
            {
                double mid = (low + high) / 2;
                if (Readable(Shade(accent, light, mid))) high = mid;
                else low = mid;
            }
            return Shade(accent, light, high);
        }

        // Shift HSL lightness, but cap chroma growth so a near-white custom colour stays neutral.
        private static Color Shade(Color color, bool darker, double amount)
        {
            double min = Math.Min(color.R, Math.Min(color.G, color.B));
            double max = Math.Max(color.R, Math.Max(color.G, color.B));
            double lightness = (min + max) / 2;
            double target = lightness + ((darker ? 0 : 255) - lightness) * amount;
            double range = Math.Min(lightness, 255 - lightness);
            double scale = range == 0 ? 0 : Math.Min(1.25, Math.Min(target, 255 - target) / range);
            byte Shift(byte channel) => (byte)Math.Round(target + (channel - lightness) * scale);
            return Color.FromRgb(Shift(color.R), Shift(color.G), Shift(color.B));
        }

        internal static SolidColorBrush PreviewForeground(Color color, Color backing)
        {
            var sample = Blend(backing, color, color.A / 255d);
            return 1.05 >= 4.5 * (Luminance(sample) + 0.05) ? Brushes.White : Brushes.Black;
        }

        internal static double Luminance(Color color)
        {
            static double Linear(byte channel)
            {
                double value = channel / 255d;
                return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
            }

            return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
        }

        private static Color Blend(Color a, Color b, double amountOfB)
        {
            byte Mix(byte x, byte y) => (byte)Math.Round(x * (1 - amountOfB) + y * amountOfB);
            return Color.FromRgb(Mix(a.R, b.R), Mix(a.G, b.G), Mix(a.B, b.B));
        }
    }
}
