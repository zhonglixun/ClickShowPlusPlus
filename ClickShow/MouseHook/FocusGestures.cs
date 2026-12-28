using System;
using System.Drawing;
using System.Windows.Forms;
using ClickShow.Utility;

namespace ClickShow.MouseHook
{
    // Wait for the second release: Ctrl, Ctrl+C must not be mistaken for two taps.
    internal sealed class ControlDoubleTap(Keys selected)
    {
        private long? _pressed, _first;
        private IntPtr _keyboard;

        internal void Interrupt()
        {
            _pressed = _first = null;
        }

        internal bool Input(Keys control, bool down, long now, bool modified = false, IntPtr keyboard = default)
        {
            if (control != selected || modified)
            {
                Interrupt();
                return false;
            }
            if (_keyboard != keyboard)
            {
                Interrupt();
                _keyboard = keyboard;
            }
            if (down)
            {
                _pressed ??= now;
                return false;
            }

            var start = _pressed;
            _pressed = null;
            if (start == null || now - start.Value >= 300)
            {
                Interrupt();
                return false;
            }
            bool pair = _first is long previous && start.Value - previous <= SystemInformation.DoubleClickTime;
            _first = pair ? null : start;
            return pair;
        }
    }

    internal sealed class MouseShake
    {
        private Axis _x, _y;
        private Rectangle _screen;
        private int _distance;
        private long _ready, _last;
        private bool _started;

        internal void Interrupt()
        {
            _started = false;
            _ready = 0;
        }

        internal bool Move(int x, int y, long now)
        {
            if (!_screen.Contains(x, y))
            {
                Interrupt();
                if (!MonitorHelper.TryGetMonitorBoundsForPoint(x, y, out int left, out int top,
                    out int width, out int height, includeTaskbar: true)) return false;
                _screen = new(left, top, width, height);
                _distance = (int)Math.Round(96 * MonitorHelper.GetDpiScaleForPoint(x, y));
            }
            return Move(x, y, _distance, now);
        }

        internal bool Move(int x, int y, int distance, long now)
        {
            if (now < _ready) return false;
            if (now - _last > 250) Interrupt();
            _last = now;
            if (!_started)
            {
                _x = new Axis(x);
                _y = new Axis(y);
                _started = true;
                return false;
            }
            if (!_x.Stroke(x, distance, now) && !_y.Stroke(y, distance, now)) return false;
            _started = false;
            _ready = now + 1500;
            return true;
        }

        // Measure from each turning point, not per sample. Four strokes require three reversals.
        private struct Axis(int origin)
        {
            private int _peak = origin, _direction;
            private long? _first, _second, _third;

            internal bool Stroke(int position, int distance, long now)
            {
                int delta = position - _peak;
                if (_direction * delta > 0)
                {
                    _peak = position;
                    return false;
                }
                if (Math.Abs(delta) < distance) return false;
                _direction = Math.Sign(delta);
                _peak = position;
                bool shook = _first is long first && now - first <= 650;
                (_first, _second, _third) = (_second, _third, now);
                return shook;
            }
        }
    }
}
