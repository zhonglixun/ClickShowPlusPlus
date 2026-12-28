using System;
using System.Diagnostics;
using System.Drawing;
using ClickShow;

namespace TrailLab;

internal sealed class Replay(TrailSample[] samples, int count, Rectangle area, double dpi)
{
    internal const int Hz = 120;
    internal const double Fade = .180;
    private const int SyntheticCount = 81;
    internal readonly Rectangle Area = area;
    internal readonly double Dpi = dpi;
    internal readonly int LastFrame = (int)Math.Ceiling((samples[count - 1].Time + Fade) * Hz) + 1;
    internal readonly Variant[] Variants =
    [
        new("A   原版", false, 0),
        new("B   原版 · 关闭高光方向偏移", false, 1),
        new("C   只改曲线", true, 0),
        new("D   塑形 + 稳定高光", true, 2)
    ];

    private int _next;
    internal int Frame { get; private set; } = -1;
    internal Point Tip => samples[_next - 1].Point;

    // 四组共用一个输入游标。显示漏帧时仍逐步计算，不改原始包的时间。
    internal void AdvanceTo(int target)
    {
        while (Frame < target && Frame < LastFrame)
        {
            double now = ++Frame / (double)Hz;
            int first = _next;
            while (_next < count && samples[_next].Time <= now) _next++;
            var batch = samples.AsSpan(first, _next - first);
            foreach (var variant in Variants) variant.Step(batch, now, Tip, Area, Dpi);
            Variants[1].Compare(Variants[0]);
            Variants[2].Compare(Variants[0]);
            Variants[3].Compare(Variants[2]);
        }
    }

    internal static Replay Synthetic(double dpi)
    {
        var input = new TrailSample[SyntheticCount];
        int Px(int dip) => (int)Math.Round(dip * dpi);
        for (int i = 0; i < input.Length; i++)
        {
            int y = 48 + 5 * Math.Abs(i % 32 - 16) + (i % 8 < 4 ? 2 : -2);
            input[i] = new(new Point(Px(32 + i * 6), Px(y)), i * .004);
        }
        return new Replay(input, input.Length, new Rectangle(0, 0, Px(560), Px(180)), dpi);
    }

    internal static int SelfCheck()
    {
        var replay = Synthetic(1);
        replay.AdvanceTo(24);
        foreach (var v in replay.Variants)
            if (!v.Drawing || v.Pixels.IndexOfAnyExcept((byte)0) < 0) return 1;
        var a = replay.Variants[0];
        var d = replay.Variants[3];
        if (!a.Motion.HeadingPath.SequenceEqual(d.Motion.HeadingPath) ||
            Snapshot.HeadDelta(a.Surface, d.Surface, replay.Tip, replay.Dpi) != 0) return 1;
        replay.AdvanceTo(replay.LastFrame);
        foreach (var v in replay.Variants)
            if (v.Drawing || v.PeakError > .01) return 1;
        for (int i = 1; i < replay.Variants.Length; i++)
            if (replay.Variants[i].DifferentFrames == 0) return 1;
        return replay._next == SyntheticCount ? 0 : 1;
    }
}

internal sealed class Variant(string title, bool shaping, int glintMode)
{
    internal readonly TrailMotion Motion = new() { Shaping = shaping };
    private readonly TrailVertex[] _path = new TrailVertex[TrailFairing.Segments + 1];
    internal ReadOnlySpan<TrailVertex> Path => _path.AsSpan(0, Motion.HeadingPath.Length);
    internal readonly TrailSurface Surface = new() { GlintMode = glintMode };
    internal readonly string Title = title;
    internal bool Drawing { get; private set; }
    internal double PeakError { get; private set; }
    internal int DifferentFrames { get; private set; }
    private Variant _reference;
    private float _energy;
    private long _ticks, _drawTicks, _bytes;
    private int _draws;

    internal void Step(ReadOnlySpan<TrailSample> batch, double now, Point tip, Rectangle area, double dpi)
    {
        long before = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        foreach (var s in batch) Motion.Push(s.Point, s.Time, dpi, 1000, Replay.Fade);
        int n = Motion.Sample(_path, now, dpi, 160, Replay.Fade, out float opacity, tip);
        float energy = n > 1 ? (float)Motion.Energy * opacity : 0;
        long drawStart = 0;
        if (n > 1)
        {
            float acceleration = Drawing ? TrailGlow.Acceleration(energy, _energy, 1d / Replay.Hz) : energy;
            var ink = new TrailInk(0x268aff, unchecked((int)0xff268aff), (float)(16 * dpi), Glow: true);
            drawStart = Stopwatch.GetTimestamp();
            Surface.Draw(_path.AsSpan(0, n), ink, 0, 0, area, opacity, energy: energy, acceleration: acceleration);
        }
        long end = Stopwatch.GetTimestamp();
        _bytes += GC.GetAllocatedBytesForCurrentThread() - before;
        _ticks += end - start;
        _energy = energy;
        Drawing = n > 1;
        if (!Drawing) return;
        _drawTicks += end - drawStart;
        _draws++;
        double dx = _path[0].X - tip.X, dy = _path[0].Y - tip.Y;
        PeakError = Math.Max(PeakError, Math.Sqrt(dx * dx + dy * dy) / dpi);
    }

    internal ReadOnlySpan<byte> Pixels =>
        Surface.Pixels.AsSpan(0, Surface.Bounds.Width * Surface.Bounds.Height * 4);

    internal void Compare(Variant other)
    {
        _reference = other;
        if (Drawing != other.Drawing || Drawing &&
            (Surface.Bounds != other.Surface.Bounds || !Pixels.SequenceEqual(other.Pixels)))
            DifferentFrames++;
    }

    internal string Stats(int steps)
    {
        double us = 1_000_000d / Stopwatch.Frequency;
        string draw = _draws == 0 ? "—" : $"{_drawTicks * us / _draws:F1} μs";
        string error = _draws == 0 ? "—" : $"{PeakError:F3} DIP";
        return $"每步 {_ticks * us / steps:F1} μs   ·   光栅 {draw}   ·   分配 {_bytes:N0} B\n" +
               $"拖尾 {_draws}/{steps}   ·   头误差峰值 {error}" +
               (_reference == null ? "" : $"   ·   异于 {_reference.Title[0]} {DifferentFrames} 帧");
    }
}
