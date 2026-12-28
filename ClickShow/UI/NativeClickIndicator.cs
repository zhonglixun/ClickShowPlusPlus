using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using ClickShow.Settings;

namespace ClickShow
{
    // A live indicator, its HWND and its DC always belong to the effects thread.
    internal sealed class NativeClickIndicator : IDisposable
    {
        internal const double ClickStartScale = 0.2;
        internal const double ClickStrokeDip = 3.0;
        internal const double HoldStartScale = 0.55;
        internal const double HoldStrokeDip = 3.4;
        internal const double HoldSettleSeconds = 0.15;
        private const float InertiaAttackTau = .016f;
        private const float InertiaReleaseTau = .045f;
        private const float InertiaAngleTau = .016f;
        // The outer halo makes the same nominal diameter read wider in Glow.
        // Keep the hold ring unchanged and trim only the click's final footprint.
        internal const double GlowClickEndScale = 0.85;
        private const double BreathingPeriodSeconds = 1.8;
        private const double BreathingScaleLow = 0.985;
        private const double BreathingScaleHigh = 1.025;
        private const double BreathingOpacityLow = 0.68;
        private const double BreathingOpacityHigh = 0.88;
        private const double MoveModeRenderInterval = 1.0 / 60.0;
        internal readonly record struct Pose(double Scale, double Alpha, double Stroke);
        private readonly NativeLayeredWindow _window = new();
        private readonly Pen _pen = new(Color.Transparent);
        private readonly Action<Graphics> _draw;
        private double _start, _duration, _dpi;
        private float[] _easing;
        private Pose _from;
        private enum Phase { Press, Hold, Expand }
        private Phase _phase;
        private bool _breathing, _inertia, _settling;
        private bool _windowMoveMode;
        private double _lastMoveRender = double.NegativeInfinity;
        private GlowContour _glow;
        private double _lastMotion, _contactStart;
        private float _angle, _stretch, _handoff;
        private GlowContour.Light _releaseLight;
        private int _argb, _size, _buffer;
        private Rectangle? _clip;
        private Point _center;
        private RectangleF _ellipse;
        private Rectangle _localClip;
        private double _maxScale;
        private double _endScale;

        public NativeClickIndicator() => _draw = Draw;
        private DoubleClickMotion _motion;
        private bool _outer;
        internal double? TapStart { get; set; }
        public bool IsPreview { get; private set; }
        public bool IsIdle { get; private set; } = true;
        public double LastUse { get; private set; }
        public bool NeedsFrame => !IsIdle && (_phase == Phase.Expand || _settling
            || (_phase == Phase.Hold && (_breathing || _stretch > 0 || _handoff != 0)));
        public bool IsPress => _phase == Phase.Press;

        public void Begin(Point center, double dpi, EffectStyle style, int argb,
            double now, bool holding, Rectangle? clip, bool secondary = false, bool pressed = false,
            float handoff = 0f, Rectangle? displayClip = null)
        {
            IsPreview = clip.HasValue;
            _clip = clip ?? displayClip;
            _motion = null;
            _outer = false;
            TapStart = null;
            if (!style.Glow) _glow = null;
            else if (_glow == null) _glow = new GlowContour(argb);
            else if (_argb != argb) _glow.SetColor(argb);
            // Only the pixel path uses source cropping. Clear it when a pooled ring goes classic.
            _window.Clip = style.Glow ? _clip : null;
            _argb = argb;
            _phase = pressed ? Phase.Press : holding ? Phase.Hold : Phase.Expand;
            _lastMotion = _contactStart = now;
            _angle = _stretch = 0;
            _handoff = style.Glow && float.IsFinite(handoff) ? handoff : 0;
            _settling = pressed;
            _breathing = style.Breathing;
            _inertia = style.Inertia;
            _windowMoveMode = false;
            _lastMoveRender = double.NegativeInfinity;
            _endScale = ClickEndScale(_glow != null);
            _start = now;
            _duration = style.Duration * (secondary ? 0.75 : 1);
            _easing = style.Easing;
            _from = pressed ? PressPose(0) : holding ? HoldPose(0, _breathing)
                : new Pose(ClickStartScale, secondary ? 0.84 : 1.0, ClickStrokeDip);
            _maxScale = _endScale + Math.Max(0, style.Peak - 1) * (_glow != null ? .87 : .80);
            IsIdle = false;
            SetGeometry(center, style.Size, dpi);
            _releaseLight = ContactLight(now);
            Render(_from, _releaseLight);
        }

