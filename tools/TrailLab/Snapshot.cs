using System;
using System.Drawing;
using ClickShow;

namespace TrailLab;

// Synthetic inputs only. Compare screen coordinates, not offsets into differently cropped surfaces.
public static class Snapshot
{
    public static string Measure(double dpi)
    {
        if (!double.IsFinite(dpi) || dpi is < 1 or > 4) throw new ArgumentOutOfRangeException(nameof(dpi));
        var replay = Replay.Synthetic(dpi);
        var a = replay.Variants[0];
        var c = replay.Variants[2];
        var d = replay.Variants[3];
        var original = new CometMotion();
        var shaped = new CometMotion();
        int active = 0, heading = 0, headC = 0, headD = 0, knots = 0;
        double peakAngle = 0, peakLight = 0, errorA = 0, errorD = 0;
        for (int frame = 0; frame <= replay.LastFrame; frame++)
        {
            replay.AdvanceTo(frame);
            if (a.Drawing != c.Drawing || a.Drawing != d.Drawing || a.Path.Length != d.Path.Length)
                throw new InvalidOperationException($"Mismatched path at frame {frame}.");
            if (!a.Drawing) continue;
            active++;
            if (!a.Motion.HeadingPath.SequenceEqual(d.Motion.HeadingPath)) heading++;
            double now = frame / (double)Replay.Hz;
            double age = now - a.Motion.LastFast;
            var pa = original.Advance(a.Motion.HeadingPath, now, age, a.Motion.Energy, Replay.Fade);
            var pd = shaped.Advance(d.Motion.HeadingPath, now, age, d.Motion.Energy, Replay.Fade);
            peakAngle = Math.Max(peakAngle, Math.Abs(Math.IEEERemainder(pa.Heading - pd.Heading, Math.Tau)));
            if (HeadDelta(a.Surface, c.Surface, replay.Tip, dpi) > 0) headC++;
            double light = HeadDelta(a.Surface, d.Surface, replay.Tip, dpi);
            if (light > 0) headD++;
            peakLight = Math.Max(peakLight, light);

            // Distance to the known clean leg, excluding the corners and fading endpoint.
            for (int i = 0; i < a.Path.Length; i++)
            {
                var p = a.Path[i];
                double t = (p.X / dpi - 32) / 6;
                if (p.Fraction is < .45f or > .90f || Math.Abs(t % 16 - 8) > 4) continue;
                errorA += SquaredError(p, dpi);
                errorD += SquaredError(d.Path[i], dpi);
                knots++;
            }
        }
        return $"dpi={dpi:F2} frames={active} headingPathDiff={heading} angleMax={peakAngle * 180 / Math.PI:F3}deg " +
            $"headDiffC/D={headC}/{headD} maxLumaDelta={peakLight:F2}/255 tipMax={d.PeakError:F3}dip " +
            $"tailRmsA/D={Math.Sqrt(errorA / knots):F3}/{Math.Sqrt(errorD / knots):F3}dip n={knots}\n" +
            $"A {a.Stats(replay.Frame + 1)}\nD {d.Stats(replay.Frame + 1)}";
    }

    private static double SquaredError(TrailVertex p, double dpi)
    {
        double dy = p.Y / dpi - 48 - 5 * Math.Abs((p.X / dpi - 32) / 6 % 32 - 16);
        return dy * dy * 36 / 61; // slope ±5/6
    }

    internal static double HeadDelta(TrailSurface a, TrailSurface b, Point tip, double dpi)
    {
        static int Light(TrailSurface s, int x, int y)
        {
            if (!s.Bounds.Contains(x, y)) return 0;
            int k = ((y - s.Bounds.Y) * s.Bounds.Width + x - s.Bounds.X) * 4;
            return 299 * s.Pixels[k + 2] + 587 * s.Pixels[k + 1] + 114 * s.Pixels[k];
        }
        int r = (int)Math.Round(8 * dpi), delta = 0;
        for (int y = tip.Y - r; y < tip.Y + r; y++)
        for (int x = tip.X - r; x < tip.X + r; x++)
            delta = Math.Max(delta, Math.Abs(Light(a, x, y) - Light(b, x, y)));
        return delta / 1000d;
    }
}
