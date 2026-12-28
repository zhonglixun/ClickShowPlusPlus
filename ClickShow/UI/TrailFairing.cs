using System;
using System.Numerics;

namespace ClickShow
{
    // Local, symmetric filters on the distance grid. No previous frame state.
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

        // Protect the leading quarter, the two neighbours used by the glint, and
        // one more knot for interpolation. A returning tail can also cross the tip.
        internal static float TailWeight(ReadOnlySpan<TrailVertex> path, int i, float clearance)
        {
            if (i < 2 * Radius || i + 4 >= path.Length || path[i - 3].Fraction <= .25f) return 0;
            float dx = path[i].X - path[0].X, dy = path[i].Y - path[0].Y;
            float squared = clearance * clearance;
            return CometPose.Smooth(.25f, .45f, path[i - 3].Fraction)
                * CometPose.Smooth(squared, 2 * squared, dx * dx + dy * dy);
        }

        // Only move the drawing copy. Keep the original taper, energy and heading.
        internal static void ShapeTail(ReadOnlySpan<TrailVertex> path, Span<TrailVertex> output, float dpi)
        {
            static Vector2 V(TrailVertex p) => new(p.X, p.Y);
            path.CopyTo(output);
            for (int i = 2 * Radius; i + 4 < path.Length; i++)
            {
                float weight = TailWeight(path, i, 48 * dpi);
                if (weight == 0) continue;
                int r = Math.Min(Radius, (path.Length - 1 - i) / 2);
                var p = V(path[i]);
                var before = p - V(path[i - 2 * r]);
                var after = V(path[i + 2 * r]) - p;
                float alignment = 2 * Vector2.Dot(before, after);
                if (alignment <= 0) continue;
                weight *= CometPose.Smooth(.35f, .85f, alignment / (before.LengthSquared() + after.LengthSquared()));
                if (weight == 0) continue;
                var chord = before + after;
                var normal = new Vector2(-chord.Y, chord.X) / chord.Length();
                // Two symmetric differences at r and 2r cancel quadratic curvature.
                float near = Vector2.Dot(normal, (V(path[i - r]) - p) + (V(path[i + r]) - p));
                float shift = (4 * near - Vector2.Dot(normal, after - before)) / 16;
                if (shift * near <= 0) continue;
                float limit = Math.Min(.5f * Math.Abs(near), 2 * dpi);
                p += normal * (weight * Math.Clamp(shift, -limit, limit));
                output[i] = new(p.X, p.Y, path[i].Fraction);
            }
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
