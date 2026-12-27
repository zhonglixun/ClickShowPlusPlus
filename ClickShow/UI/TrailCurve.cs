using System;
using System.Drawing;
using System.Numerics;

namespace ClickShow
{
    // A trail is a ribbon, not a polyline through every mouse packet. Fit the body
    // in screen space; never filter the live endpoint, even during a sharp turn.
    internal static class TrailCurve
    {
        internal static int Fit(ReadOnlySpan<TrailVertex> history, Span<TrailVertex> output,
            Point tip, double dpi, double length, double travel = 0)
        {
            if (history.Length < 2 || output.Length < 2 || length < 2) return 0;
            Span<Vector2> knots = stackalloc Vector2[TrailFairing.Segments + 1];
            var head = new Vector2(tip.X, tip.Y);
            knots[0] = head;
            // Anchor the sampling grid to distance travelled since the stroke began.
            // A newer OS position extends the head only. It must not translate the
            // last part of the path, or restart the whole grid on each frame.
            float spacing = (float)Math.Max(4 * dpi, length / (knots.Length - 2));
            float lead = Vector2.Distance(head, new Vector2(history[0].X, history[0].Y));
            float next = (float)((travel + lead) % spacing);
            if (next < spacing * .5f) next += spacing;
            float walked = 0;
            int count = 1;
            var prev = head;
            for (int i = 0; i < history.Length; i++)
            {
                var raw = history[i];
                var p = new Vector2(raw.X, raw.Y);
                var step = Vector2.Distance(p, prev);
                if (step < .01f) continue;
                while (walked + step >= next && next < length && count < knots.Length - 1)
                {
                    knots[count++] = Vector2.Lerp(prev, p, (next - walked) / step);
                    next += spacing;
                }
                if (walked + step >= length)
                {
                    prev = Vector2.Lerp(prev, p, (float)(length - walked) / step);
                    break;
                }
                walked += step;
                prev = p;
            }
            if (count > 1 && Vector2.DistanceSquared(prev, knots[count - 1]) < spacing * spacing * .08f)
                count--;
            knots[count++] = prev;
            var points = knots[..count];
            return TrailFairing.Write(points, output, FoldLimit(points, spacing));
        }

        // On reversal, give the old branch room to recede in proportion to the
        // visible ribbon. A fixed 36 DIP cutoff can eat 100 DIP in a single frame.
        private static float FoldLimit(ReadOnlySpan<Vector2> points, float spacing)
        {
            int last = points.Length - 1;
            float limit = last;
            for (int i = 3; i + 3 <= last; i++)
            {
                var before = points[i] - points[i - 3];
                var after = points[i + 3] - points[i];
                float product = before.LengthSquared() * after.LengthSquared();
                if (product < spacing * spacing * spacing * spacing) continue;
                float cosine = Vector2.Dot(before, after) / MathF.Sqrt(product);
                if (cosine >= -.42f) continue;
                float onset = CometPose.Smooth(2, Math.Max(9, last * .67f), i);
                float severity = CometPose.Smooth(.42f, .85f, -cosine) * onset;
                // Fractional knot index: the oldest part retreats continuously
                // while the return leg grows. Never stretch it into a lateral arc.
                limit = Math.Min(limit, last - (last - i) * severity);
            }
            return limit;
        }
    }
}
