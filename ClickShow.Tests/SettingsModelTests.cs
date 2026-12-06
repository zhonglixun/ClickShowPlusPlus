using System.Windows.Forms;
using ClickShow.Settings;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class SettingsModelTests
    {
        [Fact]
        public void AppearanceClone_IsDeepAndCopiesEveryNewField()
        {
            var original = new AppearanceSetting
            {
                EnableClickCircle = false,
                EnableHoverDot = true,
                EnableHoldFeedback = false,
                EnableHoldBreathing = false,
                SuppressHoldOnTextSelection = false,
                EnableScrollFeedback = true,
                ScrollUpStartDistance = 31,
                ScrollDownStartDistance = 35,
                ScrollTravelDistance = 27,
                ScrollFeedbackColorMode = "Custom",
                ScrollFeedbackColor = "#FF102030",
                IndicatorSize = 222,
                RippleDurationMs = 555,
                RippleEasing = "ElasticOut",
                RipplePreset = "Custom",
                HoverDotSize = 88,
                HoverDotFill = "#80402010"
            };
            original.MouseButtonSettings[MouseButtons.Left].Color = "#FFABCDEF";
            original.MouseButtonSettings[MouseButtons.Left].IsEnabled = false;

            var clone = original.Clone();
            clone.MouseButtonSettings[MouseButtons.Left].Color = "#FF000000";

            Assert.NotSame(original, clone);
            Assert.NotSame(original.MouseButtonSettings, clone.MouseButtonSettings);
            Assert.Equal("#FFABCDEF", original.MouseButtonSettings[MouseButtons.Left].Color);
            Assert.Equal(original.EnableClickCircle, clone.EnableClickCircle);
            Assert.Equal(original.EnableHoldBreathing, clone.EnableHoldBreathing);
            Assert.Equal(original.SuppressHoldOnTextSelection, clone.SuppressHoldOnTextSelection);
            Assert.Equal(original.ScrollUpStartDistance, clone.ScrollUpStartDistance);
            Assert.Equal(original.ScrollDownStartDistance, clone.ScrollDownStartDistance);
            Assert.Equal(original.ScrollTravelDistance, clone.ScrollTravelDistance);
            Assert.Equal(original.ScrollFeedbackColorMode, clone.ScrollFeedbackColorMode);
            Assert.Equal(original.ScrollFeedbackColor, clone.ScrollFeedbackColor);
            Assert.Equal(original.HoverDotFill, clone.HoverDotFill);
        }

        [Fact]
        public void EasingSamples_HaveStableEndpointsAndExpectedShape()
        {
            foreach (var code in RippleEasingFactory.Supported)
            {
                var samples = RippleEasingFactory.Sample(RippleEasingFactory.Create(code));
                Assert.Equal(65, samples.Length);
                Assert.InRange(samples[0], -0.0001, 0.0001);
                Assert.InRange(samples[^1], 0.9999, 1.0001);
            }

            var cubic = RippleEasingFactory.Sample(
                RippleEasingFactory.Create("CubicOut"));
            Assert.True(cubic[16] > 0.5);
        }
    }
}
