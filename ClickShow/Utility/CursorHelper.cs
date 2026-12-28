using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ClickShow.Utility
{
    /// <summary>
    /// 轻量识别当前系统光标形状，用于跳过文字选择拖动时的按住反馈。
    /// </summary>
    public static class CursorHelper
    {
        private const int IdcIBeam = 32513;
        private const uint CursorShowing = 0x00000001;
        private static readonly IntPtr IBeamCursor = LoadCursor(IntPtr.Zero, (IntPtr)IdcIBeam);

        [StructLayout(LayoutKind.Sequential)]
        private struct CursorInfo
        {
            public int Size;
            public int Flags;
            public IntPtr Handle;
            public Point ScreenPosition;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Point
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        private static extern bool GetCursorInfo(ref CursorInfo info);

        [DllImport("user32.dll")]
        private static extern IntPtr LoadCursor(IntPtr instance, IntPtr cursorName);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int virtualKey);

        internal static bool KeyDown(int key) => key != 0 && (GetAsyncKeyState(key) & 0x8000) != 0;

        // Sample modifier state for mouse actions or Ctrl taps. Never collect typed text.
        internal static Keys Modifiers() =>
            (KeyDown((int)Keys.ControlKey) ? Keys.Control : 0)
            | (KeyDown((int)Keys.ShiftKey) ? Keys.Shift : 0)
            | (KeyDown((int)Keys.Menu) ? Keys.Alt : 0)
            | (KeyDown((int)Keys.LWin) || KeyDown((int)Keys.RWin) ? Keys.LWin : 0);

        public static bool IsTextCursor()
        {
            try
            {
                var info = new CursorInfo
                {
                    Size = Marshal.SizeOf<CursorInfo>()
                };
                return GetCursorInfo(ref info)
                    && (info.Flags & CursorShowing) != 0
                    && info.Handle == IBeamCursor;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>读取物理鼠标键状态，用于修复丢失 MouseUp 后残留的按住环。</summary>
        public static bool IsMouseButtonDown(MouseButtons button)
        {
            var virtualKey = button switch
            {
                MouseButtons.Left => 0x01,
                MouseButtons.Right => 0x02,
                MouseButtons.Middle => 0x04,
                MouseButtons.XButton1 => 0x05,
                MouseButtons.XButton2 => 0x06,
                _ => 0
            };

            return KeyDown(virtualKey);
        }
    }
}
