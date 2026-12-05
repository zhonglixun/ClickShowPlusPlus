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
    }
}
