using System;
using System.Drawing;

namespace ClickShow
{
    // One instance per surface. A gesture in the preview must never light up
    // the user's desktop. Only the accents fade; cursor position is never eased.
    internal sealed class GlowInteraction
    {
        private double _contact = double.NegativeInfinity;
        private Point _contactPoint;
        private double _lastDot = double.NegativeInfinity;
        private Point _position;
        private float _strength = 1;

        public void Reset()
        {
            _contact = _lastDot = double.NegativeInfinity;
            _strength = 1;
        }

        public float Contact(Point point, double dpi, double now, float trail)
        {
            double elapsed = now - _contact;
            bool repeat = elapsed < .20 && TrailMotion.Distance(point, _contactPoint) <= 24 * dpi;
            _contact = now;
            _contactPoint = point;
            return repeat ? GlowMaterial.Smooth(0, .20f, (float)elapsed) - 1 : trail;
        }

        public byte Dot(Point point, double dpi, double now, float trail, out bool changing)
        {
            float elapsed = (float)(now - _lastDot);
            float age = (float)(now - _contact);
            float motion = elapsed > 0 && elapsed < .10f
                ? GlowMaterial.Smooth(60, 940, (float)(TrailMotion.Distance(point, _position) / dpi / elapsed))
                : 0;
            _lastDot = now;
            _position = point;
            // A brief dip and recovery beneath the contact ring. While flying
            // the comet takes visual priority. No pulse or timer at rest.
            float contact = 1 - GlowMaterial.Smooth(0, .15f, age);
            float target = 1 - Math.Max(.76f * trail, .32f * contact + .09f * motion);
            _strength = GlowMaterial.Approach(_strength, target, Math.Min(.035f, elapsed),
                target < _strength ? .024f : .052f);
            if (Math.Abs(_strength - target) < .004f) _strength = target;
            changing = _strength != 1 || contact > 0;
            return (byte)Math.Clamp((int)MathF.Round(_strength * 255), 0, 255);
        }
    }
}
