using System;
using System.Runtime.InteropServices;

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
    }
}
