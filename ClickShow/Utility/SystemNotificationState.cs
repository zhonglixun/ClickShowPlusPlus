using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace ClickShow.Utility
{
    /// <summary>
    /// Checks whether Windows currently accepts desktop notifications
    /// (quiet hours / do not disturb, presentation mode, locked session, or
    /// the global notification switch). Custom notification windows bypass
    /// the native toast pipeline, so they must honour these states themselves.
    /// </summary>
    public static class SystemNotificationState
    {
        private const int QunsAcceptsNotifications = 5;

        [DllImport("shell32.dll")]
        private static extern int SHQueryUserNotificationState(out int state);

        public static bool AreDesktopNotificationsAllowed()
        {
            if (!IsWindowsNotificationSwitchEnabled())
            {
                return false;
            }
            try
            {
                if (SHQueryUserNotificationState(out var state) == 0)
                {
                    return state == QunsAcceptsNotifications;
                }
            }
            catch
            {
                // Fail open: a missing shell API must not silence all notices.
            }
            return true;
        }

        private static bool IsWindowsNotificationSwitchEnabled()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\PushNotifications");
                if (key?.GetValue("ToastEnabled") is int enabled)
                {
                    return enabled != 0;
                }
            }
            catch
            {
            }
            return true;
        }
    }
}