        private void SetGeometry(Point point, double sizeDip, double dpi)
        {
            _center = point;
            _dpi = dpi;
            _size = EvaluatePixelSize(sizeDip, dpi);
            _buffer = BufferSize(_size, dpi, _maxScale, _glow != null);
        }

        internal static int BufferSize(int size, double dpi, double peak, bool glow = false)
        {
            // Overshoot is allowed outside the nominal diameter, symmetrically on every side.
            int pad = (int)Math.Ceiling(Math.Max(0, peak - 1) * size / 2);
            if (glow) pad += (int)Math.Ceiling(7 * dpi);
            return size + 2 * pad;
        }

        internal static Pose PressPose(double elapsed) =>
            new(ClickStartScale - .046 * (.5 - .5 * Math.Cos(Math.PI * Math.Clamp(elapsed / .13, 0, 1))),
                .84, ClickStrokeDip);

        private Pose CurrentHold(double now)
        {
            var elapsed = Math.Max(0, now - _start);
            if (IsPress) return PressPose(elapsed);
            var breathElapsed = _settling ? 0 : Math.Max(0, elapsed - HoldSettleSeconds);
            var target = HoldPose(breathElapsed, _breathing);
            if (!_settling) return target;
            var f = EvaluateHoldSettle(elapsed);
            return new Pose(_from.Scale + (target.Scale - _from.Scale) * f,
                _from.Alpha + (target.Alpha - _from.Alpha) * f,
                _from.Stroke + (target.Stroke - _from.Stroke) * f);
        }

        private GlowContour.Light ContactLight(double now)
        {
            if (_glow == null) return default;
            float breath = _phase == Phase.Hold && _breathing
                ? (float)(_settling
                    ? 0
                    : EvaluateBreathingWave(Math.Max(0, now - _start - HoldSettleSeconds)))
                : 0;
            return GlowContour.Light.Contact(_angle, _stretch, breath, _handoff, (float)(now - _contactStart));
        }

        public void Promote(double now)
        {
            if (!IsPress) return;
            _from = CurrentHold(now);
            _phase = Phase.Hold;
            _start = now;
            _settling = true;
            if (_windowMoveMode) _lastMoveRender = double.NegativeInfinity;
        }

        public void SetWindowMoveMode(bool active)
        {
            active &= !IsIdle && !IsPreview && _phase != Phase.Expand;
            if (_windowMoveMode == active) return;
            _windowMoveMode = active;
            _lastMoveRender = double.NegativeInfinity;
        }

        private bool RedrawDue(double now) => NeedsFrame
            && (!_windowMoveMode || now - _lastMoveRender >= MoveModeRenderInterval - 0.000001);

        public void MoveHold(Point point, double dpi, double sizeDip, double now, Rectangle? displayClip = null)
            => UpdateHold(point, dpi, sizeDip, now, displayClip, releasing: false);

        public void ReleaseAt(Point point, double dpi, double sizeDip, double now, Rectangle? displayClip = null)
        {
            UpdateHold(point, dpi, sizeDip, now, displayClip, releasing: true);
            Release(now);
        }

        private void UpdateHold(Point point, double dpi, double sizeDip, double now, Rectangle? displayClip, bool releasing)
        {
            if (_phase == Phase.Expand || IsIdle) return;
            if (!IsPreview && _clip != displayClip)
            {
                _clip = displayClip;
                if (_glow != null) _window.Clip = displayClip;
            }
            bool wasAnimating = NeedsFrame;
            if (_glow != null && _phase == Phase.Hold && _inertia)
            {
                float dt = (float)Math.Clamp(now - _lastMotion, .001, .1);
                _lastMotion = now;
                float dx = point.X - _center.X, dy = point.Y - _center.Y;
                float speed = MathF.Sqrt(dx * dx + dy * dy) / (float)(dpi * dt);
                float target = Math.Clamp((speed - 50) / 620, 0, 1);
                if (speed > 50)
                {
                    float heading = MathF.Atan2(dy, dx);
                    float turn = MathF.IEEERemainder(heading - _angle, MathF.Tau);
                    _angle = _stretch == 0
                        ? heading
                        : GlowMaterial.Approach(_angle, _angle + turn, dt, InertiaAngleTau);
                }
                _stretch = GlowMaterial.Approach(
                    _stretch, target, dt, target > _stretch ? InertiaAttackTau : InertiaReleaseTau);
                if (_stretch < .001f) _stretch = 0;
            }
            else if (!_inertia)
            {
                _stretch = 0;
            }
            bool moved = _center != point;
            bool resized = Math.Abs(_dpi - dpi) > .001 || _size != EvaluatePixelSize(sizeDip, dpi);
            if (resized) SetGeometry(point, sizeDip, dpi);
            else _center = point;

            // Tick or Release will submit both position and pixels. On intervening
            // frames only shift the cached image, never submit a second HWND move.
            if (resized) _lastMoveRender = double.NegativeInfinity;
            if (releasing || RedrawDue(now)) return;
            if (resized || (wasAnimating && !NeedsFrame) || (moved && _clip.HasValue && _glow == null))
                Render(CurrentHold(now), ContactLight(now));
            else if (moved)
                _window.Present(point.X - _buffer / 2, point.Y - _buffer / 2, _alpha, _windowMoveMode);
        }

