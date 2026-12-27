using System;
using Microsoft.Win32;

namespace ClickShow.Utility
{
    /// <summary>
    /// 监听系统应用主题（浅色/深色）。
    /// </summary>
    public static class ThemeWatcher
    {
        public static bool IsLightTheme => ReadPersonalization("AppsUseLightTheme", true);

        internal static bool TransparencyEnabled => ReadPersonalization("EnableTransparency", false);

        private static bool ReadPersonalization(string name, bool fallback)
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                return key?.GetValue(name) is int value ? value != 0 : fallback;
            }
            catch
            {
                return fallback;
            }
        }

        public static event Action ThemeChanged;

        static ThemeWatcher()
        {
            SystemEvents.UserPreferenceChanged += (sender, e) =>
            {
                if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Accessibility)
                {
                    ThemeChanged?.Invoke();
                }
            };
        }
    }
}
