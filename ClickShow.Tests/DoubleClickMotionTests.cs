using System;
using ClickShow.Settings;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class DoubleClickMotionTests
    {
        private static DoubleClickMotion Reference(DoubleClickStyle style, double duration = .4)
        {
            var motion = new DoubleClickMotion(style, .2, duration);
            motion.SetFirst(new NativeClickIndicator.Pose(31.63 / 75, .787, 2.31), new() { Sweep = .45f });
            return motion;
        }

        [Theory]
        [InlineData(DoubleClickStyle.Chase, .365, 44.5, 65.5)]
        [InlineData(DoubleClickStyle.Bloom, .300, 13.35, 61.35)]
        public void ReferencePairMeetsAtOneRimThenExpandsAndFades(
            DoubleClickStyle style, double merge, double radius, double end)
        {
            var motion = Reference(style);
            Assert.Equal(31.63, motion.Sample(.2, true).Pose.Scale * 75, 3);
            Assert.Equal(0, motion.Sample(.249, false).Pose.Alpha);
            motion.Release(.25, .178);
            Assert.Equal(13.35, motion.Sample(.25, false).Pose.Scale * 75, 3);
            foreach (var outer in new[] { true, false })
            {
                var before = motion.Sample(merge - .000001, outer);
                Assert.InRange(Math.Abs(before.Pose.Scale * 75 - radius), 0, .01);
            }
            Assert.Equal(0, motion.Sample(merge + .000001, true).Pose.Alpha);
            var joined = motion.Sample(merge + .000001, false);
            Assert.True(joined.Light.Boost > .99 && joined.Pose.Alpha > .99);
            Assert.InRange(Math.Abs(motion.Sample(.649, false).Pose.Scale * 75 - end), 0, .01);
            Assert.Equal(0, motion.Sample(.651, false).Pose.Alpha);
        }

        [Fact]
        public void LensChangesAxisThenReturnsToACircle()
        {
            var motion = Reference(DoubleClickStyle.Lens);
            motion.Release(.25, .178);
            Assert.Equal(1, motion.FirstFade(.2));
            Assert.Equal(0, motion.FirstFade(.37));
            var horizontal = motion.Sample(.32, false).Light;
            var vertical = motion.Sample(.46, false).Light;
            Assert.Equal(0, horizontal.Heading);
            Assert.Equal(1.35f, horizontal.Stretch, 3);
            Assert.Equal(MathF.PI / 2, vertical.Heading, 3);
            Assert.Equal(.92f, vertical.Stretch, 3);
            Assert.Equal(0f, motion.Sample(.55, false).Light.Stretch, 4);
            Assert.Equal(0, motion.Sample(.671, false).Pose.Alpha);
        }

        [Theory]
        [InlineData(DoubleClickStyle.Chase)]
        [InlineData(DoubleClickStyle.Bloom)]
        [InlineData(DoubleClickStyle.Lens)]
        public void TimingTracksConfiguredDurationAndDoesNotWaitForAnExpiredFirstRing(DoubleClickStyle style)
        {
            var expected = Reference(style);
            expected.Release(.25, .178);
            foreach (double duration in new[] { .1, .4, .8 })
            {
                double scale = duration / .4;
                var motion = Reference(style, duration);
                motion.Release(.2 + .05 * scale, .178);
                for (int i = 0; i <= 48; i++)
                {
                    double offset = .003 + i * .01;
                    var a = expected.Sample(.2 + offset, false).Pose;
                    var b = motion.Sample(.2 + offset * scale, false).Pose;
                    Assert.InRange(Math.Abs(a.Scale - b.Scale), 0, .00001);
                    Assert.InRange(Math.Abs(a.Alpha - b.Alpha), 0, .00001);
                }
                var late = new DoubleClickMotion(style, .5, duration);
                late.Release(.64, .15);
                Assert.Equal(.15, late.Sample(.64, false).Pose.Scale, 5);
                Assert.True(late.Sample(.64 + .25 * duration, false).Pose.Alpha > 0);
                Assert.Equal(0, late.Sample(.64 + 1.2 * duration, false).Pose.Alpha);
            }
        }
    }
}
