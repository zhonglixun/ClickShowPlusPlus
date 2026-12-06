using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using ClickShow.Settings;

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

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder sb, int max);

        [DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(POINT point);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int x;
            public int y;
        }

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
        }

        /// <summary>前台窗口句柄（供“抓取前台程序”等功能复用）。</summary>
        public static IntPtr GetForegroundWindowHandle()
        {
            return GetForegroundWindow();
        }

        /// <summary>屏幕坐标下窗口所属进程的 exe 名（小写，含 .exe），失败返回 null。</summary>
        public static string GetProcessExeAtPoint(int x, int y)
        {
            try
            {
                var hwnd = WindowFromPoint(new POINT { x = x, y = y });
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

        public static bool ShouldSuppress(AppSetting setting)
        {
            if (setting == null || !setting.SilenceEnabled)
            {
                return false;
            }

            var hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero)
            {
                return false;
            }

            var snapshot = GetForegroundSnapshot(hwnd);

            // 本程序自己的界面不显示特效（预览区负责演示，避免双重触发）
            if (snapshot.ProcessId == OwnProcessId)
            {
                return true;
            }

            // 指定程序静默：前台进程在列表中即静默（不限全屏）
            if (setting.SilentProcesses != null && setting.SilentProcesses.Count > 0)
            {
                if (!string.IsNullOrEmpty(snapshot.ProcessName))
                {
                    var exe = snapshot.ExecutableName;
                    var plain = snapshot.ProcessName;
                    if (setting.SilentProcesses.Any(item =>
                        (item ?? "").Trim().ToLowerInvariant() is { Length: > 0 } p
                        && (p == exe || p == plain)))
                    {
                        return true;
                    }
                }
            }

            // 全屏自动隐藏：前台窗口矩形铺满所在显示器
            if (!setting.FullscreenHide)
            {
                return false;
            }

            return snapshot.IsFullscreen && !snapshot.IsDesktop;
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
            }
            catch
            {
            }

            return snapshot;
        }
    }
}
