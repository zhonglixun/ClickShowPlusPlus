using System;
using System.Drawing;

namespace ClickShow
{
    // Direction and shape have inertia. Coordinates always track the latest physical sample.
    internal readonly record struct CometPose(float Morph, float Heading, float Spin)
    {
        public static float Smooth(float a, float b, float value) => GlowMaterial.Smooth(a, b, value);

        public float Ribbon => Smooth(.02f, .38f, Morph);
        public float Pivot => 1 - Smooth(.06f, .92f, Morph);
    }

    internal sealed class CometMotion
    {
        private double _previous;
        private float _shape, _heading, _spin;
        private bool _started;

        public void Clear()
        {
            _started = false;
            _shape = _heading = _spin = 0;
        }

        public CometPose Advance(ReadOnlySpan<TrailVertex> path, double now, double age,
            double energy, double fadeSeconds)
        {
            int i = 1;
            while (i + 1 < path.Length && path[i].Fraction < .18f) i++;
            float dx = path[0].X - path[i].X, dy = path[0].Y - path[i].Y;
            float heading = MathF.Atan2(dy, dx);
            float dt = (float)(_started ? Math.Clamp(now - _previous, 0, .045) : .005);
            if (!_started) _heading = heading;
            _previous = now;
            _started = true;

            // Preserve the sign of the last bend when the shape unfurls.
            float turn = MathF.IEEERemainder(heading - _heading, MathF.Tau);
            if (age < .025 && dx * dx + dy * dy > 4)
            {
                _heading += turn * (1 - MathF.Exp(-dt / .018f));
                _spin += (Math.Clamp(turn * 1.8f, -1, 1) - _spin) * (1 - MathF.Exp(-dt / .045f));
            }
            else _spin *= MathF.Exp(-dt / .105f);

            var target = CometPose.Smooth(.065f, .73f, (float)energy);
            var recovery = (float)fadeSeconds * .96f;
            target *= 1 - CometPose.Smooth(.024f, recovery * .8f, (float)age);
            _shape += (target - _shape) * (1 - MathF.Exp(-dt / (target > _shape ? .016f : .026f)));
            // A low frame rate must never leave an intermediate shape at the end of a stroke.
            _shape = Math.Min(_shape, 1 - CometPose.Smooth(recovery * .51f, recovery, (float)age));
            return new CometPose(_shape, _heading, _spin);
        }
    }
}
