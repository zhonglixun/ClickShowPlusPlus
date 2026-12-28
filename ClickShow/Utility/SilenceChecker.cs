using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace ClickShow.Utility
{
    /// <summary>
    /// 判断一次点击是否应当静默（不显示特效）。
    /// </summary>
    public static class SilenceChecker
    {
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO info);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out RECT value, int size);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern bool IsZoomed(IntPtr hwnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder sb, int max);

        private static readonly int OwnProcessId = Process.GetCurrentProcess().Id;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        private const uint MONITOR_DEFAULTTONEAREST = 2;
        private const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
        private const int BorderlessTolerancePixels = 2;
        private const int GWL_STYLE = -16;
        private const int WS_CAPTION = 0x00C00000;
        private const int WS_THICKFRAME = 0x00040000;
        private const int ForegroundCacheMilliseconds = 120;
        private static readonly object ForegroundCacheSync = new object();
        private static ForegroundSnapshot _foregroundCache;
        private static long _foregroundCacheTicks;

        private sealed class ForegroundSnapshot
        {
            public IntPtr Window;
            public uint ProcessId;
            public string ProcessName;
            public string ExecutableName;
            public string ClassName;
            public bool IsDesktop;
            public bool IsFullscreen;
            public bool IsBorderlessFullscreen;
        }

        /// <summary>前台窗口句柄（供“抓取前台程序”等功能复用）。</summary>
        public static IntPtr GetForegroundWindowHandle()
        {
            return GetForegroundWindow();
        }

        /// <summary>
        /// 前台是否为独占全屏或无边框全屏窗口（忽略本程序与桌面）。
        /// 桌面通知用它避免在游戏、演示或全屏视频上弹出卡片。
        /// </summary>
        public static bool IsForegroundFullscreen()
        {
            try
            {
                var hwnd = GetForegroundWindow();
                if (hwnd == IntPtr.Zero)
                {
                    return false;
                }
                var snapshot = GetForegroundSnapshot(hwnd);
                if (snapshot.IsDesktop || snapshot.ProcessId == OwnProcessId)
                {
                    return false;
                }
                return snapshot.IsFullscreen || snapshot.IsBorderlessFullscreen;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>屏幕坐标下窗口所属进程的 exe 名（小写，含 .exe），失败返回 null。</summary>
        public static string GetProcessExeAtPoint(int x, int y)
        {
            try
            {
                var hwnd = WindowHelper.WindowAtPoint(x, y);
                if (hwnd == IntPtr.Zero)
                {
                    return null;
                }
                GetWindowThreadProcessId(hwnd, out var pid);
                if (pid == 0)
                {
                    return null;
                }
                var name = Process.GetProcessById((int)pid).ProcessName;
                return string.IsNullOrEmpty(name) ? null : (name + ".exe").ToLowerInvariant();
            }
            catch
            {
                return null;
            }
        }

        /// <summary>前台窗口进程的 exe 名（小写，含 .exe），失败返回 null。</summary>
        public static string GetForegroundProcessExe()
        {
            try
            {
                var hwnd = GetForegroundWindow();
                if (hwnd == IntPtr.Zero)
                {
                    return null;
                }
                GetWindowThreadProcessId(hwnd, out var pid);
                if (pid == 0)
                {
                    return null;
                }
                var name = Process.GetProcessById((int)pid).ProcessName;
                return string.IsNullOrEmpty(name) ? null : (name + ".exe").ToLowerInvariant();
            }
            catch
            {
                return null;
            }
        }

        internal static bool ShouldSuppress(IntPtr hwnd, bool fullscreen, bool borderlessFullscreen,
            HashSet<string> silentApps, HashSet<string> whitelist = null)
            => SuppressionReason(hwnd, fullscreen, borderlessFullscreen, silentApps, whitelist) != null;

        internal static string ExecutableFor(IntPtr hwnd) =>
            hwnd == IntPtr.Zero ? null : GetForegroundSnapshot(hwnd).ExecutableName;

        internal static string SuppressionReason(IntPtr hwnd, bool fullscreen, bool borderlessFullscreen,
            HashSet<string> silentApps, HashSet<string> whitelist)
        {
            if (hwnd == IntPtr.Zero) return null;
            var snapshot = GetForegroundSnapshot(hwnd);
            if (!ShouldSuppress(
                snapshot.ProcessId == OwnProcessId,
                snapshot.ProcessName,
                snapshot.ExecutableName,
                snapshot.IsDesktop,
                snapshot.IsFullscreen,
                snapshot.IsBorderlessFullscreen,
                fullscreen,
                borderlessFullscreen,
                silentApps,
                whitelist)) return null;
            if (snapshot.ProcessId == OwnProcessId) return "statusEditing";
            return silentApps != null && snapshot.ProcessName != null && (silentApps.Contains(snapshot.ProcessName)
                || silentApps.Contains(snapshot.ExecutableName)) ? "statusApp" : "statusFull";
        }

        internal static bool ShouldSuppress(
            bool ownProcess,
            string processName,
            string executableName,
            bool isDesktop,
            bool isFullscreen,
            bool isBorderlessFullscreen,
            bool fullscreen,
            bool borderlessFullscreen,
            HashSet<string> silentApps,
            HashSet<string> whitelist = null)
        {
            if (ownProcess) return true;
            var whitelisted = whitelist != null
                && (processName != null && whitelist.Contains(processName)
                    || executableName != null && whitelist.Contains(executableName));
            if (whitelisted) return false;
            return (processName != null && silentApps != null
                    && (silentApps.Contains(processName) || silentApps.Contains(executableName)))
                || (!isDesktop && ((fullscreen && isFullscreen)
                    || (borderlessFullscreen && isBorderlessFullscreen)));
        }

        internal static bool CoversMonitor(
            int left, int top, int right, int bottom,
            int monitorLeft, int monitorTop, int monitorRight, int monitorBottom,
            int tolerance = BorderlessTolerancePixels)
        {
            return right > left && bottom > top
                && left <= monitorLeft + tolerance
                && top <= monitorTop + tolerance
                && right >= monitorRight - tolerance
                && bottom >= monitorBottom - tolerance;
        }

        internal static bool IsBorderlessFullscreenCandidate(bool coversMonitor, bool zoomed, int style)
        {
            // With an auto-hidden taskbar, every ordinary maximized desktop window covers
            // the full monitor too. A normal framed maximize still has caption and resize
            // frame bits; popup-style borderless games do not.
            bool framedMaximized = zoomed
                && (style & WS_CAPTION) == WS_CAPTION
                && (style & WS_THICKFRAME) == WS_THICKFRAME;
            return coversMonitor && !framedMaximized;
        }

        private static ForegroundSnapshot GetForegroundSnapshot(IntPtr hwnd)
        {
            var now = Environment.TickCount64;
            lock (ForegroundCacheSync)
            {
                if (_foregroundCache != null
                    && _foregroundCache.Window == hwnd
                    && now - _foregroundCacheTicks <= ForegroundCacheMilliseconds)
                {
                    return _foregroundCache;
                }

                var snapshot = BuildForegroundSnapshot(hwnd);
                _foregroundCache = snapshot;
                _foregroundCacheTicks = now;
                return snapshot;
            }
        }

        private static ForegroundSnapshot BuildForegroundSnapshot(IntPtr hwnd)
        {
            var snapshot = new ForegroundSnapshot { Window = hwnd };
            try
            {
                GetWindowThreadProcessId(hwnd, out snapshot.ProcessId);
                if (snapshot.ProcessId != 0)
                {
                    using var process = Process.GetProcessById((int)snapshot.ProcessId);
                    snapshot.ProcessName = process.ProcessName?.ToLowerInvariant();
                    snapshot.ExecutableName = string.IsNullOrEmpty(snapshot.ProcessName)
                        ? null
                        : snapshot.ProcessName + ".exe";
                }
            }
            catch
            {
                // The process may have exited between the window and process query.
            }

            try
            {
                var className = new StringBuilder(64);
                GetClassName(hwnd, className, 64);
                snapshot.ClassName = className.ToString();
                snapshot.IsDesktop = snapshot.ClassName is "Progman" or "WorkerW";
            }
            catch
            {
            }

            try
            {
                if (!GetWindowRect(hwnd, out var wr))
                {
                    return snapshot;
                }

                var mon = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
                var mi = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
                if (!GetMonitorInfo(mon, ref mi))
                {
                    return snapshot;
                }

                snapshot.IsFullscreen = wr.Left == mi.rcMonitor.Left
                    && wr.Top == mi.rcMonitor.Top
                    && wr.Right == mi.rcMonitor.Right
                    && wr.Bottom == mi.rcMonitor.Bottom;

                if (!snapshot.IsFullscreen)
                {
                    // Borderless games can include invisible DWM resize borders in
                    // GetWindowRect. The extended frame is the area the user actually sees.
                    RECT visible;
                    if (DwmGetWindowAttribute(hwnd, DWMWA_EXTENDED_FRAME_BOUNDS,
                            out visible, Marshal.SizeOf<RECT>()) != 0)
                    {
                        visible = wr;
                    }
                    bool covers = CoversMonitor(
                        visible.Left, visible.Top, visible.Right, visible.Bottom,
                        mi.rcMonitor.Left, mi.rcMonitor.Top, mi.rcMonitor.Right, mi.rcMonitor.Bottom);
                    snapshot.IsBorderlessFullscreen = IsBorderlessFullscreenCandidate(
                        covers, IsZoomed(hwnd), GetWindowLong(hwnd, GWL_STYLE));
                }
            }
            catch
            {
            }

            return snapshot;
        }
    }
}
