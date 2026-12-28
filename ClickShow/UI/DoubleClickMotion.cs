using System;
using ClickShow.Settings;
using Pose = ClickShow.NativeClickIndicator.Pose;
using Light = ClickShow.GlowContour.Light;

namespace ClickShow
{
    // Both surfaces sample one clock. Scale is a fraction of the configured diameter,
    // independent of stroke width, so the two rims actually meet.
    internal sealed class DoubleClickMotion
    {
        internal readonly record struct Frame(Pose Pose, Light Light);
        private const double Core = .178;
        private readonly double _down, _rate, _lead;
        private double _up = double.PositiveInfinity;
        private double _contact, _join = .59333;
        private Frame _first;
        internal DoubleClickStyle Style { get; }

        public DoubleClickMotion(DoubleClickStyle style, double down, double duration)
        {
            Style = style;
            _down = down;
            _rate = .4 / duration;
            _lead = style == DoubleClickStyle.Chase ? .165 : .100;
        }

        public void SetFirst(Pose pose, Light light)
        {
            _first = new Frame(pose, light);
            // A fast easing may have carried the first rim past the usual meeting point.
            _join = Math.Clamp(pose.Scale + .38 * (.87333 - pose.Scale), .59333, .925);
        }

        public void Release(double now, double contact)
        {
            _up = now;
            _contact = contact;
        }

        private static double Smooth(double x) => GlowMaterial.Smooth(0, 1, (float)x);
        private static double Mix(double a, double b, double t) => a + (b - a) * t;

        private static Frame Rim(double scale, double stroke, double alpha, double sweep,
            double energy = 0, double stretch = 0, double axis = 0) =>
            new(new Pose(scale, alpha, stroke), new Light((float)axis, (float)stretch, (float)energy,
                (float)energy, (float)(1 + .48 * energy), (float)sweep, (float)(1 - alpha)));

        public double FirstFade(double now) => 1 - Smooth((now - _down) * _rate * 6);

        public Frame Sample(double now, bool outer)
        {
            if (!outer && now < _up) return default;
            double t = Math.Max(0, now - _up) * _rate;
            if (Style == DoubleClickStyle.Lens) return Lens(t);

            // Slow the gathering rim if the second press lingers; never launch a
            // wave before release. A hold/drag takes over the contact as usual.
            double held = Math.Max(0, Math.Min(now, _up) - _down);
            double pre = held * _rate;
            if (pre > .05) pre = .05 + .025 * (1 - Math.Exp(-40 * (pre - .05)));
            double remaining = _lead - pre;
            bool chase = Style == DoubleClickStyle.Chase;
            if (outer)
            {
                if (t >= remaining) return default;
                double p = (pre + t) / _lead;
                var from = _first.Pose;
                double gain = 1 - Smooth((held - .15) / .15);
                double sweep = _first.Light.Sweep;
                return chase
                    ? Rim(Mix(from.Scale, _join, p * (1.6 - .6 * p)), Mix(from.Stroke, 1.39, p),
                        from.Alpha * (1 - .318 * p) * gain, Mix(sweep, 1.2, p))
                    : Rim(Mix(from.Scale, Core, Smooth(p)) + .02667 * Math.Sin(Math.PI * p),
                        Mix(from.Stroke, 1.56, p), Mix(from.Alpha, .967, p) * gain,
                        Mix(sweep, -.45, p), p);
            }
            if (t < remaining)
            {
                double q = t / remaining;
                return chase
                    ? Rim(Mix(_contact, _join, q * (1.65 - .65 * q)), 3 - .85 * q, .84 + .16 * q, 1.2 * q, q)
                    : Rim(Mix(_contact, Core, q) - .02667 * Math.Sin(Math.PI * q), 3, .89, 0, .5);
            }

            double progress = (t - remaining) / (chase ? .285 : .35);
            if (progress >= 1) return default;
            double eased = progress * (2 - progress);
            double fade = 1 - Smooth(progress);
            if (!chase)
                return Rim(Core + .64 * eased, 3.5 - 2.38 * progress, fade, -.45 + 1.9 * progress, 1 - progress);
            double flash = 1 - Smooth(progress / .36);
            return Rim(Mix(_join, Math.Max(.87333, _join + .05), eased), 2.15 + .9 * flash - progress,
                fade, 1.2 + .86 * progress, flash);
        }

        private Frame Lens(double t)
        {
            if (t >= .42) return default;
            double p = t / .42;
            double scale = _contact + .4 * Smooth(t / .14) - .12 * Smooth((t - .14) / .09)
                + .32 * Smooth((t - .23) / .19);
            double alpha = (.84 + .16 * Smooth(p / .21)) * (1 - Smooth((p - .38) / .62));
            double strain = t < .14 ? 1.35 * Math.Sin(Math.PI * t / .14)
                : .92 * Math.Sin(Math.PI * Math.Min(1, (t - .14) / .14));
            return Rim(scale, 3 - 1.8 * p, alpha, 1.3 * p, 1 - p, strain, t < .14 ? 0 : Math.PI / 2);
        }
    }
}
