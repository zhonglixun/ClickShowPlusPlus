using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;
using ClickShow.MouseHook;
using ClickShow.Settings;

namespace ClickShow.Utility
{
    internal readonly record struct ShortcutChord(ModifierKeys Modifiers, int Key)
    {
        private static readonly Dictionary<string, int> Keys = BuildNames();

        private static Dictionary<string, int> BuildNames()
        {
            var names = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int key = 1; key < 255; key++)
                if (KeyName(key) is string name) names.Add(name, key);
            return names;
        }

        private static string KeyName(int key) => key switch
        {
            0x08 or 0x0D or 0x20 or (>= 0x21 and <= 0x28) or 0x2E
                or (>= 0x30 and <= 0x39) or (>= 0x41 and <= 0x5A)
                or (>= 0x70 and <= 0x7A) or (>= 0x7C and <= 0x87) => SideButtonTrigger.KeyName(key),
            0x2D => "Insert",
            >= 0x60 and <= 0x69 => "Num" + (key - 0x60),
            0x6A => "Num*", 0x6B => "NumAdd", 0x6D => "Num-", 0x6E => "Num.", 0x6F => "Num/",
            0xBA => ";", 0xBB => "=", 0xBC => ",", 0xBD => "-", 0xBE => ".", 0xBF => "/",
            0xC0 => "`", 0xDB => "[", 0xDC => "\\", 0xDD => "]", 0xDE => "'", 0xE2 => "OEM102",
            _ => null
        };

        // F12 is reserved. Shift alone must not consume typed text. Keep settings search available.
        private const ModifierKeys CtrlAlt = ModifierKeys.Control | ModifierKeys.Alt;
        internal bool Valid => KeyName(Key) != null
            && ((Modifiers & (CtrlAlt | ModifierKeys.Windows)) != 0 || Key is >= 0x70 and <= 0x87)
            && (Modifiers, Key) is not (ModifierKeys.Control, 'F')
                and not (ModifierKeys.Alt, 0x73) and not (ModifierKeys.Windows, 'L')
                and not (CtrlAlt, 0x2E);

        public override string ToString() =>
            (Modifiers.HasFlag(ModifierKeys.Control) ? "Ctrl+" : "") +
            (Modifiers.HasFlag(ModifierKeys.Alt) ? "Alt+" : "") +
            (Modifiers.HasFlag(ModifierKeys.Shift) ? "Shift+" : "") +
            (Modifiers.HasFlag(ModifierKeys.Windows) ? "Win+" : "") + KeyName(Key);

