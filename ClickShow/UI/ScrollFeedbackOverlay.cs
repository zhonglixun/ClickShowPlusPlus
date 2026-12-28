using System;
using System.Drawing;
using System.Runtime.InteropServices;
using ClickShow.Settings;
using ClickShow.Utility;

namespace ClickShow
{
    public enum ScrollDirection { Up, Down, Left, Right }

    // All motion and HWNDs belong to the effects thread. At most two sprites
    // are alive: the current direction and the previous one during a turn.
    internal sealed class ScrollFeedbackOverlay : IDisposable
    {
        private sealed class Layer : IDisposable
        {
            internal readonly ScrollMotionState Motion = new();
            private readonly ScrollGlyphRenderer _glyph = new();
            private NativeLayeredWindow _window;
            private (int X, int Y, byte Alpha)? _last;
            private int _argb;
            private double _start;

            internal void Impulse(int argb, ScrollDirection direction, int delta,
                int travel, double start, double now)
            {
                _argb = argb;
                _start = start;
                Motion.AddImpulse(direction, delta, travel, now);
            }

            internal void Prewarm() => _window ??= new NativeLayeredWindow();

            internal bool Paint(int x, int y, double dpi, double now, double gain,
                ScrollFeedbackStyle style, bool glow, Rectangle? clip)
            {
                if (!Motion.AdvanceTo(now)) { Stop(); return false; }
                var alpha = (byte)Math.Round(255 * gain * Motion.Opacity);
                if (alpha == 0 || (uint)_argb >> 24 == 0)
                {
                    Hide();
                    return true;
                }
                var (left, top) = GetOrigin(x, y, dpi, Motion.Direction, _start, Motion.Offset);
                bool changed = _glyph.Render(Motion.Shape(style, _start), Motion.Direction, _argb, dpi, glow);
                _window ??= new NativeLayeredWindow();
                bool clipChanged = _window.Clip != clip;
                _window.Clip = clip;
                if (changed || !_last.HasValue || clipChanged)
                {
                    if (!_window.PresentPixels(_glyph.Pixels, _glyph.Size, _glyph.Size, left, top, alpha))
                    {
                        Hide();
                        return true;
                    }
                }
                else if (_last != (left, top, alpha)) _window.Present(left, top, alpha);
                _last = (left, top, alpha);
                return true;
            }

            private void Hide()
            {
                if (_last.HasValue) _window.Hide();
                _last = null;
            }

            internal void Stop() { Motion.End(); Hide(); }
            public void Dispose() => _window?.Dispose();
        }

        private Layer _current = new();
        private Layer _previous;
        private double _turnStart = double.NegativeInfinity;
        private double _outgoingGain;
        private Rectangle _workArea;
        private IntPtr _target;
        private int _cursorX, _cursorY;
        private double _dpi, _nextPointCheck;
        private bool _disposed;

        internal bool Glow { get; set; }
        internal ScrollFeedbackStyle ScrollStyle { get; set; }
        internal Rectangle? Clip { get; set; }
        internal Rectangle? DisplayClip { get; set; }

        internal void Prewarm()
        {
            _current.Prewarm();
            _previous ??= new Layer();
            _previous.Prewarm();
        }

        internal static (double In, double Out) Turn(double elapsed) =>
            (ScrollShape.Smooth(0, .050, elapsed), 1 - ScrollShape.Smooth(0, .082, elapsed));

        internal void AddImpulse(int argbColor, ScrollDirection direction, int delta,
            int maximumOffset, double startDistance, double nowSeconds)
        {
            if (_disposed || delta == 0) return;
            if (!_current.Motion.IsLive(nowSeconds)) Stop();
            else if (_current.Motion.Direction != direction)
            {
                // Fade at the previous position. The arrow never slides across
                // the pointer, even when a second reversal interrupts the first.
                _previous ??= new Layer();
                _previous.Stop();
                _outgoingGain = Turn(nowSeconds - _turnStart).In;
                _turnStart = nowSeconds;
                (_previous, _current) = (_current, _previous);
            }
            _current.Impulse(argbColor, direction, delta, maximumOffset,
                Math.Max(0, startDistance), nowSeconds);
        }

        internal bool RenderFrame(int x, int y, double nowSeconds)
        {
            if (_disposed || !_current.Motion.IsActive) return false;
            try
            {
                if (!_current.Motion.IsLive(nowSeconds))
                {
                    Stop();
                    return false;
                }
                // Keep the shell exclusion on both layers, including during a turn.
                if (_nextPointCheck == 0 || x != _cursorX || y != _cursorY || nowSeconds >= _nextPointCheck)
                {
                    if (!CanShowAt(x, y))
                    {
                        Stop();
                        return false;
                    }
                    _cursorX = x;
                    _cursorY = y;
                    _dpi = MonitorHelper.GetDpiScaleForPoint(x, y);
                    _nextPointCheck = nowSeconds + .05;
                }
                var (enter, exit) = Turn(nowSeconds - _turnStart);
                if (_previous?.Motion.IsActive == true)
                {
                    if (exit <= 0) _previous.Stop();
                    else _previous.Paint(x, y, _dpi, nowSeconds, _outgoingGain * exit, ScrollStyle, Glow, Clip ?? DisplayClip);
                }
                if (_current.Paint(x, y, _dpi, nowSeconds, enter, ScrollStyle, Glow, Clip ?? DisplayClip)) return true;
                Stop();
                return false;
            }
            catch (Exception ex)
            {
                Stop();
                AppLog.Error("Scroll feedback render failed.", ex);
                return false;
            }
        }

        private bool CanShowAt(int x, int y)
        {
            if (_nextPointCheck == 0 || !_workArea.Contains(x, y))
            {
                if (!MonitorHelper.TryGetMonitorBoundsForPoint(x, y, out var left, out var top,
                    out var width, out var height)) return false;
                _workArea = new Rectangle(left, top, width, height);
                if (!_workArea.Contains(x, y)) return false;
            }
            var target = WindowHelper.WindowAtPoint(x, y);
            if ((_nextPointCheck == 0 || target != _target) && WindowHelper.IsTaskbarPoint(x, y))
                return false;
            _target = target;
            return true;
        }

        internal static (int Left, int Top) GetOrigin(int x, int y, double dpi,
            ScrollDirection direction, double startDistance, double offset)
        {
            double travel = (startDistance + offset - ScrollGlyphRenderer.TipOffset) * dpi;
            double half = Math.Round(ScrollGlyphRenderer.SizeDip * dpi) * .5;
            double left = x - half, top = y - half;
            switch (direction)
            {
                case ScrollDirection.Up:    top -= travel; break;
                case ScrollDirection.Down:  top += travel; break;
                case ScrollDirection.Left:  left -= travel; break;
                case ScrollDirection.Right: left += travel; break;
            }
            return ((int)Math.Round(left), (int)Math.Round(top));
        }

        internal void Stop()
        {
            _current.Stop();
            _previous?.Stop();
            _turnStart = double.NegativeInfinity;
            _nextPointCheck = 0;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _current.Dispose();
            _previous?.Dispose();
        }
    }
}
