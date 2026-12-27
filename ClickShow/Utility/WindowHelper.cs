using System;
using System.Runtime.InteropServices;
using System.Text;

namespace ClickShow
{
    public class WindowHelper
    {
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int GWL_EXSTYLE = (-20);
        private const uint GA_ROOT = 2;
        private const uint GW_HWNDNEXT = 2;

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

        [DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(POINT point);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr hwnd, uint command);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);

        [DllImport("user32.dll")]
        private static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hwnd, StringBuilder className, int maxCount);

        [DllImport("user32.dll")]
        private static extern bool GetGUIThreadInfo(uint threadId, ref GUITHREADINFO info);

        private const uint GUI_INMOVESIZE = 0x00000002;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct GUITHREADINFO
        {
            public int cbSize;
            public uint flags;
            public IntPtr hwndActive;
            public IntPtr hwndFocus;
            public IntPtr hwndCapture;
            public IntPtr hwndMenuOwner;
            public IntPtr hwndMoveSize;
            public IntPtr hwndCaret;
            public RECT rcCaret;
        }

        // Some custom title bars use mouse capture + SetWindowPos instead
        // of entering the Windows move loop. Capture alone is also common
        // in editors and sliders, so require a moving window in that case.
        internal struct ForegroundMoveTracker
        {
            private IntPtr _capturedWindow;
            private int _left, _top;
            private bool _moving;

            internal bool IsActive()
            {
                var info = new GUITHREADINFO { cbSize = Marshal.SizeOf<GUITHREADINFO>() };
                // A zero thread ID queries the foreground thread in one call.
                if (GetGUIThreadInfo(0, ref info))
                {
                    if ((info.flags & GUI_INMOVESIZE) != 0) return true;
                    if (info.hwndCapture != IntPtr.Zero && info.hwndActive != IntPtr.Zero)
                    {
                        if (_moving && _capturedWindow == info.hwndActive) return true;
                        if (GetWindowRect(info.hwndActive, out var rect))
                            return TrackCapture(info.hwndActive, rect.Left, rect.Top);
                    }
                }
                this = default;
                return false;
            }

            internal bool TrackCapture(IntPtr window, int left, int top)
            {
                _moving = window != IntPtr.Zero && _capturedWindow == window
                    && (_moving || _left != left || _top != top);
                _capturedWindow = window;
                _left = left;
                _top = top;
                return _moving;
            }
        }

        internal static bool IsOwnOverlayWindow(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero)
            {
                return false;
            }
            var className = new StringBuilder(96);
            return GetClassName(hwnd, className, className.Capacity) > 0
                && className.ToString().StartsWith(NativeLayeredWindow.WindowClassPrefix, StringComparison.Ordinal);
        }

        // WindowFromPoint returns visible WS_EX_TRANSPARENT layered windows even though
        // mouse input passes through them. Persistent idle surfaces therefore have to be
        // skipped explicitly when finding the real window under the pointer.
        internal static IntPtr WindowAtPoint(int x, int y)
        {
            var point = new POINT { X = x, Y = y };
            var hwnd = WindowFromPoint(point);
            if (!IsOwnOverlayWindow(hwnd))
            {
                return hwnd;
            }
            var candidate = GetWindow(hwnd, GW_HWNDNEXT);
            while (candidate != IntPtr.Zero)
            {
                if (!IsOwnOverlayWindow(candidate) && IsWindowVisible(candidate) && !IsIconic(candidate)
                    && GetWindowRect(candidate, out var rect)
                    && x >= rect.Left && x < rect.Right && y >= rect.Top && y < rect.Bottom)
                {
                    return candidate;
                }
                candidate = GetWindow(candidate, GW_HWNDNEXT);
            }
            return IntPtr.Zero;
        }

        /// <summary>
        /// 让鼠标事件穿透
        /// https://stackoverflow.com/questions/2842667/how-to-create-a-semi-transparent-window-in-wpf-that-allows-mouse-events-to-pass
        /// </summary>
        /// <param name="hwnd"></param>
        public static void SetWindowExTransparent(IntPtr hwnd)
        {
            var extendedStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            SetWindowLong(hwnd, GWL_EXSTYLE, extendedStyle | WS_EX_TRANSPARENT | WS_EX_NOACTIVATE);
        }

        /// <summary>
        /// 判断屏幕坐标是否落在任务栏或通知区域窗口上。
        /// 这些区域不应该触发滚轮提示，否则置顶提示层会干扰任务栏自身的悬停重绘。
        /// </summary>
        public static bool IsTaskbarPoint(int x, int y)
        {
            try
            {
                var hwnd = WindowAtPoint(x, y);
                if (hwnd == IntPtr.Zero)
                {
                    return false;
                }

                var root = GetAncestor(hwnd, GA_ROOT);
                return IsTaskbarWindow(hwnd) || IsTaskbarWindow(root);
            }
            catch
            {
                return false;
            }
        }

        internal static IntPtr RootAtPoint(int x, int y)
        {
            var target = WindowAtPoint(x, y);
            return target == IntPtr.Zero ? IntPtr.Zero : GetAncestor(target, GA_ROOT);
        }

        internal static bool IsRootAtPoint(IntPtr root, int x, int y) =>
            root != IntPtr.Zero && RootAtPoint(x, y) == root;

        private static bool IsTaskbarWindow(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero)
            {
                return false;
            }

            var className = new StringBuilder(96);
            if (GetClassName(hwnd, className, className.Capacity) <= 0)
            {
                return false;
            }

            return className.ToString() is
                "Shell_TrayWnd" or
                "Shell_SecondaryTrayWnd" or
                "NotifyIconOverflowWindow" or
                "TopLevelWindowForOverflowXamlIsland";
        }

        #region SetWindowPos

        /// <summary>
        ///     Special window handles
        /// </summary>
        public enum SpecialWindowHandles
        {
            // ReSharper disable InconsistentNaming
            /// <summary>
            ///     Places the window at the top of the Z order.
            /// </summary>
            HWND_TOP = 0,
            /// <summary>
            ///     Places the window at the bottom of the Z order. If the hWnd parameter identifies a topmost window, the window loses its topmost status and is placed at the bottom of all other windows.
            /// </summary>
            HWND_BOTTOM = 1,
            /// <summary>
            ///     Places the window above all non-topmost windows. The window maintains its topmost position even when it is deactivated.
            /// </summary>
            HWND_TOPMOST = -1,
            /// <summary>
            ///     Places the window above all non-topmost windows (that is, behind all topmost windows). This flag has no effect if the window is already a non-topmost window.
            /// </summary>
            HWND_NOTOPMOST = -2
            // ReSharper restore InconsistentNaming
        }

        [Flags]
        public enum SetWindowPosFlags : uint
        {
            // ReSharper disable InconsistentNaming

            /// <summary>
            ///     If the calling thread and the thread that owns the window are attached to different input queues, the system posts the request to the thread that owns the window. This prevents the calling thread from blocking its execution while other threads process the request.
            /// </summary>
            SWP_ASYNCWINDOWPOS = 0x4000,

            /// <summary>
            ///     Prevents generation of the WM_SYNCPAINT message.
            /// </summary>
            SWP_DEFERERASE = 0x2000,

            /// <summary>
            ///     Draws a frame (defined in the window's class description) around the window.
            /// </summary>
            SWP_DRAWFRAME = 0x0020,

            /// <summary>
            ///     Applies new frame styles set using the SetWindowLong function. Sends a WM_NCCALCSIZE message to the window, even if the window's size is not being changed. If this flag is not specified, WM_NCCALCSIZE is sent only when the window's size is being changed.
            /// </summary>
            SWP_FRAMECHANGED = 0x0020,

            /// <summary>
            ///     Hides the window.
            /// </summary>
            SWP_HIDEWINDOW = 0x0080,

            /// <summary>
            ///     Does not activate the window. If this flag is not set, the window is activated and moved to the top of either the topmost or non-topmost group (depending on the setting of the hWndInsertAfter parameter).
            /// </summary>
            SWP_NOACTIVATE = 0x0010,

            /// <summary>
            ///     Discards the entire contents of the client area. If this flag is not specified, the valid contents of the client area are saved and copied back into the client area after the window is sized or repositioned.
            /// </summary>
            SWP_NOCOPYBITS = 0x0100,

            /// <summary>
            ///     Retains the current position (ignores X and Y parameters).
            /// </summary>
            SWP_NOMOVE = 0x0002,

            /// <summary>
            ///     Does not change the owner window's position in the Z order.
            /// </summary>
            SWP_NOOWNERZORDER = 0x0200,

            /// <summary>
            ///     Does not redraw changes. If this flag is set, no repainting of any kind occurs. This applies to the client area, the nonclient area (including the title bar and scroll bars), and any part of the parent window uncovered as a result of the window being moved. When this flag is set, the application must explicitly invalidate or redraw any parts of the window and parent window that need redrawing.
            /// </summary>
            SWP_NOREDRAW = 0x0008,

            /// <summary>
            ///     Same as the SWP_NOOWNERZORDER flag.
            /// </summary>
            SWP_NOREPOSITION = 0x0200,

            /// <summary>
            ///     Prevents the window from receiving the WM_WINDOWPOSCHANGING message.
            /// </summary>
            SWP_NOSENDCHANGING = 0x0400,

            /// <summary>
            ///     Retains the current size (ignores the cx and cy parameters).
            /// </summary>
            SWP_NOSIZE = 0x0001,

            /// <summary>
            ///     Retains the current Z order (ignores the hWndInsertAfter parameter).
            /// </summary>
            SWP_NOZORDER = 0x0004,

            /// <summary>
            ///     Displays the window.
            /// </summary>
            SWP_SHOWWINDOW = 0x0040,

            // ReSharper restore InconsistentNaming
        }

        [DllImport("user32.dll", SetLastError = true)]
        internal static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, SetWindowPosFlags uFlags);
        #endregion

    }
}
