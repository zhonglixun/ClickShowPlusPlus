using System;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using ClickShow.Utility;

namespace ClickShow
{
    // The movement hook feeds samples. All cursor/GDI work belongs to the shared frame thread.
    internal sealed class TrailOverlay : IDisposable
    {
        private readonly TrailMotion _motion = new();
        private readonly CometMotion _comet = new();
        private CursorLease _lease;
        private readonly TrailSurface _surface = new();
        private readonly TrailCursor _cursor = new();
        private readonly TrailVertex[] _path = new TrailVertex[TrailFairing.Segments + 1];
        private NativeLayeredWindow _window;
        private Rectangle _area;
        private Rectangle? _preview;
        private double _dpi, _checkArea;
        private bool _visible, _cometActive;
        private Point _coveredAt;
        private CursorLanding _landing;
        private bool _resting;
        private double _lastDraw, _handoffThrough = double.NegativeInfinity;
        private float _lastEnergy;
        internal float VisibleEnergy { get; private set; }
        internal bool Previewing => _preview.HasValue;
        internal bool RestorePending { get; private set; }
        internal bool HasLanding => _landing.Active;

        internal void Prewarm()
        {
            _window ??= new NativeLayeredWindow();
        }

        public void SetMorphEnabled(bool enabled, bool glow = false)
        {
            if (enabled && _lease == null)
            {
                _lease = new CursorLease();
                PrepareComet(glow);
            }
            else if (!enabled && _lease != null)
            {
                Hide();
                _lease.Dispose();
                _lease = null;
            }
        }

        internal static TrailOptions DemoOptions(bool glow) =>
            new(true, 1000, (int)Settings.AppearanceSetting.DefaultTrailLength,
                180, true, Color.White.ToArgb(), true, glow);

        // Pay the first-use cursor read, distance field, native buffer and JIT costs while
        // the recovery process starts. A cold frame must not bypass the 40 ms safety check.
        private void PrepareComet(bool glow)
        {
            var now = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
            var arrow = _cursor.Read(now, preview: true);
            if (arrow.Image == null) return;
            var options = DemoOptions(glow);
            var ink = TrailInk.Resolve(options, arrow, 1);
            var origin = new Point(-30000, -30000);
            _motion.Shaping = options.Shaping;
            _surface.GlintMode = options.Shaping ? 2 : 0;
            _motion.Push(new Point(origin.X - 30, origin.Y), now - .015, 1, options.Speed, .18);
            _motion.Push(origin, now, 1, options.Speed, .18);
            var count = _motion.Sample(_path, now, 1, options.Length, .18, out _);
            if (count >= 2)
            {
                var path = _path.AsSpan(0, count);
                var pose = _comet.Advance(_motion.HeadingPath, now, 0, 1, .18);
                _surface.DrawComet(path, ink, arrow, pose, new Rectangle(-30200, -30100, 400, 200), 1);
                _window ??= new NativeLayeredWindow();
                Publish(0);
            }
            Clear();
        }

        public void Clear()
        {
            _motion.Clear();
            Hide();
        }

        // Give native hit feedback priority. The ribbon is free to finish fading,
        // but stale samples must not hide the pointer again on the next frame.
        internal void ReturnPointer(double time)
        {
            _handoffThrough = Math.Max(_handoffThrough, time);
            // A click is not a cursor-plane refresh. Release Windows immediately
            // but let the next render replace the visible comet with the arrow.
            if (_cometActive) RestorePending = _lease?.Restore() == false;
        }

        private bool RestorePointer()
        {
            RestorePending = _lease?.Restore() == false;
            if (RestorePending) return false;
            _cometActive = false;
            _comet.Clear();
            _surface.ResetRotation();
            return true;
        }

        private void Hide()
        {
            _landing = default;
            _resting = false;
            VisibleEnergy = _lastEnergy = 0;
            _lastDraw = 0;
            if (!RestorePointer()) return;
            if (!_visible) return;
            _window.Hide();
            _visible = false;
        }