        public void Release(double now)
        {
            if (_phase == Phase.Expand || IsIdle) return;
            _from = CurrentHold(now);
            _releaseLight = ContactLight(now);
            _start = now;
            _phase = Phase.Expand;
            _settling = false;
            SetWindowMoveMode(false);
            Render(_from, _releaseLight);
            _lastMoveRender = now;
        }

        private double VisibleScale(Pose pose) =>
            pose.Scale * (1 - 2 * EvaluateStrokePixels(pose.Stroke, _dpi, pose.Scale) / _size);

        internal void PairFirst(DoubleClickMotion motion, double now)
        {
            if (IsIdle || _phase != Phase.Expand || now >= _start + _duration) return;
            var (pose, light) = Expansion(now);
            motion.SetFirst(pose with { Scale = VisibleScale(pose) }, light);
            _motion = motion;
            _outer = true;
        }

        internal void PairSecond(DoubleClickMotion motion, double now)
        {
            motion.Release(now, VisibleScale(_from));
            _motion = motion;
        }

        public void Tick(double now)
        {
            if (!RedrawDue(now)) return;
            _lastMoveRender = now;
            double elapsed = Math.Max(0, now - _start);
            if (_phase != Phase.Expand)
            {
                if (elapsed >= HoldSettleSeconds) _settling = false;
                if (now - _contactStart >= .13) _handoff = 0;
                Render(CurrentHold(now), ContactLight(now));
            }
            else if (_motion != null && !(_outer && _motion.Style == DoubleClickStyle.Lens))
            {
                var frame = _motion.Sample(now, _outer);
                if (frame.Pose.Alpha <= 0) Stop(now);
                else Render(frame.Pose, frame.Light, paired: true);
            }
            else if (elapsed >= _duration) Stop(now);
            else
            {
                var (pose, light) = Expansion(now);
                if (_outer) pose = pose with { Alpha = pose.Alpha * _motion.FirstFade(now) };
                if (pose.Alpha <= 0) Stop(now);
                else Render(pose, light);
            }
        }

        private (Pose, GlowContour.Light) Expansion(double now)
        {
            double p = Math.Max(0, now - _start) / _duration;
            double eased = EvaluateEasing(p);
            var pose = Expand(_from, p, eased, _endScale);
            if (_glow != null)
            {
                var alpha = Math.Min(1, _from.Alpha + .18 * Math.Sin(Math.PI * p))
                    * (.5 + .5 * Math.Cos(Math.PI * Math.Clamp((p - .1) / .9, 0, 1)));
                pose = pose with { Alpha = alpha, Stroke = _from.Stroke + (1.15 - _from.Stroke) * p };
            }
            return (pose, _glow == null ? default : _releaseLight.Expand((float)p, (float)eased));
        }

        internal static double ClickEndScale(bool glow) => glow ? GlowClickEndScale : 1.0;

        internal static Pose Expand(Pose from, double p, double eased, double endScale = 1.0) => new(
            from.Scale + (endScale - from.Scale) * eased, from.Alpha * (1 - p),
            from.Stroke + (ClickStrokeDip - from.Stroke) * p);

        internal static Pose HoldPose(double elapsed, bool breathing)
        {
            if (!breathing) return new Pose(HoldStartScale, .8, HoldStrokeDip);
            var wave = EvaluateBreathingWave(elapsed);
            return new Pose(
                HoldStartScale * (BreathingScaleLow + (BreathingScaleHigh - BreathingScaleLow) * wave),
                BreathingOpacityLow + (BreathingOpacityHigh - BreathingOpacityLow) * wave,
                EvaluateBreathingStrokeDip(HoldStrokeDip, elapsed));
        }

