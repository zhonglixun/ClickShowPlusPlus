using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using ClickShow.Utility;

namespace ClickShow
{
    /// <summary>
    /// Cursor-following dot rendered by a native layered window.
    /// The dot bitmap is cached and reused while only its destination moves.
    /// </summary>
    internal sealed class HoverDotOverlay : IDisposable
    {
        private readonly NativeLayeredWindow _window = new NativeLayeredWindow();
        private string _colorHex = "#60FFFF5A";
        private double _sizeDip = 60;
        private int _bitmapSize;
        private IntPtr _bitmapMonitor;
        private double _bitmapDpi;
        private bool _disposed;

        public void SetAppearance(string colorHex, double sizeDip)
        {
            if (_disposed)
            {
                return;
            }

            _colorHex = string.IsNullOrWhiteSpace(colorHex) ? "#60FFFF5A" : colorHex;
            _sizeDip = Math.Clamp(sizeDip, 4, 512);
            RedrawForCursor();
        }

        public void MoveTo(int screenX, int screenY)
        {
            if (_disposed)
            {
                return;
            }

            var monitor = MonitorHelper.GetMonitorHandleForPoint(screenX, screenY);
            var dpi = MonitorHelper.GetDpiScaleForMonitor(monitor);
            var size = Math.Max(1, (int)Math.Round(_sizeDip * dpi));
            if (size != _bitmapSize
                || monitor != _bitmapMonitor
                || Math.Abs(dpi - _bitmapDpi) > 0.001)
            {
                RenderBitmap(size, dpi, monitor);
            }

            _window.Present(
                screenX - (size + 1) / 2,
                screenY - (size + 1) / 2);
        }

        public void MoveToCursor()
        {
            if (GetCursorPos(out var point))
            {
                MoveTo(point.X, point.Y);
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _window.Dispose();
        }

        private void RedrawForCursor()
        {
            if (GetCursorPos(out var point))
            {
                MoveTo(point.X, point.Y);
            }
            else
            {
                _bitmapSize = 0;
            }
        }

        private void RenderBitmap(int size, double dpi, IntPtr monitor)
        {
            _bitmapSize = size;
            _bitmapDpi = dpi;
            _bitmapMonitor = monitor;
            var color = ParseColor(_colorHex);
            _window.Render(size, size, graphics =>
            {
                graphics.Clear(Color.Transparent);
                graphics.CompositingMode = CompositingMode.SourceOver;
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                using (var brush = new SolidBrush(color))
                {
                    var inset = Math.Max(0.5f, (float)(0.5 * dpi));
                    var diameter = Math.Max(1f, size - inset * 2);
                    graphics.FillEllipse(brush, inset, inset, diameter, diameter);
                }
            });
        }

        private static Color ParseColor(string value)
        {
            try
            {
                var text = (value ?? string.Empty).Trim().TrimStart('#');
                if (text.Length == 6)
                {
                    text = "FF" + text;
                }
                if (text.Length == 8
                    && uint.TryParse(text, System.Globalization.NumberStyles.HexNumber, null, out var argb))
                {
                    return Color.FromArgb(
                        (int)(argb >> 24),
                        (int)((argb >> 16) & 0xFF),
                        (int)((argb >> 8) & 0xFF),
                        (int)(argb & 0xFF));
                }
            }
            catch
            {
            }

            return Color.FromArgb(0x60, 0xFF, 0xFF, 0x5A);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out NativePoint point);
    }
}
