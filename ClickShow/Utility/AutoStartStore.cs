using System;
using System.IO;
using Microsoft.Win32;

namespace ClickShow.Utility
{
    internal static class AutoStartStore
    {
        private const string Run = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        private const string Name = "ClickShow";

        internal static bool Load()
        {
            // An isolated preview must never repair the installed copy's command.
            if (SettingsStore.IsIsolatedDataDirectory) return false;
            using var key = Registry.CurrentUser.OpenSubKey(Run);
            if (key?.GetValue(Name) is not string command || command.Length == 0) return false;
            if (Environment.ProcessPath != null && (!File.Exists(Executable(command))
                || !command.Contains("--silent", StringComparison.OrdinalIgnoreCase)))
                Save(true);
            return true;
        }

        internal static void Save(bool enabled)
        {
            if (SettingsStore.IsIsolatedDataDirectory) return;
            using var key = enabled ? Registry.CurrentUser.CreateSubKey(Run)
                : Registry.CurrentUser.OpenSubKey(Run, writable: true);
            if (enabled) key.SetValue(Name, $"\"{Environment.ProcessPath ?? Name}\" --silent");
            else key?.DeleteValue(Name, throwOnMissingValue: false);
        }

        internal static string Executable(string command)
        {
            if (string.IsNullOrWhiteSpace(command)) return null;
            command = command.Trim();
            if (command[0] == '"')
            {
                int end = command.IndexOf('"', 1);
                return end > 0 ? command[1..end] : null;
            }

            // Older versions stored unquoted paths, including paths containing spaces.
            int silent = command.IndexOf(" --silent", StringComparison.OrdinalIgnoreCase);
            return silent > 0 ? command[..silent].Trim() : command;
        }
    }
}
