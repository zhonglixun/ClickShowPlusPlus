using System;
using System.Drawing;
using System.Windows.Forms;
using ClickShow.Entities;

namespace ClickShow
{
    // Only a completed tap can pair with the next down. The first down never waits.
    internal sealed class DoubleTap
    {
        private (MouseButtons Key, Point Origin, IntPtr Window, double Started, double? Released) _first;
        internal double FirstDown => _first.Started;

        public bool Press(MouseButtons key, Point point, IntPtr foreground, double now)
        {
            if (foreground == IntPtr.Zero || !double.IsFinite(now)
                || key is not (MouseButtons.Left or MouseButtons.Right or MouseButtons.Middle
                    or MouseButtons.XButton1 or MouseButtons.XButton2))
            {
                Clear();
                return false;
            }

            if (_first.Released is double released && now >= released
                && _first.Key == key && _first.Window == foreground
                && now <= _first.Started + SystemInformation.DoubleClickTime / 1000d
                && Within(point, SystemInformation.DoubleClickSize))
            {
                Clear();
                return true;
            }

            _first = (key, point, foreground, now, null);
            return false;
        }

        public void Release(MouseButtons key, Point point, double now)
        {
            // The owner also calls Clear when a drag crosses the threshold and returns.
            if (_first.Window == IntPtr.Zero || _first.Key != key || _first.Released.HasValue
                || !double.IsFinite(now) || now < _first.Started
                || now >= _first.Started + MouseButtonState.HoldSeconds
                || !DragBounds(_first.Origin).Contains(point))
            {
                Clear();
                return;
            }
            _first.Released = now;
        }

        internal static Rectangle DragBounds(Point origin) => Bounds(origin, SystemInformation.DragSize);

        // Windows reports the full, centered rectangle in screen pixels, not a radius.
        private bool Within(Point point, Size size) => Bounds(_first.Origin, size).Contains(point);
        private static Rectangle Bounds(Point origin, Size size) =>
            new(origin.X - size.Width / 2, origin.Y - size.Height / 2, size.Width, size.Height);

        public void Clear() => _first = default;
    }
}
