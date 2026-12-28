using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;

namespace ClickShow.Utility
{
    /// <summary>
    /// 查询指定屏幕坐标所在显示器的 DPI，用于特效窗口一次性正确落位。
    /// </summary>
    public static class MonitorHelper
    {
        internal static Dictionary<string, Rectangle> ConnectedDisplays()
        {
            var result = new Dictionary<string, Rectangle>(StringComparer.OrdinalIgnoreCase);
            foreach (var screen in System.Windows.Forms.Screen.AllScreens)
                result[screen.DeviceName] = screen.Bounds;
            return result;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEX lpmi);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool EnumDisplaySettings(string deviceName, int modeNum, ref DEVMODE devMode);

        [DllImport("Shcore.dll")]
        private static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, ref uint dpiX, ref uint dpiY);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int x;
            public int y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct MONITORINFOEX
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string szDevice;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmDeviceName;
            public short dmSpecVersion;
            public short dmDriverVersion;
            public short dmSize;
            public short dmDriverExtra;
            public int dmFields;
            public int dmPositionX;
            public int dmPositionY;
            public int dmDisplayOrientation;
            public int dmDisplayFixedOutput;
            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel;
            public int dmPelsWidth;
            public int dmPelsHeight;
            public int dmDisplayFlags;
            public int dmDisplayFrequency;
            public int dmICMMethod;
            public int dmICMIntent;
            public int dmMediaType;
            public int dmDitherType;
            public int dmReserved1;
            public int dmReserved2;
            public int dmPanningWidth;
            public int dmPanningHeight;
        }

        private const uint MONITOR_DEFAULTTONEAREST = 2;
        private const int MDT_EFFECTIVE_DPI = 0;
        private const int ENUM_CURRENT_SETTINGS = -1;

        public static IntPtr GetMonitorHandleForPoint(int x, int y)
        {
            return MonitorFromPoint(new POINT { x = x, y = y }, MONITOR_DEFAULTTONEAREST);
        }

        /// <summary>返回指定显示器句柄对应的缩放比例（96dpi=1.0）。</summary>
        public static double GetDpiScaleForMonitor(IntPtr monitor)
        {
            if (monitor == IntPtr.Zero)
            {
                return 1.0;
            }

            try
            {
                uint dpiX = 96, dpiY = 96;
                if (GetDpiForMonitor(monitor, MDT_EFFECTIVE_DPI, ref dpiX, ref dpiY) == 0 && dpiX > 0)
                {
                    return dpiX / 96.0;
                }
            }
            catch
            {
            }

            return 1.0;
        }

        /// <summary>返回该坐标所在显示器的当前刷新率；无法读取时返回 0。</summary>
        public static int GetRefreshRateForPoint(int x, int y)
        {
            var monitor = GetMonitorHandleForPoint(x, y);
            return monitor == IntPtr.Zero ? 0 : GetRefreshRateForMonitor(monitor);
        }

        public static int GetRefreshRateForMonitor(IntPtr monitor)
        {
            try
            {
                var info = new MONITORINFOEX
                {
                    cbSize = Marshal.SizeOf<MONITORINFOEX>()
                };
                if (!GetMonitorInfo(monitor, ref info) || string.IsNullOrEmpty(info.szDevice))
                {
                    return 0;
                }

                var mode = new DEVMODE
                {
                    dmSize = (short)Marshal.SizeOf<DEVMODE>()
                };
                if (!EnumDisplaySettings(info.szDevice, ENUM_CURRENT_SETTINGS, ref mode))
                {
                    return 0;
                }

                return mode.dmDisplayFrequency > 1 ? mode.dmDisplayFrequency : 0;
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>返回该坐标所在显示器的缩放比例（96dpi=1.0），失败回退 1.0。</summary>
        public static double GetDpiScaleForPoint(int x, int y)
        {
            return GetDpiScaleForMonitor(GetMonitorHandleForPoint(x, y));
        }

        /// <summary>
        /// 返回该坐标所在显示器的工作区边界（物理像素，默认不含任务栏）。
        /// 用于创建一个静止的透明覆盖窗口，让反馈元素在窗口内部移动，
        /// 同时避免覆盖任务栏、触发通知区重绘。
        /// </summary>
        public static bool TryGetMonitorBoundsForPoint(
            int x,
            int y,
            out int left,
            out int top,
            out int width,
            out int height,
            bool includeTaskbar = false)
        {
            left = 0;
            top = 0;
            width = 0;
            height = 0;
            try
            {
                var monitor = MonitorFromPoint(
                    new POINT { x = x, y = y },
                    MONITOR_DEFAULTTONEAREST);
                if (monitor == IntPtr.Zero)
                {
                    return false;
                }

                var info = new MONITORINFOEX
                {
                    cbSize = Marshal.SizeOf<MONITORINFOEX>()
                };
                if (!GetMonitorInfo(monitor, ref info))
                {
                    return false;
                }

                var bounds = includeTaskbar ? info.rcMonitor : info.rcWork;
                left = bounds.Left;
                top = bounds.Top;
                width = bounds.Right - bounds.Left;
                height = bounds.Bottom - bounds.Top;
                return width > 0 && height > 0;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>判断屏幕坐标是否在所在显示器的工作区内。</summary>
        public static bool IsPointInWorkArea(int x, int y)
        {
            try
            {
                var monitor = MonitorFromPoint(
                    new POINT { x = x, y = y },
                    MONITOR_DEFAULTTONEAREST);
                if (monitor == IntPtr.Zero)
                {
                    return true;
                }

                var info = new MONITORINFOEX
                {
                    cbSize = Marshal.SizeOf<MONITORINFOEX>()
                };
                if (!GetMonitorInfo(monitor, ref info))
                {
                    return true;
                }

                return x >= info.rcWork.Left
                    && x < info.rcWork.Right
                    && y >= info.rcWork.Top
                    && y < info.rcWork.Bottom;
            }
            catch
            {
                return true;
            }
        }
    }
}
