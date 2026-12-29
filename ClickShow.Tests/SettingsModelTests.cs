using System.Windows.Forms;
using ClickShow.Settings;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class SettingsModelTests
    {
        [Theory]
        [InlineData(MouseButtons.Left)]
        [InlineData(MouseButtons.Middle)]
        [InlineData(MouseButtons.Right)]
        [InlineData(MouseButtons.XButton1)]
        [InlineData(MouseButtons.XButton2)]
        public void ScrollColorFollowsTheLogicalSlotEvenWithoutItsRipple(MouseButtons button)
        {
            var settings = new AppSetting();
            settings.SwapSideButtons();
            foreach (var profile in new[] { settings.Light, settings.Dark })
            {
                bool light = profile == settings.Light;
                profile.ScrollFeedbackColorMode = button.ToString().ToLowerInvariant();
                profile.MouseButtonSettings[button].IsEnabled = false;
                profile.MouseButtonSettings[button].Color = light ? "#38123456" : "#ABCDEF";
                Assert.Equal(light ? "#38123456" : "#ABCDEF", profile.ResolveScrollColor());
                Assert.Equal(light ? 0x38123456 : unchecked((int)0xFFABCDEF), new EffectStyle(profile, light).ScrollColor);
            }
            Assert.Equal("#38123456", settings.Light.ResolveScrollColor());
        }

        [Fact]
        public void ScrollCustomColorKeepsAlphaAndBadDraftFallsBackToBlue()
        {
            var profile = new AppearanceSetting { ScrollFeedbackColorMode = "Custom", ScrollFeedbackColor = "#01020304" };
            Assert.Equal("#01020304", profile.ResolveScrollColor());
            profile.ScrollFeedbackColor = "#invalid";
            Assert.Equal("#FF1E90FF", profile.ResolveScrollColor());
        }

        [Theory]
        [InlineData(1, "X2", "X1")]
        [InlineData(2, "X1", "X2")]
        public void NativeCalibrationClearsThePairButNotAnIndependentChord(int index, string opposite, string normal)
        {
            var setting = new AppSetting();
            setting.RecordSideButton(3 - index, normal);
            setting.RecordSideButton(index, opposite);
            Assert.True(setting.SideButtonsSwapped);
            Assert.Equal("X2", setting.SideButton1Trigger);
            Assert.Equal("X1", setting.SideButton2Trigger);
            setting.RecordSideButton(index, normal);
            Assert.False(setting.SideButtonsSwapped);
            Assert.Equal("", index == 1 ? setting.SideButton2Trigger : setting.SideButton1Trigger);
            setting.RecordSideButton(3 - index, "11+4B");
            setting.RecordSideButton(index, opposite);
            setting.ClearSideButton(index);
            Assert.False(setting.SideButtonsSwapped);
            Assert.Equal("11+4B", index == 1 ? setting.SideButton2Trigger : setting.SideButton1Trigger);
            setting.RecordSideButton(index, opposite);
            setting.ClearSideButton(3 - index);
            Assert.False(setting.SideButtonsSwapped);
            Assert.Equal("", setting.SideButton1Trigger);
            Assert.Equal("", setting.SideButton2Trigger);
        }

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
