using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Windows.Forms;
using ClickShow.Settings;
using ClickShow.Utility;
using Xunit;
using Press = ClickShow.Entities.MouseButtonState;

namespace ClickShow.Tests
{
    public sealed class EffectPipelineTests
    {
        [Fact]
        public void OnlyFreshProfilesOptIntoGlow()
        {
            var setting = new AppSetting();
            Assert.True(setting.EnableGlow);
            var json = MyJsonConverter.Serialize(setting);
            Assert.True(SettingsJson.Parse(json).EnableGlow);
            setting.EnableGlow = false;
            Assert.False(SettingsJson.Parse(MyJsonConverter.Serialize(setting)).EnableGlow);
            var legacy = JsonNode.Parse(json).AsObject();
            Assert.True(legacy.Remove("EnableGlow"));
            Assert.False(SettingsJson.Parse(legacy.ToJsonString()).EnableGlow);
            Assert.False(SettingsJson.Parse("{\"IndicatorSize\":150}").EnableGlow);
        }

        [Fact]
        public void RejectedSettingsLeaveOldObjectUsable()
        {
            using var runtime = new ClickShowRuntime();
            var original = new AppSetting();
            runtime.ReplaceSetting(original);
            var invalid = new AppSetting();
            invalid.Dark.MouseButtonSettings = null;
            Assert.Throws<InvalidDataException>(() => runtime.ReplaceSetting(invalid));
            Assert.Same(original, runtime.Setting);
            var next = new AppSetting();
            runtime.ReplaceSetting(next);
            Assert.Same(next, runtime.Setting);
        }

        [Theory]
        [InlineData(1, 16)]
        [InlineData(1.25, 20)]
        [InlineData(1.5, 24)]
        [InlineData(2, 32)]
        public void DragThresholdIsLogicalAndHoldCanStartWithoutMotion(double dpi, int distance)
        {
            var style = new EffectStyle(new AppearanceSetting());
            var press = new Press { Dpi = dpi, Origin = Point.Empty, Style = style };
            Assert.False(press.WantsHold(new Point(distance - 1, 0), .299));
            Assert.True(press.WantsHold(new Point(distance, 0), .299));
            Assert.True(press.WantsHold(Point.Empty, .299));
            var still = new Press { Dpi = dpi, Style = style };
            Assert.True(still.WantsHold(Point.Empty, .301));
            var textStill = new Press { Dpi = dpi, Style = style, TextSelection = true };
            Assert.False(textStill.WantsHold(Point.Empty, 2));
        }

        [Fact]
        public void CachedStyleDoesNotReadMutableSettingsOnTheRenderer()
        {
            var source = new AppearanceSetting();
            var style = new EffectStyle(source, true);
            var original = source.IndicatorSize;
            source.IndicatorSize = 315;
            source.MouseButtonSettings[MouseButtons.Left].IsEnabled = false;
            Assert.True(style.TryColor(MouseButtons.Left, out _));
            Assert.Equal(original, style.Size);
            Assert.True(style.Glow);
        }

        [Fact]
        public void HoldInertia_IsCapturedIndependentlyFromBreathing()
        {
            var source = new AppearanceSetting();
            Assert.True(source.EnableHoldInertia);
            Assert.True(source.EnableHoldBreathing);

            var enabled = new EffectStyle(source);
            Assert.True(enabled.Inertia);

            source.EnableHoldInertia = false;
            var disabled = new EffectStyle(source);
            Assert.False(disabled.Inertia);
            Assert.True(disabled.Breathing);
            Assert.False(source.Clone().EnableHoldInertia);
        }

        [Fact]
        public void SurfaceCoversBothExpansionAndElasticOvershoot()
        {
            foreach (double dpi in new[] { 1, 1.25, 1.5, 2 })
            foreach (int dip in new[] { 50, 150, 400 })
            foreach (string easing in RippleEasingFactory.Supported)
            {
                var style = new EffectStyle(new AppearanceSetting { RippleEasing = easing });
                int size = NativeClickIndicator.EvaluatePixelSize(dip, dpi);
                foreach (bool glow in new[] { false, true })
                {
                    double peak = 1 + (style.Peak - 1) * (glow ? .87 : .80);
                    int buffer = NativeClickIndicator.BufferSize(size, dpi, peak, glow);
                    Assert.Equal(0, (buffer - size) % 2);
                    foreach (var from in new[] { .154, .2, .55 })
                    {
                        if (!glow && from < .2) continue;
                        double diameter = (size - 6 * dpi) * (from + (1 - from) * style.Easing.Max());
                        Assert.True(diameter + (glow ? 14 : 3) * dpi <= buffer);
                    }
                }
            }
        }

        [Fact]
        public void ReleaseStartsAtCurrentPoseAndDoesNotRestartBreathing()
        {
            var pose = NativeClickIndicator.HoldPose(.9, true);
            Assert.Equal(pose, NativeClickIndicator.Expand(pose, 0, 0));
            Assert.Equal(.88, pose.Alpha, 6);
            Assert.Equal(.8, NativeClickIndicator.HoldPose(0, false).Alpha);
            Assert.Equal(0, NativeClickIndicator.Expand(pose, 1, 1).Alpha);
        }

        [Fact]
        public void FrameScheduleAvoidsIntegerMillisecondDriftAndSkipsMissedTicks()
        {
            var deadline = 10.0;
            for (int i = 0; i < 120; i++)
                deadline = EffectRenderer.NextDeadline(deadline, 1.0 / 120, deadline + .001);
            Assert.Equal(11, deadline, 8);
            var afterGap = EffectRenderer.NextDeadline(deadline, 1.0 / 120, 11.099);
            Assert.InRange(afterGap, 11.099, 11.1074);
        }
    }
}
