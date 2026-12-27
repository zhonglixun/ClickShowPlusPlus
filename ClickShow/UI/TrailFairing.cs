using System;
using System.Numerics;

namespace ClickShow
{
    // A local, symmetric filter rather than an integral of fitted directions.
    // Every vertex is a convex combination of nearby measured positions: even an
    // exact reversal cannot invent a side to turn towards. No previous frame state.
    internal static class TrailFairing
    {
        internal const int Segments = (int)(240 * TrailMotion.MaxStretch / 4) + 1;
        private const int Radius = 6; // 24 DIP on either side of an interior knot

        private static Vector2 Smooth(ReadOnlySpan<Vector2> points, int i)
        {
            int radius = Math.Min(Radius, Math.Min(i, points.Length - i - 1));
            var p = points[i] * (radius + 1);
            for (int j = 1; j <= radius; j++)
                p += (points[i - j] + points[i + j]) * (radius + 1 - j);
            return p / ((radius + 1) * (radius + 1));
        }

        internal static int Write(ReadOnlySpan<Vector2> points, Span<TrailVertex> output, float end)
        {
            if (points.Length < 2 || output.Length < 2) return 0;
            int last = (int)MathF.Ceiling(end);
            int segments = Math.Min(last, output.Length - 1);
            var previous = points[0];
            output[0] = new(previous.X, previous.Y, 0);
            int written = 1;
            float distance = 0;
            for (int i = 1; i <= segments; i++)
            {
                // Keep the original grid, including the fractional end after a turn.
                // A smaller caller buffer still spans the entire visible stroke.
                int index = i * last / segments;
                var p = Smooth(points, index);
                if (index == last && end < last)
                    p = Vector2.Lerp(Smooth(points, last - 1), p, end - (last - 1));
                float step = Vector2.Distance(previous, p);
                if (step < .05f) continue;
                distance += step;
                output[written++] = new(p.X, p.Y, distance);
                previous = p;
            }
            if (written < 2 || distance < 1) return 0;
            // Taper over the length left after smoothing, never the requested length.
            for (int i = 1; i < written; i++)
                output[i] = output[i] with { Fraction = output[i].Fraction / distance };
            return written;
        }
    }
}
