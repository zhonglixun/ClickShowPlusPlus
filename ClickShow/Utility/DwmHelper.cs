using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace ClickShow.Utility
{
    public static class DwmHelper
    {
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
        private const int DWMWA_MICA_EFFECT = 1029;
        private const int DWMWCP_ROUND = 2;
        private const int DWMSBT_NONE = 1;
        private const int DWMSBT_MAINWINDOW = 2;      // Mica
        private const int DWMSBT_TRANSIENTWINDOW = 3; // Desktop Acrylic

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        /// <summary>
        /// 深色标题栏（Win10 2004+/Win11）。老系统属性不存在，静默跳过（标题栏保持亮色）。
        /// </summary>
        public static void ApplyDarkTitleBar(Window window, bool dark)
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero)
            {
                return;
            }
            var value = dark ? 1 : 0;
            if (DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref value, sizeof(int)) != 0)
            {
                DwmSetWindowAttribute(hwnd, 19, ref value, sizeof(int));
            }
        }

        /// <summary>Win11 圆角窗口（DWMWA_WINDOW_CORNER_PREFERENCE）；Win10 上属性不存在，静默跳过。</summary>
        public static void ApplyRoundedCorners(Window window)
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero)
            {
                return;
            }
            var value = DWMWCP_ROUND;
            DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref value, sizeof(int));
        }

        /// <summary>
        /// Only the settings windows opt in. WindowChrome extends the frame;
        /// the root stays opaque until DWM has accepted a backdrop.
        /// </summary>
        internal static void AttachBackdrop(Window window, Border surface, string tintKey = "DialogSurface")
        {
            bool nativeBackdrop = false;
            // Activation changes the visible material, not DWM configuration.
            // Leave the native backdrop attached so returning to the window
            // never needs another DWM call or an extra click.
            void PaintSurface()
            {
                surface.SetResourceReference(Border.BackgroundProperty,
                    SurfaceKey(nativeBackdrop, window.IsActive, SystemParameters.HighContrast, tintKey));
            }

            void Refresh()
            {
                var hwnd = new WindowInteropHelper(window).Handle;
                if (hwnd == IntPtr.Zero || HwndSource.FromHwnd(hwnd)?.CompositionTarget is not HwndTarget target)
                    return;

                ApplyDarkTitleBar(window, !App.IsCurrentThemeLight);
                bool Set(int attribute, int value) =>
                    DwmSetWindowAttribute(hwnd, attribute, ref value, sizeof(int)) == 0;
                nativeBackdrop = SetBackdrop(Environment.OSVersion.Version.Build,
                    ThemeWatcher.TransparencyEnabled, SystemParameters.HighContrast, Set);
                // Also cover pixels outside the rounded border on systems without native corners.
                target.BackgroundColor = !nativeBackdrop && window.TryFindResource("Bg") is SolidColorBrush bg
                    ? bg.Color : Colors.Transparent;
                PaintSurface();
            }

            window.SourceInitialized += (_, _) =>
            {
                ApplyRoundedCorners(window);
                Refresh();
                App.WindowThemeChanged += Refresh;
            };
            window.Activated += (_, _) => PaintSurface();
            window.Deactivated += (_, _) => PaintSurface();
            window.DpiChanged += (_, _) => Refresh();
            window.Closed += (_, _) => App.WindowThemeChanged -= Refresh;
        }

        internal static string SurfaceKey(bool nativeBackdrop, bool isActive, bool highContrast, string tintKey) =>
            highContrast ? "Bg" : nativeBackdrop && isActive ? tintKey : "RestingSurface";

        // True means that the WPF surface can safely expose the system material.
        internal static bool SetBackdrop(int build, bool transparency, bool highContrast, Func<int, int, bool> set)
        {
            if (build < 22000) return false;
            var enabled = transparency && !highContrast;
            if (build < 22621)
            {
                // Only the original Windows 11 builds need the legacy Mica flag.
                return set(DWMWA_MICA_EFFECT, enabled ? 1 : 0) && enabled;
            }

            if (!enabled)
            {
                set(DWMWA_SYSTEMBACKDROP_TYPE, DWMSBT_NONE);
                return false;
            }

            return set(DWMWA_SYSTEMBACKDROP_TYPE, DWMSBT_TRANSIENTWINDOW)
                || set(DWMWA_SYSTEMBACKDROP_TYPE, DWMSBT_MAINWINDOW);
        }
    }
}
