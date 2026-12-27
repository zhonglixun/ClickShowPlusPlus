using System;
using System.Drawing;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class TrailCurveTests
    {
        [Theory]
        [InlineData(180, 0, 180)]
        [InlineData(144, 0, 144)]
        [InlineData(60, 0, 60)]
        [InlineData(180, 60, 60)]
        [InlineData(180, 120, 120)]
        [InlineData(0, 0, 60)]
        [InlineData(360, 0, 240)]
        public void AutomaticClockUsesPanelCadenceAndHonoursLocks(int refresh, int limit, int fps)
        {
            Assert.Equal(1d / fps, EffectRenderer.FramePeriod(limit, refresh), 9);
            Assert.Equal(fps > 120, FrameClock.UseNativeClock(EffectRenderer.FramePeriod(limit, refresh)));
        }

        [Theory]
        [InlineData(60)]
        [InlineData(120)]
        [InlineData(180)]
        [InlineData(240)]
        public void PhaseCorrectionConvergesWithoutSkippingOrDoublingAFrame(int refresh)
        {
            double period = 1d / refresh;
            var pacing = new TrailFramePacer(10, period);
            double now = 10 + period * .1;
            for (int i = 0; i < 8; i++)
            {
                double due = pacing.Align(now + period, now, period);
                Assert.InRange((due - now) / period, .89999, 1.10001);
                now = due;
            }
            double lead = Math.Min(.002, period / 3);
            Assert.InRange(Math.Abs(Math.IEEERemainder(now + lead - 10, period)), 0, 1e-8);
        }

        [Fact]
        public void MissingStaleOrDifferentMonitorPhaseCannotDelayTheFrame()
        {
            const double period = 1d / 180, due = 10 + period;
            Assert.Equal(due, default(TrailFramePacer).Align(due, 10, period));
            Assert.Equal(due, new TrailFramePacer(9, period).Align(due, 10, period));
            Assert.Equal(due, new TrailFramePacer(11, period).Align(due, 10, period));
            Assert.Equal(due, new TrailFramePacer(10, 1d / 144).Align(due, 10, period));
            Assert.Equal(due, new TrailFramePacer(10, period).Align(due, due - .0003, period));
        }

        [Fact]
        public void OppositeHeadingDoesNotFlipTheUnfoldingArrow()
        {
            var field = new CursorField(new CursorImage(1, 1, 0, 0, new[] { 0xffffffffu }), 0, 0);
            float before = field.Rotation(MathF.PI - .01f, 0, .45f);
            float after = field.Rotation(-MathF.PI + .01f, 0, .45f);
            Assert.InRange(Math.Abs(after - before), 0, .03f);
            field.ResetRotation();
            Assert.True(field.Rotation(-MathF.PI + .01f, 0, .45f) < 0);
        }

        [Fact]
        public void HairpinReleasesTheOldBranchInsteadOfTracingBackThroughTheHead()
        {
            var trace = new[] { new TrailVertex(0, 0, 0), new TrailVertex(120, 0, .75f),
                new TrailVertex(80, 0, 1) };
            var output = new TrailVertex[192];
            int n = TrailCurve.Fit(trace, output, Point.Empty, 1, 160);
            Assert.True(n > 4);
            for (int i = 1; i < n; i++)
            {
                Assert.True(output[i].X >= output[i - 1].X);
                Assert.True(output[i].Fraction > output[i - 1].Fraction);
            }
            Assert.InRange(output[n - 1].X, 104f, 120f);
            Assert.Equal(1f, output[n - 1].Fraction);
        }

        [Theory]
        [InlineData(110)]
        [InlineData(160)]
        [InlineData(240)]
        public void ReversalFadesOldBranchWithoutASingleFrameChop(int length)
        {
            var trace = new TrailVertex[3];
            var output = new TrailVertex[192];
            double previous = length;
            for (int back = 15; back < length; back += 15)
            {
                trace[1] = new TrailVertex(back, 0, (float)back / length);
                trace[2] = new TrailVertex(2 * back - length, 0, 1);
                int n = TrailCurve.Fit(trace, output, Point.Empty, 1, length);
                double distance = 0;
                for (int i = 1; i < n; i++)
                    distance += Math.Abs(output[i].X - output[i - 1].X);
                Assert.True(n > 2);
                Assert.InRange(Math.Abs(distance - previous), 0, 45);
                previous = distance;
            }
        }

        [Theory]
        [InlineData(1)]
        [InlineData(1.5)]
        [InlineData(2)]
        public void BodySmoothsJitterWithoutMovingTheLiveTip(double dpi)
        {
            var raw = new TrailVertex[41];
            var output = new TrailVertex[192];
            for (int i = 0; i < raw.Length; i++)
                raw[i] = new TrailVertex((float)(4 * dpi * i), (float)(i % 2 == 0 ? dpi : -dpi), i / 40f);
            int n = TrailCurve.Fit(raw, output, new Point(-2, 3), dpi, 160 * dpi);
            Assert.Equal(new TrailVertex(-2, 3, 0), output[0]);
            Assert.True(n > 20);
            for (int i = 18; i < n - 6; i++)
                Assert.InRange(Math.Abs(output[i].Y) / dpi, 0, .35);
        }

        [Fact]
        public void BriefPauseDoesNotEraseThePathOrSnapToFullLength()
        {
            var trail = new TrailMotion();
            var path = new TrailVertex[192];
            for (int i = 0; i <= 100; i++) trail.Push(new Point(10 * i, 0), i * .005, 1, 1000, .18);
            int n = trail.Sample(path, .60, 1, 160, .18, out _);
            float previous = path[0].X - path[n - 1].X;
            for (int i = 1; i <= 16; i++)
            {
                var p = new Point(1000 + 10 * i, 0);
                trail.Push(p, .60 + i * .005, 1, 1000, .18);
                n = trail.Sample(path, .60 + i * .005, 1, 160, .18, out _);
                Assert.True(n >= 2);
                float length = path[0].X - path[n - 1].X;
                Assert.InRange(Math.Abs(length - previous), 0, 18);
                previous = length;
            }
            Assert.Equal(0, trail.Sample(path, .9, 1, 160, .18, out _));
        }
    }
}
