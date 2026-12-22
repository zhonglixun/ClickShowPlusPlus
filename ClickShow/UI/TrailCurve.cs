using System;
using System.Drawing;
using System.Numerics;

namespace ClickShow
{
    // A trail is a ribbon, not a polyline through every mouse packet. Fit the body
    // in screen space; never filter the live endpoint, even during a sharp turn.
    internal static class TrailCurve
    {
        internal const int MaxKnots = 66; // 240 DIP / 4 plus endpoints
        private const int Radius = 6;

        internal static int Fit(ReadOnlySpan<TrailVertex> history, Span<TrailVertex> output,
            Point tip, double dpi, double length)
        {
            if (history.Length < 2 || output.Length < 2 || length < 2) return 0;
            Span<Vector2> knots = stackalloc Vector2[MaxKnots];
            var head = new Vector2(tip.X, tip.Y);
            knots[0] = head;
            var delta = head - new Vector2(history[0].X, history[0].Y);
            // If the OS has moved since the hook snapshot, fan the displacement
            // into the first few knots instead of bending the first segment backwards.
            float spacing = (float)Math.Max(4 * dpi, length / (MaxKnots - 2));
            float next = spacing;
            float walked = 0;
            int count = 1;
            var prev = head;
            for (int i = 1; i < history.Length; i++)
            {
                var raw = history[i];
                float weight = 1 - CometPose.Smooth(0, .30f, raw.Fraction);
                var p = new Vector2(raw.X, raw.Y) + delta * weight;
                var step = Vector2.Distance(p, prev);
                if (step < .01f) continue;
                while (walked + step >= next && next < length && count < MaxKnots - 1)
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
            float cut = FoldLimit(points, spacing);
            int written = 1;
            output[0] = new(tip.X, tip.Y, 0);
            prev = head;
            float distance = 0;
            for (int i = 1; i < count && written < output.Length; i++)
            {
                // A symmetric triangular kernel avoids phase lag. Reduce support near
                // endpoints so that broad turns keep their shape and straight lines stay straight.
                int radius = Math.Min(Radius, Math.Min(i, count - i - 1));
                var p = points[i] * (radius + 1);
                for (int j = 1; j <= radius; j++)
                    p += (points[i - j] + points[i + j]) * (radius + 1 - j);
                p /= (radius + 1) * (radius + 1);
                bool finish = i * spacing >= cut;
                if (finish) p = Vector2.Lerp(prev, p, Math.Clamp(cut / spacing - i + 1, 0, 1));
                float step = Vector2.Distance(prev, p);
                if (step < .05f)
                {
                    if (finish) break;
                    continue;
                }
                distance += step;
                output[written++] = new(p.X, p.Y, distance);
                prev = p;
                if (finish) break;
            }
            if (written < 2 || distance < 1) return 0;
            for (int i = 1; i < written; i++)
                output[i] = output[i] with { Fraction = output[i].Fraction / distance };
            return written;
        }

        // On reversal, give the old branch room to recede in proportion to the
        // visible ribbon. A fixed 36 DIP cutoff can eat 100 DIP in a single frame.
        private static float FoldLimit(ReadOnlySpan<Vector2> points, float spacing)
        {
            float limit = float.PositiveInfinity;
            int last = points.Length - 1;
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
                limit = Math.Min(limit, spacing * (last - (last - i) * severity));
            }
            return limit;
        }
    }
}
