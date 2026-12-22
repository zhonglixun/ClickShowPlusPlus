using System;
using System.Drawing;

namespace ClickShow
{
    internal readonly record struct TrailSample(Point Point, double Time);

    // A bounded input mailbox. No geometry, cursor inspection or allocations in the hook.
    internal sealed class TrailSamples
    {
        public const int Capacity = 64;
        private readonly TrailSample[] _samples = new TrailSample[Capacity];
        private int _count;

        public void Discard()
        {
            lock (_samples) _count = 0;
        }

        public void Add(Point point, double time)
        {
            lock (_samples)
            {
                if (_count == _samples.Length)
                {
                    Array.Copy(_samples, _count / 2, _samples, 0, _count / 2);
                    _count /= 2;
                }
                if (_count > 1 && time - _samples[_count - 2].Time < .002)
                    _count--;
                _samples[_count++] = new TrailSample(point, time);
            }
        }

        public int Take(Span<TrailSample> samples)
        {
            lock (_samples)
            {
                int count = _count;
                _samples.AsSpan(0, count).CopyTo(samples);
                _count = 0;
                return count;
            }
        }
    }

    internal readonly record struct TrailVertex(float X, float Y, float Fraction);

    internal sealed class TrailMotion
    {
        private readonly TrailSample[] _points = new TrailSample[192];
        private int _head, _count;
        private double _lastFast, _energy;
        private double _growthStart, _growthFrom;
        private readonly TrailVertex[] _history = new TrailVertex[192];
        private readonly TrailFairing _fairing = new();
        private readonly TrailVertex[] _heading = new TrailVertex[TrailCurve.MaxKnots];
        private int _headingCount;

        // Keep the cursor's own rotation tied to its measured movement.
        internal ReadOnlySpan<TrailVertex> HeadingPath => _heading.AsSpan(0, _headingCount);
        internal Point Latest => Back(0).Point;
        public bool Active { get; private set; }
        public double Energy => _energy;
        public double LastFast => _lastFast;

        public void Clear()
        {
            _count = 0;
            Active = false;
            _energy = 0;
            _headingCount = 0;
            _fairing.Reset();
        }

        private TrailSample Back(int i) => _points[(_head + _points.Length - i) % _points.Length];

        public void Push(Point point, double time, double dpi, int threshold, double fade)
        {
            if (_count != 0)
            {
                var prev = Back(0);
                if (time <= prev.Time || point == prev.Point) return;
                if (time - prev.Time > fade ||
                    (time - prev.Time > .055 && Distance(prev.Point, point) > 64 * dpi) ||
                    Distance(prev.Point, point) > dpi * 640) Clear();
            }
            _head = (_head + 1) % _points.Length;
            _points[_head] = new TrailSample(point, time);
            _count = Math.Min(_points.Length, _count + 1);
            if (_count < 2) return;

            // Estimate net velocity across a short window so hand tremor cannot trigger a tail.
            var start = Back(1);
            for (int i = 2; i < _count && time - start.Time < .020; i++)
            {
                var earlier = Back(i);
                if (time - earlier.Time > .020001) break;
                start = earlier;
            }
            double distance = Distance(point, start.Point) / dpi;
            double velocity = distance / Math.Max(.008, time - start.Time);
            if (Active && time - _lastFast >= fade) Active = false;
            if (distance < 4 || velocity < threshold * (Active ? .78 : 1)) return;
            // The threshold controls activation, not a second threshold for visibility.
            double target = Math.Clamp(.76 + .40 * (velocity / threshold - 1), .60, 1);
            if (!Active)
            {
                _fairing.Reset();
                _energy = target;
                _growthStart = time;
                _growthFrom = .09;
            }
            else
            {
                if (time - _lastFast > .03)
                {
                    _growthFrom = Envelope(time, fade);
                    _growthStart = time;
                }
                double response = target > _energy ? .016 : .048;
                _energy += (target - _energy) * (1 - Math.Exp(-(time - _lastFast) / response));
            }
            Active = true;
            _lastFast = time;
        }

        internal static double Distance(Point a, Point b)
        {
            double dx = (double)a.X - b.X, dy = (double)a.Y - b.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        private double Envelope(double now, double fade)
        {
            double t = Math.Clamp((now - _lastFast) / fade, 0, 1);
            double growth = Math.Clamp((_lastFast - _growthStart) / .075, 0, 1);
            return (1 - t * t * (3 - 2 * t)) * (_growthFrom + (1 - _growthFrom) * growth);
        }

        public int Sample(Span<TrailVertex> output, double now, double dpi, int length,
            double fade, out float opacity) =>
            Sample(output, now, dpi, length, fade, out opacity, Latest);

        public int Sample(Span<TrailVertex> output, double now, double dpi, int length,
            double fade, out float opacity, Point tip)
        {
            _headingCount = SampleHeading(now, dpi, length, fade, out opacity, tip);
            return _fairing.Apply(HeadingPath, output, now);
        }

        private int SampleHeading(double now, double dpi, int length,
            double fade, out float opacity, Point tip)
        {
            opacity = 0;
            if (!Active || _count < 2 || now - _lastFast >= fade)
            {
                Active = false;
                return 0;
            }
            double t = Math.Clamp((now - _lastFast) / fade, 0, 1);
            double remain = 1 - t * t * (3 - 2 * t);
            opacity = (float)remain;
            double limit = length * dpi * Envelope(now, fade);
            if (limit < 1 || opacity < .005f) return 0;
            Point last = Back(0).Point;
            _history[0] = new(last.X, last.Y, 0);
            double distance = 0;
            int count = 1;
            for (int i = 1; i < _count; i++)
            {
                var old = Back(i);
                if (Back(0).Time - old.Time > Math.Max(.32, fade)) break;
                double step = Distance(last, old.Point);
                if (step < 1.5 * dpi && i + 1 < _count) continue;
                if (step <= 0) continue;
                var u = Math.Min(1, (limit - distance) / step);
                distance += step * u;
                _history[count++] = new((float)(last.X + (old.Point.X - last.X) * u),
                    (float)(last.Y + (old.Point.Y - last.Y) * u), (float)(distance / limit));
                if (distance >= limit - .001) break;
                last = old.Point;
            }
            if (distance < 2) return 0;
            return TrailCurve.Fit(_history.AsSpan(0, count), _heading, tip, dpi, limit);
        }
    }
}
