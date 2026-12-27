using System;
using System.Drawing;
using System.Numerics;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class TrailFairingTests
    {
        private static Vector2 V(TrailVertex p) => new(p.X, p.Y);

        private static double CheckCurve(ReadOnlySpan<TrailVertex> path, Point tip)
        {
            Assert.InRange(path.Length, 2, TrailFairing.Segments + 1);
            Assert.Equal(new TrailVertex(tip.X, tip.Y, 0), path[0]);
            Assert.Equal(1, path[^1].Fraction);
            double length = 0;
            for (int i = 1; i < path.Length; i++)
            {
                float step = Vector2.Distance(V(path[i]), V(path[i - 1]));
                Assert.True(float.IsFinite(step) && step > 0);
                Assert.True(path[i].Fraction > path[i - 1].Fraction);
                length += step;
            }
            return length;
        }

        [Theory]
        [InlineData(30, 1, 30)]
        [InlineData(60, 1.25, 110)]
        [InlineData(90, 1.5, 160)]
        [InlineData(120, 2, 240)]
        [InlineData(180, 1, 160)]
        [InlineData(240, 2, 160)]
        public void LivePathKeepsTheHotspotAndUsesTheSamePathForRotation(int fps, double dpi, int length)
        {
            var motion = new TrailMotion();
            var output = new TrailVertex[192];
            int frames = 0, sample = 0;
            for (int frame = 1; frame <= fps; frame++)
            {
                double now = frame / (double)fps;
                while (sample <= now * 1000)
                {
                    double t = sample++ / 1000d;
                    double x = 126 * Math.Sin(t * 21) + 1.5 * Math.Sin(t * 113);
                    double y = 63 * Math.Sin(t * 42) + 1.3 * Math.Cos(t * 155);
                    motion.Push(new Point((int)(x * dpi) - 1920, (int)(y * dpi)), t, dpi, 1000, .18);
                }
                var tip = new Point(motion.Latest.X + 2, motion.Latest.Y - 3);
                int count = motion.Sample(output, now, dpi, length, .18, out _, tip);
                if (count == 0) continue;
                var path = output.AsSpan(0, count);
                Assert.True(motion.HeadingPath.SequenceEqual(path));
                Assert.InRange(CheckCurve(path, tip), 1, length * dpi * TrailMotion.MaxStretch + .02);
                frames++;
            }
            Assert.True(frames > fps / 2);
            motion.Clear();
            Assert.True(motion.HeadingPath.IsEmpty);
        }

        [Theory]
        [InlineData(60, 0, 0)]
        [InlineData(120, 0, 0)]
        [InlineData(144, 0, 0)]
        [InlineData(180, 0, 0)]
        [InlineData(180, 40, -1)]
        [InlineData(180, 40, 0)]
        [InlineData(180, 40, 1)]
        [InlineData(240, 80, 1)]
        public void ReversalShortensInsteadOfInventingASidewaysArc(int hz, int brakeMs, int offset)
        {
            var motion = new TrailMotion();
            var path = new TrailVertex[TrailFairing.Segments + 1];
            int ms = 0;
            double shortest = double.MaxValue, previous = 0;
            // 500 Hz, 2000 DIP/s; reverse at 200 ms, with optional linear braking
            // and a single pixel of vertical deviation on either side of the apex.
            for (int frame = 1; frame <= hz * .38; frame++)
            {
                while (ms * hz <= frame * 1000)
                {
                    double t = Math.Abs(ms - 200), half = brakeMs / 2d;
                    double x = t >= half ? -2 * t + half : -t * t / half;
                    motion.Push(new Point((int)Math.Round(x), t <= 8 ? offset : 0), ms / 1000d, 1, 1000, .18);
                    ms += 2;
                }
                double now = frame / (double)hz;
                int n = motion.Sample(path, now, 1, 160, .18, out _);
                if (now < .18) continue;
                double length = CheckCurve(path.AsSpan(0, n), motion.Latest);
                for (int i = 0; i < n; i++)
                    Assert.InRange(path[i].Y, (float)Math.Min(0, offset), (float)Math.Max(0, offset));
                if (previous > 0) Assert.True(Math.Abs(previous - length) < 6500d / hz);
                previous = length;
                shortest = Math.Min(shortest, length);
            }
            Assert.InRange(shortest, 40, 140);
            Assert.InRange(previous, 185, 198);
        }

        [Fact]
        public void ANewTipDoesNotDragAnEstablishedBendAlongWithIt()
        {
            var motion = new TrailMotion();
            for (int i = 0; i <= 160; i++)
                motion.Push(new Point(Math.Min(i * 2, 260), Math.Max(0, i * 2 - 260)), i * .001, 1, 1000, .18);
            var a = new TrailVertex[96];
            var b = new TrailVertex[96];
            int n = motion.Sample(a, .16, 1, 160, .18, out _);
            var tip = new Point(260, 77);
            int m = motion.Sample(b, .168, 1, 160, .18, out _, tip);
            CheckCurve(b.AsSpan(0, m), tip);
            // The right angle, more than one kernel away from either end, is
            // sampled on the same grid even when the OS tip is 17 px ahead.
            int shared = 0;
            for (int i = 1; i < n - 1; i++)
            {
                if (a[i].X < 240 || a[i].Y > 20) continue;
                float nearest = float.MaxValue;
                for (int j = 0; j < m; j++) nearest = Math.Min(nearest, Vector2.Distance(V(a[i]), V(b[j])));
                Assert.InRange(nearest, 0, .01f);
                shared++;
            }
            Assert.True(shared >= 7);
        }

        [Fact]
        public void HotPathDoesNotAllocateAndSmallBuffersAreBounded()
        {
            var motion = new TrailMotion();
            var output = new TrailVertex[TrailFairing.Segments + 1];
            for (int i = 0; i <= 80; i++)
                motion.Push(new Point(i * 8, i % 3), i * .004, 1, 1000, .18);
            Assert.Equal(0, motion.Sample(output.AsSpan(0, 1), .32, 1, 160, .18, out _));
            Assert.Equal(3, motion.Sample(output.AsSpan(0, 3), .32, 1, 160, .18, out _));
            Assert.Equal(1, output[2].Fraction);
            int total = 0;
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 1; i <= 18; i++)
                total += motion.Sample(output, .32 + i * .004, 1, 160, .18, out _);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
            Assert.InRange(total, 18 * 2, 18 * output.Length);
            Assert.Equal(0, allocated);
        }
    }
}
