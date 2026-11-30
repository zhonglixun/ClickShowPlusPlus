using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ClickShow.Utility
{
    public static class DwmHelper
    {
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
        private const int DWMWA_MICA_EFFECT = 1029;
        private const int DWMWCP_ROUND = 2;
        private const int DWMSBT_MAINWINDOW = 2;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        [DllImport("dwmapi.dll")]
        private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS margins);

        [StructLayout(LayoutKind.Sequential)]
        private struct MARGINS
        {
            public int Left;
            public int Right;
            public int Top;
            public int Bottom;
        }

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
        /// Win11 Mica 背景。22000 使用旧版 Mica 开关，22621+ 使用 SYSTEMBACKDROP_TYPE。
        /// 调用方必须在失败时显示实色回退层，避免透明窗口穿透到桌面。
        /// </summary>
        public static bool TryApplyMica(Window window, bool dark)
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero || Environment.OSVersion.Version.Build < 22000)
            {
                return false;
            }

            var darkValue = dark ? 1 : 0;
            var corner = DWMWCP_ROUND;
            var margins = new MARGINS { Left = -1, Right = -1, Top = -1, Bottom = -1 };

            // 深色标题栏/圆角不是 Mica 的必要条件，但共同决定 Fluent 外观是否完整。
            if (DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkValue, sizeof(int)) != 0)
            {
                DwmSetWindowAttribute(hwnd, 19, ref darkValue, sizeof(int));
            }
            if (DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int)) != 0)
            {
                return false;
            }
            if (DwmExtendFrameIntoClientArea(hwnd, ref margins) != 0)
            {
                return false;
            }

            var backdrop = DWMSBT_MAINWINDOW;
            if (DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int)) == 0)
            {
                return true;
            }

            // 22000 尚未提供 SYSTEMBACKDROP_TYPE，使用该版本的 Mica 开关。
            var micaEnabled = 1;
            return DwmSetWindowAttribute(hwnd, DWMWA_MICA_EFFECT, ref micaEnabled, sizeof(int)) == 0;
        }
    }
}