        public bool RenderFrame(ReadOnlySpan<TrailSample> samples, Point point, double now,
            double dpi, TrailOptions options, Rectangle? preview, bool holding = false,
            IntPtr foreground = default, bool suppressTextSelection = false)
        {
            if (RestorePending) Hide();
            if (RestorePending) return false;
            if (suppressTextSelection)
            {
                if (_visible || _motion.Active || _cometActive || HasLanding) Clear();
                return false;
            }
            if (samples.IsEmpty && !_motion.Active && !_visible) return false;
            if (!options.Enabled)
            {
                Clear();
                return false;
            }
            if (_preview != preview || _dpi != dpi)
            {
                Clear();
                _preview = preview;
                _dpi = dpi;
                _checkArea = 0;
            }
            if (HasLanding)
            {
                if (!options.Morph || !_landing.IsCurrent(point, foreground, samples))
                    Hide();
                else if (_resting) return false;
            }

            if (!_area.Contains(point) || now >= _checkArea)
            {
                if (!MonitorHelper.TryGetMonitorBoundsForPoint(point.X, point.Y,
                    out var x, out var y, out var width, out var height))
                {
                    Clear();
                    return false;
                }
                var area = new Rectangle(x, y, width, height);
                if (area != _area) Clear();
                _area = area;
                _checkArea = now + .5;
            }
            if (!_area.Contains(point) || (!preview.HasValue && IsShellSurface(point)))
            {
                Clear();
                return false;
            }

            var clip = preview.HasValue ? Rectangle.Intersect(_area, preview.Value) : _area;
            double fade = options.FadeMs / 1000.0;
            _motion.Shaping = options.Shaping;
            _surface.GlintMode = options.Shaping ? 2 : 0;
            foreach (var sample in samples)
            {
                if (clip.Contains(sample.Point))
                    _motion.Push(sample.Point, sample.Time, dpi, options.Speed, fade);
                else _motion.Clear();
            }

            if (_motion.Active && TrailMotion.Distance(point, _motion.Latest) > 96 * dpi)
            {
                Clear();
                return false;
            }
            int count = _motion.Sample(_path, now, dpi, options.Length, fade, out float opacity, point);
            double age = Math.Max(0, now - _motion.LastFast);
            if (_cometActive && (count < 2 || !CanMorph(age, fade, true)
                || _motion.LastFast <= _handoffThrough || holding))
            {
                _handoffThrough = Math.Max(_handoffThrough, _motion.LastFast);
                if (!RestorePointer()) return false;
                if (options.Morph && (_coveredAt == point || _motion.Latest == point)
                    && clip.Contains(point))
                {
                    var image = _cursor.StationaryImage(now, point, out var handle);
                    var root = WindowHelper.RootAtPoint(point.X, point.Y);
                    if (image != null && root != IntPtr.Zero && _window.IsUnobscured(point))
                        _landing = new CursorLanding(point, handle, root, foreground, image);
                }
            }
            if (count < 2)
            {
                if (HasLanding && PresentLanding(clip, overRibbon: false))
                {
                    _motion.Clear();
                    _resting = true;
                    VisibleEnergy = _lastEnergy = 0;
                    _lastDraw = 0;
                    return false;
                }
                Hide();
                return _motion.Active;
            }

            // A real text-selection drag is suppressed above. Outside that
            // gesture, crossing an I-beam must leave the ribbon intact.
            var cursor = _cursor.Read(now, preview.HasValue, allowTextCursor: true);
            if (!cursor.Visible || cursor.Suppress)
            {
                Clear();
                return false;
            }
            var ink = TrailInk.Resolve(options, cursor, dpi, _cursor.SchemeArrow);
            if ((ink.Edge >> 24) == 0)
            {
                Hide();
                return false;
            }

            _window ??= new NativeLayeredWindow();
            var path = _path.AsSpan(0, count);
            var tip = point;
            float energy = (float)_motion.Energy * opacity;
            float acceleration = _lastDraw == 0 ? energy :
                TrailGlow.Acceleration(energy, _lastEnergy, now - _lastDraw);
            _lastEnergy = energy;
            _lastDraw = now;
            if (options.Glow && holding) opacity *= .38f;
            VisibleEnergy = (float)_motion.Energy * opacity;
            if (options.Morph && !holding && _motion.LastFast > _handoffThrough &&
                CanMorph(age, fade, _cometActive) && _lease?.Ready == true && cursor.Image != null &&
                (uint)ink.Edge >> 24 >= 96 && CanCover(clip, tip, cursor, ink.Width))
            {
                var pose = _comet.Advance(_motion.HeadingPath, now, age, _motion.Energy, Math.Min(fade, .18));
                if (pose.Morph >= .012f)
                {
                    _surface.DrawComet(path, ink, cursor, pose, clip, opacity, energy, acceleration);
                    if (HasVisibleHead(_surface.Pixels, _surface.Bounds, tip, ink.Width)
                        && Publish(255) && _window.IsUnobscured(tip) && GetCursorPos(out var latest)
                        && IsFresh(tip, latest, dpi, Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency - now)
                        && _lease.CommitFrame())
                    {
                        _cometActive = true;
                        _coveredAt = latest;
                        return true;
                    }
                }
            }

            // No reliable replacement (mask cursor, clipped head, failed present, secure desktop).
            // Show the physical pointer before removing our drawn copy.
            if (_cometActive || holding) _handoffThrough = Math.Max(_handoffThrough, _motion.LastFast);
            if (!RestorePointer()) return false;
            if (HasLanding)
            {
                var image = _landing.Image;
                int pad = Math.Max(image.Width, image.Height) + 2;
                _surface.Draw(path, ink, cursor.AnchorX, cursor.AnchorY, clip, opacity, pad, energy, acceleration);
                if (!PresentLanding(clip, overRibbon: true)) Hide();
                return true;
            }
            _surface.Draw(path, ink, cursor.AnchorX, cursor.AnchorY, clip, energy: energy, acceleration: acceleration);
            if (!Publish((byte)Math.Round(opacity * 255))) Hide();
            return true;
        }