        internal static bool TryParse(string text, out ShortcutChord chord)
        {
            chord = default;
            if (string.IsNullOrEmpty(text) || text.Length > 64) return false;
            var parts = text.Split('+', StringSplitOptions.TrimEntries);
            if (!Keys.TryGetValue(parts[^1], out int key)) return false;
            var modifiers = ModifierKeys.None;
            for (int i = 0; i < parts.Length - 1; i++)
            {
                var modifier = parts[i].ToUpperInvariant() switch
                {
                    "CTRL" => ModifierKeys.Control, "ALT" => ModifierKeys.Alt,
                    "SHIFT" => ModifierKeys.Shift, "WIN" => ModifierKeys.Windows,
                    _ => ModifierKeys.None
                };
                if (modifier == ModifierKeys.None || (modifiers & modifier) != 0) return false;
                modifiers |= modifier;
            }
            chord = new(modifiers, key);
            return chord.Valid;
        }
    }

    // A message-only window outlives settings. Normal operation uses only WM_HOTKEY.
    internal sealed class SceneShortcuts : IDisposable
    {
        internal enum Command { Toggle, Present, Focus }
        private readonly HwndSource _source;
        private readonly Action<Command, int> _invoke;
        private readonly ShortcutChord[] _registered = new ShortcutChord[3];
        private readonly string[] _issues = new string[3];
        private string[] _requested;
        private const uint NoRepeat = 0x4000;
        private const int HotKey = 0x0312;

        [DllImport("user32.dll", SetLastError = true)] private static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, int key);
        [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hwnd, int id);

        internal string Issue(Command command) => _issues[(int)command];

        private static string[] Bindings(AppSetting setting) =>
            new[] { setting.ToggleShortcut, setting.PresentationShortcut,
                setting.EnableFocusBeacon && setting.FocusActivation == FocusActivation.Shortcut ? setting.FocusShortcut : "" };

        internal static bool Duplicate(AppSetting setting, Command command, string value)
        {
            if (!ShortcutChord.TryParse(value, out var candidate)) return false;
            var keys = Bindings(setting);
            for (int i = 0; i < keys.Length; i++)
                if (i != (int)command && ShortcutChord.TryParse(keys[i], out var other)
                    && candidate == other) return true;
            return false;
        }

        internal SceneShortcuts(Action<Command, int> invoke)
        {
            _invoke = invoke;
            try
            {
                _source = new HwndSource(new HwndSourceParameters("ClickShow shortcuts")
                {
                    ParentWindow = new IntPtr(-3), WindowStyle = 0
                });
                _source.AddHook(OnMessage);
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                _source?.Dispose();
                _source = null;
                AppLog.Warn(LogEvent.ShortcutService, ex);
            }
        }

        internal void Apply(AppSetting setting, Command? retry = null)
        {
            var keys = Bindings(setting);
            if (retry == null && keys.AsSpan().SequenceEqual(_requested)) return;
            var chords = new ShortcutChord[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                if (!ShortcutChord.TryParse(keys[i], out chords[i])) chords[i] = default;
                if (_registered[i] == default || _registered[i] == chords[i]) continue;
                UnregisterHotKey(_source.Handle, i + 1);
                _registered[i] = default;
            }
            for (int i = 0; i < keys.Length; i++)
            {
                var chord = chords[i];
                if (string.IsNullOrEmpty(keys[i]) || _registered[i] != default) _issues[i] = null;
                else if (chord == default) _issues[i] = "keyInvalid";
                else if (Array.IndexOf(_registered, chord) >= 0 || Array.IndexOf(chords, chord) < i)
                    _issues[i] = "keyDuplicate";
                // Editing an unrelated setting must never silently activate a failed shortcut.
                else if (retry != (Command)i && _requested?[i] == keys[i]
                    && _issues[i] is "keyUnavailable" or "keyFailed") continue;
                else if (_source == null) _issues[i] = "keyFailed";
                else if (!RegisterHotKey(_source.Handle, i + 1, (uint)chord.Modifiers | NoRepeat, chord.Key))
                {
                    int error = Marshal.GetLastWin32Error();
                    _issues[i] = error == 1409 ? "keyUnavailable" : "keyFailed";
                    AppLog.Warn(error == 1409 ? LogEvent.ShortcutUnavailable : LogEvent.ShortcutFailed,
                        win32: error, shortcut: (Command)i);
                }
                else
                {
                    if (_issues[i] != null) AppLog.Info(new(LogEvent.ShortcutRestored) { Shortcut = (Command)i });
                    _registered[i] = chord;
                    _issues[i] = null;
                }
            }
            _requested = keys;
        }

        private IntPtr OnMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg != HotKey) return IntPtr.Zero;
            int index = (int)wParam - 1;
            if ((uint)index < _registered.Length && _registered[index] is { Key: > 0 } chord
                && (lParam.ToInt64() >> 16) == chord.Key && (lParam.ToInt64() & 15) == (int)chord.Modifiers)
            {
                handled = true;
                _invoke((Command)index, chord.Key);
            }
            return IntPtr.Zero;
        }

        public void Dispose()
        {
            for (int i = 0; i < _registered.Length; i++)
                if (_registered[i] != default) UnregisterHotKey(_source.Handle, i + 1);
            _source?.Dispose();
        }
    }
}
