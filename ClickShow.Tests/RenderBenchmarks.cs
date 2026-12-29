using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using ClickShow.Settings;
using ClickShow.Utility;
using Xunit;
using Xunit.Abstractions;

namespace ClickShow.Tests;

// Opt-in throughput probe. All windows are outside the desktop. No hooks, pointer
// replacement, screen capture or live settings. Submission is NOT presentation.
[Collection("Native handles")]
public sealed class RenderBenchmarks(ITestOutputHelper output)
{
    private sealed class BenchmarkAttribute : FactAttribute
    {
        public BenchmarkAttribute()
        {
            if (Environment.GetEnvironmentVariable("CLICKSHOW_BENCH") != "1")
                Skip = "Run the Release render benchmark explicitly; see tools/TrailLab/README.md.";
        }
    }

    private const int Hz = 240;
    private const int Blue = unchecked((int)0xff1e90ff);
    private static readonly Rectangle Screen = new(-28000, -28000, 3840, 2160);
    private static readonly Point Center = new(Screen.Left + 1920, Screen.Top + 1080);

    [Benchmark]
    public void TrailDirections() => Offscreen(dpi =>
    {
        Directions(dpi, 160);
        Directions(dpi, 336); // maximum setting 240 DIP at 1.4x reach
    });

    [Benchmark]
    public void TrailReplay() => Offscreen(dpi =>
    {
        Replay(dpi, false, false);
        Replay(dpi, true, false);
        Replay(dpi, true, true);
    });

    [Benchmark]
    public void PointerFeedback() => Offscreen(Feedback);

    [Benchmark]
    public void FocusPhases() => Offscreen(dpi =>
    {
        Focus(dpi, false);
        Focus(dpi, true);
    });

    private void Offscreen(Action<int> run)
    {
        Assert.False(SystemInformation.VirtualScreen.IntersectsWith(Rectangle.Inflate(Screen, 1100, 1100)));
        output.WriteLine("bench,case,n,bytes,mean_ms,p50_ms,p95_ms,p99_ms,max_ms,over_240,alloc_B_per_frame");
        using var owner = new MessageThread("Offscreen render benchmark");
        owner.Invoke(() =>
        {
            run(1);
            run(2);
        });
    }

