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
        private double _moved = double.NegativeInfinity;
        private float _visibility;

        public void Reset()
        {
            _contact = _lastDot = double.NegativeInfinity;
            _moved = double.NegativeInfinity;
            _visibility = 0;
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

        public byte Dot(Point point, double dpi, double now, float trail, out bool changing,
            bool adaptive = false, bool pressing = false)
        {
            float elapsed = (float)(now - _lastDot);
            float age = (float)(now - _contact);
            float motion = elapsed > 0 && elapsed < .10f
                ? GlowMaterial.Smooth(60, 940, (float)(TrailMotion.Distance(point, _position) / dpi / elapsed))
                : 0;
            if (adaptive && point != _position && double.IsFinite(_lastDot)) _moved = now;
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
            if (adaptive)
            {
                float sinceMove = (float)(now - _moved);
                float show = pressing ? 0 : 1 - GlowMaterial.Smooth(.24f, .60f, sinceMove);
                _visibility = GlowMaterial.Approach(_visibility, show, Math.Min(.035f, elapsed), .032f);
                if (Math.Abs(_visibility - show) < .004f) _visibility = show;
                changing = (!pressing && sinceMove < .60f) || _visibility != show || (changing && _visibility > 0);
                return (byte)Math.Clamp((int)MathF.Round(_strength * _visibility * 255), 0, 255);
            }
            return (byte)Math.Clamp((int)MathF.Round(_strength * 255), 0, 255);
        }
    }
}
