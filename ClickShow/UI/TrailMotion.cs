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
        // Speed determines the visible reach, not the user's activation threshold.
        // At 1250 DIP/s the reference length is reached; faster flicks have headroom.
        internal const double MaxStretch = 1.40;
        private const double ReferenceSpeed = 1250;
        private const double Window = .028;
        private const double InputGap = .055;
        private readonly TrailSample[] _points = new TrailSample[192];
        private int _head, _count;
        private double _lastFast, _energy, _reach, _visibility, _travel;
        private readonly TrailVertex[] _history = new TrailVertex[192];
        private readonly TrailVertex[] _path = new TrailVertex[TrailFairing.Segments + 1];
        private int _pathCount;

        // Rotation always uses the original fit, including its arc-length fractions.
        internal ReadOnlySpan<TrailVertex> HeadingPath => _path.AsSpan(0, _pathCount);
        internal Point Latest => Back(0).Point;
        public bool Shaping { get; set; }
        public bool Active { get; private set; }
        public double Energy => _energy;
        public double LastFast => _lastFast;

        public void Clear()
        {
            _count = 0;
            Active = false;
            _energy = _reach = _visibility = _travel = 0;
            _pathCount = 0;
        }

        private TrailSample Back(int i) => _points[(_head + _points.Length - i) % _points.Length];

        public void Push(Point point, double time, double dpi, int threshold, double fade)
        {
            if (_count != 0)
            {
                var prev = Back(0);
                if (time <= prev.Time || point == prev.Point) return;
                double step = Distance(prev.Point, point);
                if (time - prev.Time > fade || (time - prev.Time > InputGap && step > 64 * dpi) ||
                    step > dpi * 640) Clear();
                else _travel += step;
            }
            _head = (_head + 1) % _points.Length;
            _points[_head] = new TrailSample(point, time);
            _count = Math.Min(_points.Length, _count + 1);
            if (_count < 2) return;

            if (Active && time - _lastFast >= fade) Active = false;
            double speed = MeasureSpeed(point, time, dpi);
            if (speed < threshold * (Active ? .78 : 1)) return;

            double stretch = Math.Clamp(2 * speed / (speed + ReferenceSpeed), .45, MaxStretch);
            double target = Math.Clamp(.76 + .40 * (speed / threshold - 1), .60, 1);
            if (!Active)
            {
                _energy = target;
                _reach = .12 * stretch;
                _visibility = 1;
            }
            else
            {
                double dt = time - _lastFast;
                // A slow packet between fast ones signals braking. Two consecutive
                // fast packets 16 ms apart can simply be a low polling rate mouse.
                if (Back(1).Time > _lastFast || dt > InputGap)
                {
                    double remaining = Release(time, fade);
                    _reach *= remaining;
                    _visibility *= remaining;
                    dt = Math.Min(.003, time - Back(1).Time);
                }
                // Bound how quickly the old, dim end can grow back after a pause.
                double change = (stretch - _reach) * (1 - Math.Exp(-dt / (stretch > _reach ? .024 : .048)));
                _reach += Math.Min(change, dt / .052);
                _energy += (target - _energy) * (1 - Math.Exp(-dt / (target > _energy ? .016 : .048)));
                _visibility += (1 - _visibility) * (1 - Math.Exp(-dt / .016));
            }
            Active = true;
            _lastFast = time;
        }

        private double MeasureSpeed(Point point, double time, double dpi)
        {
            // Net displacement gates a new gesture. Once moving, count the route
            // around a bend instead of cancelling opposite legs of the swipe.
            // Merge sub-5-DIP steps for speed only: high-rate ±1 px jitter must
            // neither start a gesture nor keep a fading pointer replacement alive.
            var start = Back(1);
            var anchor = point;
            double arc = 0;
            for (int i = 1; i < _count; i++)
            {
                var sample = Back(i);
                if (i > 1 && time - sample.Time > Window + .000001) break;
                start = sample;
                if (!Active) continue;
                double chord = Distance(anchor, sample.Point);
                if (chord < 5 * dpi) continue;
                arc += chord;
                anchor = sample.Point;
            }
            if (Active && arc == 0) return 0;
            double distance = (arc + Distance(anchor, start.Point)) / dpi;
            return distance < 5 ? 0 : distance / Math.Max(.008, time - start.Time);
        }

        internal static double Distance(Point a, Point b)
        {
            double dx = (double)a.X - b.X, dy = (double)a.Y - b.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        private double Release(double now, double fade)
        {
            double t = Math.Clamp((now - _lastFast) / fade, 0, 1);
            return 1 - t * t * (3 - 2 * t);
        }

        public int Sample(Span<TrailVertex> output, double now, double dpi, int length,
            double fade, out float opacity) =>
            Sample(output, now, dpi, length, fade, out opacity, Latest);

        public int Sample(Span<TrailVertex> output, double now, double dpi, int length,
            double fade, out float opacity, Point tip)
        {
            _pathCount = 0;
            opacity = 0;
            if (!Active || _count < 2 || now - _lastFast >= fade)
            {
                Active = false;
                return 0;
            }
            double remain = Release(now, fade);
            opacity = (float)(_visibility * remain);
            double limit = length * dpi * _reach * remain;
            if (output.Length < 2 || limit < 2 || opacity < .005f) return 0;
            // Keep the original knots. The curve builder clips by distance once,
            // including any extra distance from the hook sample to the live tip.
            double oldest = Back(0).Time - Math.Max(.32, fade);
            int count = 0;
            while (count < _count)
            {
                var sample = Back(count);
                if (sample.Time < oldest) break;
                _history[count++] = new(sample.Point.X, sample.Point.Y, 0);
            }
            var buffer = _path.AsSpan(0, Math.Min(_path.Length, output.Length));
            _pathCount = TrailCurve.Fit(_history.AsSpan(0, count), buffer, tip, dpi, limit, _travel);
            if (Shaping) TrailFairing.ShapeTail(HeadingPath, output, (float)dpi);
            else HeadingPath.CopyTo(output);
            return _pathCount;
        }
    }
}