    private void Report(string name, long[] ticks, long? allocated = null, int? bytes = null)
    {
        Array.Sort(ticks);
        double ms = 1000d / Stopwatch.Frequency;
        double P(int p) => ms * ticks[(int)Math.Ceiling(p * ticks.Length / 100d) - 1];
        int missed = ticks.Count(t => t * (double)Hz > Stopwatch.Frequency);
        output.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"bench,{name},{ticks.Length},{bytes},{ticks.Average() * ms:F4},{P(50):F4},{P(95):F4},{P(99):F4},{P(100):F4},{missed},{allocated / ticks.Length}"));
    }

    private void Measure(string name, Action<int> frame, int count = 480)
    {
        var ticks = new long[count];
        for (int i = 0; i < 120; i++) frame(i);
        long start = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < count; i++)
        {
            long t = Stopwatch.GetTimestamp();
            frame(120 + i);
            ticks[i] = Stopwatch.GetTimestamp() - t;
        }
        Report(name, ticks, GC.GetAllocatedBytesForCurrentThread() - start);
    }

    private void Directions(int dpi, int length)
    {
        const int count = 480;
        var ink = new TrailInk(Blue & 0xffffff, Blue, 16 * dpi, Glow: true);
        var axes = new[] { ("x", 1f, 0f), ("diag", MathF.Sqrt(.5f), MathF.Sqrt(.5f)), ("y", 0f, 1f) };
        var paths = axes.Select(axis => Enumerable.Range(0, length / 4 + 1).Select(i =>
            new TrailVertex(Center.X - i * 4 * dpi * axis.Item2, Center.Y - i * 4 * dpi * axis.Item3,
                i * 4f / length)).ToArray()).ToArray();
        var surfaces = axes.Select(_ => new TrailSurface()).ToArray();
        var draw = axes.Select(_ => new long[count]).ToArray();
        var submit = axes.Select(_ => new long[count]).ToArray();
        var alloc = new long[axes.Length];
        using var x = new NativeLayeredWindow();
        using var diagonal = new NativeLayeredWindow();
        using var y = new NativeLayeredWindow();
        NativeLayeredWindow[] windows = [x, diagonal, y];
        // Rotate the first direction to share thermal drift and scheduler noise.
        for (int i = -120; i < count; i++)
        for (int j = 0; j < axes.Length; j++)
        {
            int k = (i + 120 + j) % axes.Length;
            var s = surfaces[k];
            long before = GC.GetAllocatedBytesForCurrentThread();
            long a = Stopwatch.GetTimestamp();
            s.Draw(paths[k], ink, 0, 0, Screen, energy: .9f);
            long b = Stopwatch.GetTimestamp();
            var r = s.Bounds;
            bool ok = windows[k].PresentPixels(s.Pixels, r.Width, r.Height, r.X + i % 20, r.Y);
            long c = Stopwatch.GetTimestamp();
            if (!ok) throw new InvalidOperationException("Trail submission failed.");
            if (i < 0) continue;
            alloc[k] += GC.GetAllocatedBytesForCurrentThread() - before;
            draw[k][i] = b - a;
            submit[k][i] = c - b;
        }
        for (int k = 0; k < axes.Length; k++)
        {
            var s = surfaces[k];
            var name = $"line-{dpi}x-{length}-{axes[k].Item1}";
            var total = draw[k].Zip(submit[k], (a, b) => a + b).ToArray();
            int bytes = 4 * s.Bounds.Width * s.Bounds.Height;
            Assert.True(s.Pixels.AsSpan(0, bytes).IndexOfAnyExcept((byte)0) >= 0);
            Report(name + "-draw", draw[k]);
            Report(name + "-submit", submit[k]);
            Report(name, total, alloc[k], bytes);
        }
    }

    private void Replay(int dpi, bool shape, bool combined)
    {
        var trail = new TrailMotion { Shaping = shape };
        var comet = new CometMotion();
        var ribbon = new TrailSurface { GlintMode = shape ? 2 : 0 };
        var path = new TrailVertex[TrailFairing.Segments + 1];
        var ink = new TrailInk(Blue & 0xffffff, Blue, 16 * dpi, Glow: true);
        int size = 24 * dpi;
        var pixels = new uint[size * size];
        for (int y = 0; y < size; y++)
            Array.Fill(pixels, 0xffffffffu, y * size, 1 + y / 2);
        var cursor = new TrailCursorInfo(true, false, 12 * dpi, 2 * dpi, 6 * dpi, null, true)
            { Image = new CursorImage(size, size, 0, 0, pixels) };
        using var window = new NativeLayeredWindow();
        using var dot = new HoverDotOverlay();
        using var wheel = new NativeLayeredWindow();
        var glyph = new ScrollGlyphRenderer();
        dot.SetAppearance("#60FFFF5A", 60, true);
        int visible = 0;
        Measure($"replay-{dpi}x-shape{shape}-mix{combined}", i =>
        {
            double now = i / (double)Hz;
            // Two packets per frame, same figure eight and clock for all variants.
            for (int n = 2 * i - 1; n <= 2 * i; n++)
            {
                double t = n / (2d * Hz);
                trail.Push(new Point(Center.X + (int)Math.Round(310 * dpi * Math.Sin(t * 10)),
                    Center.Y + (int)Math.Round(135 * dpi * Math.Sin(t * 20))), t, dpi, 1000, .18);
            }
            var tip = trail.Latest;
            int count = trail.Sample(path, now, dpi, 160, .18, out float opacity, tip);
            if (count < 2) return;
            var pose = comet.Advance(trail.HeadingPath, now, now - trail.LastFast, trail.Energy, .18);
            ribbon.DrawComet(path.AsSpan(0, count), ink, cursor, pose, Screen, opacity, (float)trail.Energy);
            var r = ribbon.Bounds;
            if (!window.PresentPixels(ribbon.Pixels, r.Width, r.Height, r.X, r.Y))
                throw new InvalidOperationException("Comet submission failed.");
            if (combined)
            {
                dot.MoveTo(tip.X, tip.Y, dpi: dpi);
                Wheel(i, dpi, tip, glyph, wheel);
            }
            visible++;
        });
        Assert.True(visible >= 590);
    }

    private static void Wheel(int i, double dpi, Point tip, ScrollGlyphRenderer glyph, NativeLayeredWindow window)
    {
        var arc = ScrollShape.Create(ScrollFeedbackStyle.DoubleArc, 24, .2, 0, .6, .5 + .4 * Math.Sin(i * .1));
        glyph.Render(arc, ScrollDirection.Up, Blue, dpi, true);
        if (!window.PresentPixels(glyph.Pixels, glyph.Size, glyph.Size, tip.X, tip.Y - 50))
            throw new InvalidOperationException("Wheel submission failed.");
    }

    private void Feedback(int dpi)
    {
        using var wheel = new NativeLayeredWindow();
        var glyph = new ScrollGlyphRenderer();
        Measure($"wheel-{dpi}x", i => Wheel(i, dpi, Center, glyph, wheel));
        using var dot = new HoverDotOverlay();
        dot.SetAppearance("#60FFFF5A", 60, true);
        Measure($"dot-{dpi}x", i => dot.MoveTo(Center.X + i % 80, Center.Y, dpi: dpi));
        using var ring = new NativeClickIndicator();
        var style = new EffectStyle(new AppearanceSetting { RippleDurationMs = 400, EnableHoldBreathing = true }, true);
        Measure($"click-{dpi}x", i =>
        {
            var t = i / (double)Hz;
            if (i % 96 == 0) ring.Begin(Center, dpi, style, Blue, t, false, null);
            else ring.Tick(t);
        });
        ring.Begin(Center, dpi, style, Blue, 0, true, null);
        ring.SetWindowMoveMode(true);
        Measure($"drag-{dpi}x", i =>
        {
            var t = i / (double)Hz;
            ring.MoveHold(new Point(Center.X + (int)(175 * Math.Sin(t * 10)), Center.Y), dpi, style.Size, t);
            ring.Tick(t);
        });
    }

    private void Focus(int dpi, bool full)
    {
        var bounds = new Rectangle(Screen.Location, new Size(1920 * dpi, 1080 * dpi));
        var tip = new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
        using var beacon = new FocusBeacon();
        const int gather = 77, hold = 120, fade = 120, cycles = 4;
        var runs = new[] { new long[gather * cycles], new long[hold * cycles], new long[fade * cycles] };
        var allocations = new long[3];
        for (int pass = -1; pass < cycles; pass++)
        {
            beacon.Trigger(0, true);
            for (int i = 0; i < gather + hold + fade; i++)
            {
                int phase = i < gather ? 0 : i < gather + hold ? 1 : 2;
                int offset = phase == 0 ? i : phase == 1 ? i - gather : i - gather - hold;
                double t = i / (double)Hz;
                var p = phase == 0 ? tip : new Point(tip.X + (int)(110 * dpi * Math.Sin((i - gather) * .07)), tip.Y);
                if (i == gather + hold) Assert.True(beacon.DismissOnClick(p, t));
                long before = GC.GetAllocatedBytesForCurrentThread();
                long start = Stopwatch.GetTimestamp();
                bool active = beacon.Render(p, dpi, -1, t, false, bounds, full);
                long elapsed = Stopwatch.GetTimestamp() - start;
                if (!active) throw new InvalidOperationException("Beacon stopped early.");
                if (pass < 0) continue;
                allocations[phase] += GC.GetAllocatedBytesForCurrentThread() - before;
                runs[phase][pass * (runs[phase].Length / cycles) + offset] = elapsed;
            }
            var screen = typeof(FocusBeacon).GetField("_screen",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.Equal(full, screen.GetValue(beacon) != null);
            beacon.Clear();
        }
        for (int i = 0; i < runs.Length; i++)
            Report($"focus-{dpi}x-full{full}-{new[] { "gather", "move", "fade" }[i]}", runs[i], allocations[i]);
    }
}
