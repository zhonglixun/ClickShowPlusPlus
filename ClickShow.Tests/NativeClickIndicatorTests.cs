using ClickShow;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class NativeClickIndicatorTests
    {
        [Fact]
        public void HoldBreathing_ContinuesPastFirstCycle()
        {
            Assert.Equal(0.55, NativeClickIndicator.HoldStartScale, 2);
            Assert.InRange(NativeClickIndicator.EvaluateBreathingWave(0), 0.0, 0.0001);
            Assert.InRange(NativeClickIndicator.EvaluateBreathingWave(0.9), 0.9999, 1.0001);
            Assert.InRange(NativeClickIndicator.EvaluateBreathingWave(1.8), 0.0, 0.0001);
            Assert.InRange(NativeClickIndicator.EvaluateBreathingWave(2.7), 0.9999, 1.0001);
            Assert.InRange(NativeClickIndicator.EvaluateBreathingWave(5.4), 0.0, 0.0001);
            Assert.InRange(
                NativeClickIndicator.EvaluateBreathingStrokeDip(3.4, 0),
                3.34,
                3.35);
            Assert.InRange(
                NativeClickIndicator.EvaluateBreathingStrokeDip(3.4, 0.9),
                3.48,
                3.49);
        }

        [Fact]
        public void NativeStroke_StaysClearAndHoldIsSlightlyThicker()
        {
            var clickStroke = NativeClickIndicator.EvaluateStrokePixels(3.0, 1.0, 0.2);
            var holdStroke = NativeClickIndicator.EvaluateStrokePixels(3.4, 1.0, 0.55);
            Assert.Equal(3.0, clickStroke, 3);
            Assert.Equal(3.4, holdStroke, 3);
            Assert.True(holdStroke > clickStroke);
            Assert.Equal(6.0, NativeClickIndicator.EvaluateStrokePixels(3.0, 2.0, 0.2), 3);
        }

        [Fact]
        public void HoldSettle_UsesResponsiveSoftSpringAndLandsOnTarget()
        {
            Assert.InRange(NativeClickIndicator.HoldSettleSeconds, 0.14, 0.16);
            Assert.Equal(0.0, NativeClickIndicator.EvaluateHoldSettle(0), 6);
            Assert.InRange(
                NativeClickIndicator.EvaluateHoldSettle(NativeClickIndicator.HoldSettleSeconds * 0.25),
                0.45, 0.47);
            Assert.InRange(
                NativeClickIndicator.EvaluateHoldSettle(NativeClickIndicator.HoldSettleSeconds * 0.5),
                0.84, 0.86);
            Assert.True(
                NativeClickIndicator.EvaluateHoldSettle(NativeClickIndicator.HoldSettleSeconds * 0.82) > 1.0);
            Assert.Equal(1.0, NativeClickIndicator.EvaluateHoldSettle(NativeClickIndicator.HoldSettleSeconds), 6);
            Assert.Equal(1.0, NativeClickIndicator.EvaluateHoldSettle(1), 6);
        }

        [Fact]
        public void GlowClickCalibration_LeavesClassicAndHoldFootprintUnchanged()
        {
            Assert.Equal(1.0, NativeClickIndicator.ClickEndScale(glow: false), 6);
            Assert.Equal(0.85, NativeClickIndicator.ClickEndScale(glow: true), 6);
            Assert.Equal(0.55, NativeClickIndicator.HoldPose(0, breathing: false).Scale, 6);

            var clickStart = new NativeClickIndicator.Pose(0.2, 1.0, 3.0);
            Assert.Equal(0.85,
                NativeClickIndicator.Expand(clickStart, 1, 1, NativeClickIndicator.ClickEndScale(true)).Scale, 6);
            Assert.Equal(1.0,
                NativeClickIndicator.Expand(clickStart, 1, 1, NativeClickIndicator.ClickEndScale(false)).Scale, 6);

            var hold = NativeClickIndicator.HoldPose(0, breathing: false);
            var released = NativeClickIndicator.Expand(hold, 1, 1, NativeClickIndicator.ClickEndScale(true));
            Assert.Equal(0.85, released.Scale, 6);
            Assert.Equal(0.0, released.Alpha, 6);
        }

        [Theory]
        [InlineData(1.0, 150)]
        [InlineData(1.25, 188)]
        [InlineData(1.5, 225)]
        [InlineData(2.0, 300)]
        public void LogicalRippleSize_ScalesOnlyWithMonitorDpi(
            double dpiScale,
            int expectedPixels)
        {
            Assert.Equal(
                expectedPixels,
                NativeClickIndicator.EvaluatePixelSize(150, dpiScale));
        }
    }
}