        internal static double EvaluateHoldSettle(double elapsedSeconds)
        {
            var t = Math.Clamp(elapsedSeconds / HoldSettleSeconds, 0, 1);
            // Soft Hermite response: starts with moderate velocity (not a hard
            // ease-out snap), carries a very small organic overshoot, and lands
            // with zero slope so the original breathing phase can take over.
            var smooth = t * t * (3 - 2 * t);
            var tail = t * (1 - t) * (1 - t);
            return smooth + 1.5 * tail + 2.6 * t * tail;
        }

        public void Stop(double now)
        {
            if (IsIdle) return;
            IsIdle = true;
            _windowMoveMode = false;
            _lastMoveRender = double.NegativeInfinity;
            LastUse = now;
            _window.Hide();
        }

        public void Dispose()
        {
            _glow = null;
            _pen.Dispose();
            _window.Dispose();
        }

        internal static double EvaluateBreathingWave(double elapsedSeconds)
        {
            var phase = Math.Max(0, elapsedSeconds) / BreathingPeriodSeconds;
            return 0.5 - 0.5 * Math.Cos(phase * Math.PI * 2);
        }

        internal static double EvaluateBreathingStrokeDip(
            double baseStrokeDip,
            double elapsedSeconds)
        {
            var wave = EvaluateBreathingWave(elapsedSeconds);
            return baseStrokeDip
                * (BreathingScaleLow
                   + (BreathingScaleHigh - BreathingScaleLow) * wave);
        }

        internal static float EvaluateStrokePixels(
            double strokeDip,
            double dpiScale,
            double scale,
            bool scaleStrokeWidth = false)
        {
            var effectiveScale = scaleStrokeWidth ? Math.Max(0.01, scale) : 1.0;
            return Math.Max(
                1f,
                (float)(strokeDip * Math.Max(0.01, dpiScale) * effectiveScale));
        }

        private double EvaluateEasing(double progress)
        {
            if (_easing == null || _easing.Length < 2)
            {
                return progress;
            }

            var position = progress * (_easing.Length - 1);
            var index = Math.Min((int)position, _easing.Length - 2);
            var fraction = position - index;
            return _easing[index] + (_easing[index + 1] - _easing[index]) * fraction;
        }

        internal static int EvaluatePixelSize(double sizeDip, double dpiScale)
        {
            return Math.Max(
                1,
                (int)Math.Round(
                    sizeDip * Math.Max(0.01, dpiScale),
                    MidpointRounding.AwayFromZero));
        }

        private byte _alpha;
        private void Render(Pose pose, GlowContour.Light light, bool paired = false)
        {
            var stroke = EvaluateStrokePixels(pose.Stroke, _dpi, pose.Scale);
            int alpha = (int)Math.Round((byte)(_argb >> 24) * Math.Clamp(pose.Alpha, 0, 1));
            _alpha = (byte)alpha;
            var diameter = Math.Max(1f, (paired ? _size : _size - stroke * 2) * (float)pose.Scale);
            var x = _center.X - _buffer / 2;
            var y = _center.Y - _buffer / 2;
            if (_glow != null)
            {
                var pixels = _glow.Draw(_buffer, diameter * .5f, stroke, (float)_dpi, light);
                _window.PresentPixels(pixels, _buffer, _buffer, x, y, _alpha, _windowMoveMode);
                return;
            }

            _pen.Color = Color.FromArgb(255, Color.FromArgb(_argb));
            _pen.Width = stroke;
            float stretch = .155f * light.Stretch * (light.Heading == 0 ? 1 : -1);
            float width = diameter * (1 + stretch), height = diameter * (1 - stretch);
            _ellipse = new RectangleF((_buffer - width) * .5f, (_buffer - height) * .5f, width, height);
            if (_clip is Rectangle clip)
            {
                _localClip = clip;
                _localClip.Offset(-x, -y);
            }
            _window.Render(_buffer, _buffer, _draw);
            _window.Present(x, y, _alpha, _windowMoveMode);
        }

        private void Draw(Graphics graphics)
        {
            if (_clip.HasValue) graphics.SetClip(_localClip, CombineMode.Replace);
            graphics.DrawEllipse(_pen, _ellipse);
        }
    }
}
