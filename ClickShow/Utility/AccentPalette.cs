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

        // A switch or slider needs 3:1 against its surface, not 4.5:1 against white text.
        internal static (Color Control, Color Ink, Color Wash, Color Hover, Color Soft, Color Foreground)
            ForInterface(Color accent, Color background, Color face, bool light)
        {
            var control = ReadableOn(accent, light ? background : face, light, 3);
            var whiteText = 1.05 >= 4.5 * (Luminance(control) + 0.05);
            var foreground = whiteText ? Colors.White : Colors.Black;
            var hover = ReadableOn(Blend(control, light ? Colors.Black : Colors.White, 0.10), foreground, whiteText);
            var soft = Blend(control, background, light ? 0.90 : 0.85);
            var ink = ReadableOn(ReadableOn(control, soft, light), face, light);
            var wash = Color.FromArgb((byte)(light ? 24 : 36), control.R, control.G, control.B);
            return (control, ink, wash, hover, soft, foreground);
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
            var edge = light ? Colors.Black : Colors.White;
            double low = 0, high = 1;
            for (int i = 0; i < 10; i++)
            {
                double mid = (low + high) / 2;
                if (Readable(Blend(accent, edge, mid))) high = mid;
                else low = mid;
            }
            return Blend(accent, edge, high);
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
