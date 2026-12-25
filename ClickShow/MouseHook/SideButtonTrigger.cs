using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace ClickShow.MouseHook
{
    /// <summary>
    /// Stores and matches keyboard chords emitted by a mouse's remapping interface.
    /// Specs are canonical sorted VKey hex values joined by '+', e.g. "12+25" = Alt + Left.
    /// </summary>
    internal static class SideButtonTrigger
    {
        public const int VkShift = 0x10;
        public const int VkControl = 0x11;
        public const int VkMenu = 0x12;
        public const int VkLeft = 0x25;
        public const int VkUp = 0x26;
        public const int VkRight = 0x27;
        public const int VkDown = 0x28;
        public const int VkLWin = 0x5B;
        public const int VkRWin = 0x5C;
        public const int VkBrowserBack = 0xA6;
        public const int VkBrowserForward = 0xA7;

        private static readonly int[] ModifierOrder =
        {
            VkControl, VkMenu, VkShift, VkLWin, VkRWin
        };

        public static int NormalizeKey(int vk) => vk switch
        {
            0xA0 or 0xA1 => VkShift,
            0xA2 or 0xA3 => VkControl,
            0xA4 or 0xA5 => VkMenu,
            VkRWin => VkLWin,
            _ => vk
        };

        public static bool IsModifier(int vk) =>
            NormalizeKey(vk) is VkShift or VkControl or VkMenu or VkLWin;

        public static bool TryParse(string spec, out int[] keys)
        {
            keys = Array.Empty<int>();
            if (string.IsNullOrWhiteSpace(spec))
            {
                return false;
            }

            var parts = spec.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 0 || parts.Length > 8)
            {
                return false;
            }

            var set = new SortedSet<int>();
            foreach (var part in parts)
            {
                if (part.Length is < 1 or > 3
                    || !int.TryParse(part, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var vk)
                    || vk <= 0 || vk > 0xFE)
                {
                    return false;
                }
                set.Add(NormalizeKey(vk));
            }

            if (set.Count == 0)
            {
                return false;
            }
            keys = set.ToArray();
            return true;
        }

        public static bool IsNativeButton(string spec) =>
            string.Equals(spec, "X1", StringComparison.OrdinalIgnoreCase)
            || string.Equals(spec, "X2", StringComparison.OrdinalIgnoreCase);

        public static bool IsValidStored(string spec) =>
            string.IsNullOrWhiteSpace(spec) || IsNativeButton(spec) || TryParse(spec, out _);

        public static bool TryFromKeys(IEnumerable<int> pressedKeys, out string spec)
        {
            spec = "";
            var keys = pressedKeys
                .Select(NormalizeKey)
                .Where(vk => vk > 0 && vk <= 0xFE)
                .Distinct()
                .OrderBy(vk => vk)
                .Take(8)
                .ToArray();
            if (keys.Length == 0 || keys.All(IsModifier))
            {
                return false;
            }
            spec = string.Join("+", keys.Select(vk => vk.ToString("X2", CultureInfo.InvariantCulture)));
            return true;
        }

        public static bool Matches(string spec, IReadOnlyCollection<int> pressedKeys)
        {
            var pressed = pressedKeys.Select(NormalizeKey).Distinct().ToArray();
            if (!TryParse(spec, out var keys) || keys.Length != pressed.Length)
            {
                return false;
            }
            foreach (var key in keys)
            {
                if (!pressed.Contains(key))
                {
                    return false;
                }
            }
            return true;
        }

        public static MouseButtons? MatchAuto(IReadOnlyCollection<int> pressedKeys)
        {
            var keys = pressedKeys.Select(NormalizeKey).Distinct().ToArray();
            if (keys.Length == 2
                && keys.Contains(VkMenu)
                && keys.Contains(VkLeft))
            {
                return MouseButtons.XButton1;
            }
            if (keys.Length == 2
                && keys.Contains(VkMenu)
                && keys.Contains(VkRight))
            {
                return MouseButtons.XButton2;
            }
            if (keys.Length == 1 && keys.Contains(VkBrowserBack))
            {
                return MouseButtons.XButton1;
            }
            if (keys.Length == 1 && keys.Contains(VkBrowserForward))
            {
                return MouseButtons.XButton2;
            }
            return null;
        }

        /// <summary>
        /// Resolves a mouse-interface chord to XButton1/XButton2. Explicit recordings
        /// replace the built-in Back/Forward mapping for that side button only.
        /// </summary>
        public static MouseButtons? Resolve(
            string trigger1,
            string trigger2,
            IReadOnlyCollection<int> pressedKeys,
            bool swapAuto = false)
        {
            if (!string.IsNullOrWhiteSpace(trigger1) && Matches(trigger1, pressedKeys))
            {
                return MouseButtons.XButton1;
            }
            if (!string.IsNullOrWhiteSpace(trigger2) && Matches(trigger2, pressedKeys))
            {
                return MouseButtons.XButton2;
            }

            var auto = MatchAuto(pressedKeys);
            if (auto == MouseButtons.XButton1 && string.IsNullOrWhiteSpace(trigger1))
            {
                return swapAuto ? MouseButtons.XButton2 : auto;
            }
            if (auto == MouseButtons.XButton2 && string.IsNullOrWhiteSpace(trigger2))
            {
                return swapAuto ? MouseButtons.XButton1 : auto;
            }
            return null;
        }

        public static MouseButtons? ResolveContext(
            IEnumerable<(int Side, string Trigger)> rules,
            IReadOnlyCollection<int> pressedKeys)
        {
            foreach (var rule in rules)
            {
                if (rule.Side is 1 or 2 && Matches(rule.Trigger, pressedKeys))
                {
                    return rule.Side == 1 ? MouseButtons.XButton1 : MouseButtons.XButton2;
                }
            }
            return null;
        }

        public static string FormatDisplay(string spec)
        {
            if (IsNativeButton(spec))
            {
                return spec.ToUpperInvariant();
            }
            if (!TryParse(spec, out var keys))
            {
                return "";
            }

            var parts = new List<string>();
            foreach (var modifier in ModifierOrder)
            {
                if (keys.Contains(modifier))
                {
                    parts.Add(modifier switch
                    {
                        VkControl => "Ctrl",
                        VkMenu => "Alt",
                        VkShift => "Shift",
                        VkLWin or VkRWin => "Win",
                        _ => ""
                    });
                }
            }
            if (keys.Contains(VkLWin) && keys.Contains(VkRWin) && parts.Count(p => p == "Win") > 1)
            {
                parts.RemoveAt(parts.LastIndexOf("Win"));
            }
            parts.AddRange(keys.Where(vk => !IsModifier(vk)).Select(KeyName));
            return string.Join(" + ", parts.Where(p => p.Length > 0));
        }

        public static string KeyName(int vk) => vk switch
        {
            VkLeft => "←",
            VkUp => "↑",
            VkRight => "→",
            VkDown => "↓",
            0x0D => "Enter",
            0x09 => "Tab",
            0x1B => "Esc",
            0x20 => "Space",
            0x08 => "Backspace",
            0x2E => "Delete",
            0x24 => "Home",
            0x23 => "End",
            0x21 => "PgUp",
            0x22 => "PgDn",
            0xA6 => "BrowserBack",
            0xA7 => "BrowserForward",
            >= 0x30 and <= 0x39 => ((char)vk).ToString(),
            >= 0x41 and <= 0x5A => ((char)vk).ToString(),
            >= 0x70 and <= 0x87 => "F" + (vk - 0x70 + 1),
            _ => $"VK {vk:X2}"
        };
    }
}
