using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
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
        public void StandalonePreviewOwnsARendererWithoutStartingTrayOrMouseHook()
        {
            using var runtime = new ClickShowRuntime();
            runtime.ReplaceSetting(new AppSetting());
            Assert.Null(runtime.Effects);
            runtime.StartPreviewOnly();
            var renderer = runtime.Effects;
            Assert.NotNull(renderer);
            Assert.False(runtime.HookStarted);
            Assert.Null(runtime.TaskbarIcon);
            Assert.Throws<InvalidOperationException>(() => runtime.StartPreviewOnly());
            Assert.Same(renderer, runtime.Effects);
            runtime.Dispose();
            Assert.Null(runtime.Effects);
            Assert.Throws<ObjectDisposedException>(() => runtime.StartPreviewOnly());
        }

        [Theory]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(true, true)]
        public void LocalMotionResumesAfterLeavingAndReopeningThePreview(bool hover, bool trail)
        {
            using var changed = new AutoResetEvent(false);
            using var effects = new EffectRenderer(previewOnly: true);
            var appearance = new AppearanceSetting
            {
                EnableHoverDot = hover,
                EnableTrail = trail,
                EnableTrailMorph = false,
                EnableScrollFeedback = true
            };
            effects.Configure(new AppSetting { Light = appearance, Dark = appearance }, false);
            effects.MotionTrackingChanged += _ => changed.Set();
            // Exercise the real frame thread, never move the system pointer or
            // attach a global hook. The target rectangle is outside the desktop.
            var bounds = new Rectangle(-30000, -30000, 400, 130);
            var style = new EffectStyle(appearance, glow: true);
            for (int pass = 0; pass < 2; pass++)
            {
                effects.SetPreview(new IntPtr(1), bounds, style);
                Assert.True(changed.WaitOne(3000));
                Assert.True(effects.WantsMotionEvents);
                effects.Move(bounds.X + 30, bounds.Y + 60);
                effects.Move(bounds.X + 94, bounds.Y + 60);
                effects.Scroll(true, bounds.Location, 30);
                effects.LeavePreview();
                Assert.True(effects.WantsMotionEvents);
                effects.SetPreview(IntPtr.Zero, default, null);
                Assert.True(changed.WaitOne(3000));
                Assert.False(effects.WantsMotionEvents);
            }
        }

        [Theory]
        [InlineData(true, 120, ScrollDirection.Up)]
        [InlineData(true, -30, ScrollDirection.Down)]
        [InlineData(false, 15, ScrollDirection.Right)]
        [InlineData(false, -240, ScrollDirection.Left)]
        public void LocalWheelKeepsSignedScreenCoordinatesAndFineDeltas(
            bool vertical, int rawDelta, ScrollDirection direction)
        {
            var bounds = new Rectangle(-1600, -550, 900, 160);
            var wParam = new IntPtr((rawDelta << 16) | 0x0008);
            var lParam = new IntPtr((-470 << 16) | (-1234 & 0xffff));
            Assert.True(MainWindow.TryPreviewWheel(wParam, lParam, bounds, out var point, out var delta));
            Assert.Equal(new Point(-1234, -470), point);
            Assert.Equal(rawDelta, delta);
            Assert.Equal(direction, EffectRenderer.WheelDirection(vertical, delta));
            Assert.False(MainWindow.TryPreviewWheel(IntPtr.Zero, lParam, bounds, out _, out _));
            Assert.False(MainWindow.TryPreviewWheel(wParam, IntPtr.Zero, bounds, out _, out _));
            Assert.False(MainWindow.TryPreviewWheel(wParam, lParam, Rectangle.Empty, out _, out _));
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
        public void InputWakesAnIdleRendererWithoutQueuingDuplicateOrStaleFrames()
        {
            var schedule = new FrameSchedule { Period = .01 };
            Assert.False(schedule.TryBegin(1, out _));
            Assert.True(schedule.Request(1));
            Assert.True(schedule.TryBegin(1, out var start));
            schedule.Finish(start, 1.002, 1.1, animating: false, pressed: false);
            Assert.Equal(1.1, schedule.Due);
            Assert.True(schedule.Request(1.003));
            Assert.Equal(1.01, schedule.Due, 8);
            Assert.False(schedule.Request(1.004));
            Assert.False(schedule.TryBegin(1.005, out _));
            Assert.True(schedule.TryBegin(1.01, out start));
            schedule.Finish(start, 1.012, double.PositiveInfinity, animating: false, pressed: false);
            Assert.Equal(0, schedule.Due);
        }

        [Fact]
        public void HeldButtonsKeepTheirCheckButLateAnimationsSkipMissedFrames()
        {
            var schedule = new FrameSchedule { Period = .01 };
            schedule.Finish(1, 1.002, 1.004, animating: false, pressed: true);
            Assert.Equal(1.004, schedule.Due);
            schedule.Finish(1, 1.002, 1.1, animating: false, pressed: true);
            Assert.Equal(1.01, schedule.Due, 8);
            schedule.Finish(1, 1.034, 1.004, animating: true, pressed: true);
            Assert.Equal(1.04, schedule.Due, 8);
        }

        [Fact]
        public void FrameScheduleAvoidsIntegerMillisecondDriftAndSkipsMissedTicks()
        {
            var deadline = 10.0;
            for (int i = 0; i < 120; i++)
                deadline = FrameSchedule.NextDeadline(deadline, 1.0 / 120, deadline + .001);
            Assert.Equal(11, deadline, 8);
            var afterGap = FrameSchedule.NextDeadline(deadline, 1.0 / 120, 11.099);
            Assert.InRange(afterGap, 11.099, 11.1074);
        }
    }
}
