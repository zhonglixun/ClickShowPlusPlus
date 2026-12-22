using System;
using ClickShow.Settings;

namespace ClickShow
{
    // Geometry is in DIP, measured from the tip back towards the pointer.
    internal readonly record struct ScrollArc(double Width, double Height, double Thickness, double Curve);

    internal readonly record struct ScrollShape(ScrollArc Main, ScrollArc Echo = default,
        double Gap = 0, double EchoOpacity = 0)
    {
        internal static ScrollShape Create(ScrollFeedbackStyle style, double distance,
            double age, double quiet, double pressure, double follow)
        {
            // The tip leads. Once the wings have caught up, trim their length
            // along the same angle, never pull the ends sideways during release.
            double open = .76 + .24 * Smooth(0, .080, age);
            double release = Smooth(.158, .350, quiet);
            double space = Math.Max(5, distance - 2);
            if (style == ScrollFeedbackStyle.DoubleArc)
            {
                double w = 10.1 * open * (1 - .18 * release);
                double h = w * (.93 + .065 * pressure);
                double gap = (7.6 + 1.8 * follow) * Smooth(0, .132, age)
                    * (1 - .66 * Smooth(.095, .27, quiet));
                double echo = Smooth(.03, .118, age) * (1 - Smooth(.09, .245, quiet));
                double size = .75 + .05 * pressure;
                // Fit both axes together on short tracks to preserve the tip angle.
                double scale = Math.Min(1, space / Math.Max(h, gap + h * size));
                w *= scale;
                h *= scale;
                return new ScrollShape(
                    new ScrollArc(w, h, 1.52 - .21 * release, .20),
                    new ScrollArc(w * size, h * size, 1.23, .20),
                    gap * scale, .57 * echo);
            }

            // A short loading pulse adds a little depth on the way forward.
            // At the travel limit the two ends fold toward the fixed tip.
            double impulse = Math.Max(0, pressure - follow);
            double slope = .96 + .18 * impulse;
            double width = Math.Min(10.75 * open * (1 - .38 * release), space / slope);
            return new ScrollShape(new ScrollArc(width, width * slope, 1.58 - .24 * release, .225));
        }

        internal static double Smooth(double start, double end, double value)
        {
            double x = Math.Clamp((value - start) / (end - start), 0, 1);
            return x * x * (3 - 2 * x);
        }
    }

    internal sealed class ScrollMotionState
    {
        private const double FeedbackLifetimeSeconds = .9;
        private const double Coast = .107;
        private double _velocity, _load, _pressure, _follow;
        private double _age, _quiet, _lastFrameSeconds, _expiresAtSeconds;
        private double _resumeFrom = 1, _releaseAge;

        public ScrollDirection Direction { get; private set; }
        public double Offset { get; private set; }
        public double MaximumOffset { get; private set; } = 18;
        public double Opacity { get; private set; }
        public bool IsActive { get; private set; }
        public double PlaybackRate { get; set; } = 1;

        internal ScrollShape Shape(ScrollFeedbackStyle style, double start) =>
            ScrollShape.Create(style, start + Offset, _age, _releaseAge, _pressure, _follow);

        internal bool IsLive(double nowSeconds) => IsActive && nowSeconds < _expiresAtSeconds;

        // The native clock passes absolute time. The preview supplies relative
        // steps and slows the entire gesture, including the individual impulses.
        internal void AddImpulse(ScrollDirection direction, int delta, int maximumOffset, double nowSeconds)
        {
            if (delta == 0) return;
            if (!IsLive(nowSeconds) || Direction != direction || nowSeconds - _lastFrameSeconds + _quiet >= .365)
            {
                Begin(direction, maximumOffset);
                _lastFrameSeconds = nowSeconds;
            }
            else SetTravel(maximumOffset);

            AddImpulse(delta);
            _expiresAtSeconds = nowSeconds + FeedbackLifetimeSeconds;
        }

        internal bool AdvanceTo(double nowSeconds)
        {
            if (!IsActive) return false;
            if (nowSeconds >= _expiresAtSeconds)
            {
                End();
                return false;
            }
            if (nowSeconds > _lastFrameSeconds)
            {
                Advance(nowSeconds - _lastFrameSeconds);
                _lastFrameSeconds = nowSeconds;
            }
            return IsActive;
        }

        internal void SetTravel(int maximumOffset)
        {
            MaximumOffset = Math.Clamp(maximumOffset, 4, 30);
            Offset = Math.Min(Offset, MaximumOffset);
        }

        public void Begin(ScrollDirection direction, int maximumOffset)
        {
            End();
            Direction = direction;
            SetTravel(maximumOffset);
            Opacity = .43;
            IsActive = true;
        }

        public void AddImpulse(int delta)
        {
            if (!IsActive || delta == 0) return;
            // Fractional deltas accumulate equivalently to one full notch.
            double steps = Math.Min(4, Math.Abs((double)delta) / 120);
            if (_quiet > .135) _resumeFrom = Opacity;
            _quiet = 0;
            _load = 1 - (1 - _load) * Math.Pow(.48, steps);
            _velocity = 400 - (400 - _velocity) * Math.Pow(.46, steps);
        }

        public void End()
        {
            _velocity = _load = _pressure = _follow = _releaseAge = 0;
            _age = _quiet = _expiresAtSeconds = _lastFrameSeconds = 0;
            _resumeFrom = 1;
            Offset = Opacity = 0;
            IsActive = false;
        }

        public void Advance(double dt)
        {
            if (!IsActive || dt <= 0) return;
            dt = Math.Min(.04, dt) * Math.Max(.05, PlaybackRate);
            _age += dt;
            _quiet += dt;
            // A late notch reverses a contraction in progress. Keep the
            // current silhouette on input, then reopen over the next few frames.
            _releaseAge = Math.Max(_quiet, _releaseAge - 3 * dt);
            // Small bounded steps keep the spring consistent at different refresh rates.
            int steps = Math.Clamp((int)Math.Ceiling(dt * 120 - 1e-8), 1, 6);
            double h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                _load *= Math.Exp(-h / .15);
                _pressure += (_load - _pressure) * (1 - Math.Exp(-h / (_load > _pressure ? .035 : .096)));
                _follow += (_pressure - _follow) * (1 - Math.Exp(-h / .062));
            }
            double decay = Math.Exp(-dt / Coast);
            Offset = Math.Min(MaximumOffset, Offset + _velocity * Coast * (1 - decay));
            _velocity *= decay;
            _resumeFrom += (1 - _resumeFrom) * (1 - Math.Exp(-dt / .025));
            Opacity = (.43 + .57 * ScrollShape.Smooth(0, .045, _age))
                * (1 - ScrollShape.Smooth(.135, .365, _quiet)) * _resumeFrom;
            if (Opacity <= .003 && _quiet > .135) End();
        }
    }
}
