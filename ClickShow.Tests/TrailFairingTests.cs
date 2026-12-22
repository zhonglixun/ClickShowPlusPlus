using System;
using System.Drawing;
using System.Numerics;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class TrailFairingTests
    {
        private static Vector2 V(TrailVertex p) => new(p.X, p.Y);

        private static double Length(ReadOnlySpan<TrailVertex> path)
        {
            double total = 0;
            for (int i = 1; i < path.Length; i++)
                total += Vector2.Distance(V(path[i]), V(path[i - 1]));
            return total;
        }

        // A strictly increasing projection rules out even a short folded-back
        // section. Test the rendered vertices rather than the control angles.
        private static void CheckCurve(ReadOnlySpan<TrailVertex> path, double length)
        {
            Assert.Equal(49, path.Length);
            Assert.Equal(0, path[0].Fraction);
            Assert.Equal(1, path[^1].Fraction);
            Assert.InRange(Math.Abs(Length(path) - length), 0, .016);
            double angle = 0, min = double.PositiveInfinity, max = double.NegativeInfinity;
            for (int i = 1; i < path.Length; i++)
            {
                var d = V(path[i]) - V(path[i - 1]);
                Assert.True(path[i].Fraction > path[i - 1].Fraction);
                Assert.InRange(Math.Abs(d.Length() - length / 48), 0, .001);
                double turn = Math.IEEERemainder(Math.Atan2(d.Y, d.X) - angle, Math.Tau);
                angle += turn;
                min = Math.Min(min, angle);
                max = Math.Max(max, angle);
            }
            Assert.InRange(max - min, 0, 2.52);
        }

        [Theory]
        [InlineData(30, 1, 30)]
        [InlineData(60, 1.25, 110)]
        [InlineData(90, 1.5, 160)]
        [InlineData(120, 2, 240)]
        [InlineData(180, 1, 160)]
        [InlineData(240, 2, 160)]
        public void LivePathCorrectsTurnsWithoutChangingTheHotspotOrLength(int fps, double dpi, int length)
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
                Assert.Equal(new TrailVertex(tip.X, tip.Y, 0), output[0]);
                Assert.Equal(output[0], motion.HeadingPath[0]);
                CheckCurve(output.AsSpan(0, count), Length(motion.HeadingPath));
                frames++;
            }
            Assert.True(frames > fps / 2);
            motion.Clear();
            Assert.True(motion.HeadingPath.IsEmpty);
        }

        [Fact]
        public void HairpinIsRoundedAndDoesNotFormALoop()
        {
            var hairpin = new TrailVertex[] { new(0, 0, 0), new(80, 0, .5f), new(0, 0, 1) };
            var output = new TrailVertex[49];
            var fairing = new TrailFairing();
            int n = fairing.Apply(hairpin, output, 0);
            CheckCurve(output.AsSpan(0, n), 160);
            Assert.True(Math.Abs(output[24].Y) > 10);
        }

        [Fact]
        public void HeadingAcrossTheAngleBoundaryTakesTheShortWay()
        {
            var fairing = new TrailFairing();
            var output = new TrailVertex[49];
            var path = new TrailVertex[] { new(0, 0, 0), new(-160, 1, 1) };
            for (int i = 0; i < 40; i++)
            {
                path[1] = path[1] with { Y = i % 2 == 0 ? 1 : -1 };
                fairing.Apply(path, output, i / 240d);
                Assert.True(output[^1].X < -159);
                Assert.InRange(Math.Abs(output[^1].Y), 0, 1.01);
            }
        }

        [Fact]
        public void ReversalRateScalesWithTimeAndResetForgetsThePriorDirection()
        {
            var fairing = new TrailFairing();
            var output = new TrailVertex[49];
            var path = new TrailVertex[] { new(0, 0, 0), new(160, 0, 1) };
            fairing.Apply(path, output, 0);
            path[1] = new(-160, 0, 1);
            fairing.Apply(path, output, 1d / 240);
            double fast = Math.Abs(Math.Atan2(output[1].Y, output[1].X));
            Assert.InRange(fast, .49, .51);

            fairing.Reset();
            path[1] = new(160, 0, 1);
            fairing.Apply(path, output, 0);
            path[1] = new(-160, 0, 1);
            fairing.Apply(path, output, 1d / 120);
            Assert.InRange(Math.Abs(Math.Atan2(output[1].Y, output[1].X)), .98, 1.01);

            Assert.Equal(0, fairing.Apply(default, output, .01));
            fairing.Apply(path, output, .02);
            Assert.True(output[^1].X < -159);
            path[1] = new(160, 0, 1);
            fairing.Apply(path, output, .25);
            Assert.True(output[^1].X > 159);
        }

        [Fact]
        public void HotPathDoesNotAllocateAndSmallBuffersAreBounded()
        {
            var motion = new TrailMotion();
            var output = new TrailVertex[49];
            for (int i = 0; i <= 80; i++)
                motion.Push(new Point(i * 8, i % 3), i * .004, 1, 1000, .18);
            Assert.Equal(3, motion.Sample(output.AsSpan(0, 3), .32, 1, 160, .18, out _));
            Assert.Equal(1, output[2].Fraction);
            int total = 0;
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 1; i <= 18; i++)
                total += motion.Sample(output, .32 + i * .004, 1, 160, .18, out _);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
            Assert.Equal(18 * 49, total);
            Assert.Equal(0, allocated);
        }
    }
}