        private bool PresentLanding(Rectangle clip, bool overRibbon) =>
            _surface.DrawRestingCursor(_landing.Image, _landing.Point, clip, overRibbon) && Publish(255);

        private bool Publish(byte opacity)
        {
            var b = _surface.Bounds;
            if (!_window.PresentPixels(_surface.Pixels, b.Width, b.Height, b.X, b.Y, opacity))
                return false;
            _visible = true;
            return true;
        }

        [DllImport("user32.dll")] private static extern bool GetCursorPos(out Point point);

        internal static bool IsFresh(Point tip, Point latest, double dpi, double age) =>
            age <= .040 && TrailMotion.Distance(tip, latest) <= 72 * dpi;

        // Pointer replacement is bounded independently of the configured tail lifetime.
        // Do not start a new lease on an old gesture if a frame was delayed.
        internal static bool CanMorph(double age, double fade, bool active) =>
            age < Math.Min(active ? .134 : .040, fade * .74);

        internal static bool HasVisibleHead(ReadOnlySpan<byte> pixels, Rectangle bounds, Point tip, float width)
        {
            int radius = Math.Max(3, (int)Math.Ceiling(width * .55f));
            var area = Rectangle.Intersect(bounds,
                new Rectangle(tip.X - radius, tip.Y - radius, 2 * radius + 1, 2 * radius + 1));
            int solid = 0;
            for (int y = area.Top; y < area.Bottom; y++)
            {
                int offset = ((y - bounds.Y) * bounds.Width + area.Left - bounds.X) * 4 + 3;
                for (int x = area.Left; x < area.Right; x++, offset += 4)
                    if (pixels[offset] >= 128 && ++solid >= 6) return true;
            }
            return false;
        }

        internal static bool CanCover(Rectangle clip, Point tip, TrailCursorInfo cursor, float width)
        {
            int radius = (int)Math.Ceiling(width * .55f) + 1;
            clip.Inflate(-radius, -radius);
            return clip.Contains(tip) && clip.Contains(tip.X + (int)cursor.AnchorX, tip.Y + (int)cursor.AnchorY);
        }

        private IntPtr _lastRoot;
        private bool _inShell;

        private bool IsShellSurface(Point point)
        {
            var root = WindowHelper.RootAtPoint(point.X, point.Y);
            if (root != _lastRoot || root == IntPtr.Zero)
            {
                _lastRoot = root;
                _inShell = WindowHelper.IsTaskbarPoint(point.X, point.Y);
            }
            return _inShell;
        }

        public void Dispose()
        {
            _lease?.Dispose();
            _window?.Dispose();
            _cursor.Dispose();
        }
    }
}
