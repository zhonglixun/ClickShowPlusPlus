using System;
using System.Numerics;

namespace ClickShow
{
    // Fit the tangent angle rather than x/y. Integrating the resulting cubic
    // in equal steps keeps the live hotspot and the original visible length.
    internal sealed class TrailFairing
    {
        internal const int Segments = 48;
        private const int Controls = 4;
        private const double AngularSpan = 2.50;
        private const double ReferenceHz = 240;
        private static readonly double[] Weights = BuildWeights();
        private readonly double[] _previous = new double[Controls];
        private double _time = double.NaN;

        internal void Reset() => _time = double.NaN;

        private static double[] BuildWeights()
        {
            // Four overlapping Gaussian windows along the ribbon. Store their
            // sums separately so the averaging order stays fixed across frames.
            var weights = new double[Controls * (Segments + 1)];
            for (int j = 0; j < Controls; j++)
            {
                int start = j * (Segments + 1);
                double mid = j / 3d;
                for (int i = 0; i < Segments; i++)
                {
                    double d = ((i + .5) / Segments - mid) / .157;
                    double weight = Math.Exp(-.5 * d * d);
                    weights[start + i] = weight;
                    weights[start + Segments] += weight;
                }
            }
            return weights;
        }

        private static Vector2 Position(TrailVertex p) => new(p.X, p.Y);

        private static double Resample(ReadOnlySpan<TrailVertex> source, Span<Vector2> points)
        {
            double length = 0;
            for (int i = 1; i < source.Length; i++)
                length += Vector2.Distance(Position(source[i - 1]), Position(source[i]));

            points[0] = Position(source[0]);
            int j = 1;
            for (int i = 1; i <= Segments; i++)
            {
                float fraction = (float)i / Segments;
                while (j + 1 < source.Length && source[j].Fraction < fraction) j++;
                var a = source[j - 1];
                var b = source[j];
                float t = (fraction - a.Fraction) / Math.Max(.000001f, b.Fraction - a.Fraction);
                points[i] = Vector2.Lerp(Position(a), Position(b), Math.Clamp(t, 0, 1));
            }
            return length;
        }

        private static void FitAngles(ReadOnlySpan<Vector2> points, Span<double> controls)
        {
            Span<double> angles = stackalloc double[Segments];
            for (int i = 0; i < Segments; i++)
            {
                var d = points[Math.Min(Segments, i + 2)] - points[Math.Max(0, i - 1)];
                if (d.LengthSquared() < .001f) d = points[i + 1] - points[i];
                double a = Math.Atan2(d.Y, d.X);
                if (i != 0)
                {
                    double turn = a - angles[i - 1];
                    a = angles[i - 1] + Math.Atan2(Math.Sin(turn), Math.Cos(turn));
                }
                angles[i] = a;
            }

            for (int j = 0; j < Controls; j++)
            {
                int start = j * (Segments + 1);
                double sum = 0;
                for (int i = 0; i < Segments; i++) sum += Weights[start + i] * angles[i];
                controls[j] = sum / Weights[start + Segments];
            }
            // With less than pi between the extreme tangents, every segment
            // advances along their bisector, including on a 180-degree turn.
            var (min, max) = Range(controls);
            double scale = Math.Min(1, AngularSpan / Math.Max(.0001, max - min));
            for (int i = 1; i < Controls; i++)
                controls[i] = controls[0] + (controls[i] - controls[0]) * scale;
        }

        private static (double Min, double Max) Range(ReadOnlySpan<double> a) =>
            (Math.Min(Math.Min(a[0], a[1]), Math.Min(a[2], a[3])),
             Math.Max(Math.Max(a[0], a[1]), Math.Max(a[2], a[3])));

        private static double Mean(ReadOnlySpan<double> a) => (a[0] + a[1] + a[2] + a[3]) / Controls;

        private void Stabilize(Span<double> controls, double now)
        {
            double dt = now - _time;
            if (dt >= 0 && dt < .1)
            {
                // Unwrap all four controls together, so an angle crossing +/-pi
                // cannot turn the far end of a stroke in the opposite direction.
                double shift = Math.Round((Mean(_previous) - Mean(controls)) / Math.Tau) * Math.Tau;
                double steps = dt * ReferenceHz;
                double response = 1 - Math.Pow(.09, steps);
                for (int i = 0; i < Controls; i++)
                {
                    double limit = (.50 - .066 * i) * steps;
                    double delta = (controls[i] + shift - _previous[i]) * response;
                    controls[i] = _previous[i] + Math.Clamp(delta, -limit, limit);
                }
                var (min, max) = Range(controls);
                double center = (min + max) * .5;
                for (int i = 0; i < Controls; i++)
                    controls[i] = Math.Clamp(controls[i], center - AngularSpan / 2, center + AngularSpan / 2);
            }
            controls.CopyTo(_previous);
            _time = now;
        }

        internal int Apply(ReadOnlySpan<TrailVertex> source, Span<TrailVertex> output, double now)
        {
            if (source.Length < 2 || output.Length < 2)
            {
                Reset();
                return 0;
            }
            Span<Vector2> points = stackalloc Vector2[Segments + 1];
            double length = Resample(source, points);
            Span<double> controls = stackalloc double[Controls];
            FitAngles(points, controls);
            Stabilize(controls, now);

            int count = Math.Min(Segments, output.Length - 1);
            var p = points[0];
            output[0] = new TrailVertex(p.X, p.Y, 0);
            float step = (float)(length / count);
            for (int i = 0; i < count; i++)
            {
                double u = (i + .5) / count, v = 1 - u;
                double angle = v * v * v * controls[0] + 3 * v * v * u * controls[1]
                    + 3 * v * u * u * controls[2] + u * u * u * controls[3];
                var (sin, cos) = Math.SinCos(angle);
                p += new Vector2((float)cos, (float)sin) * step;
                output[i + 1] = new TrailVertex(p.X, p.Y, (float)(i + 1) / count);
            }
            return count + 1;
        }
    }
}
