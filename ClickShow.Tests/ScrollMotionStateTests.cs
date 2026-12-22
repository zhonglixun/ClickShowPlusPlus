using System;
using ClickShow;
using ClickShow.Settings;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class ScrollMotionStateTests
    {
        [Theory]
        [InlineData(ScrollFeedbackStyle.Push)]
        [InlineData(ScrollFeedbackStyle.DoubleArc)]
        public void PreviewGestureSettlesAtTheSameDistanceInBothStyles(ScrollFeedbackStyle style)
        {
            var motion = new ScrollMotionState { PlaybackRate = .55 };
            motion.Begin(ScrollDirection.Up, 18);
            motion.AddImpulse(120);
            var start = motion.Shape(style, 24);
            for (int i = 0; i < 6; i++) motion.Advance(.04);
            var peak = motion.Shape(style, 24);
            Assert.True(peak.Main.Width > start.Main.Width);
            // Playback is slowed to 0.55x: 240 ms is only 132 ms of motion.
            Assert.Equal(216 * .107 * (1 - Math.Exp(-.132 / .107)), motion.Offset, 6);
            Assert.Equal(style == ScrollFeedbackStyle.DoubleArc, peak.EchoOpacity > 0);
            for (int i = 0; i < 2; i++) motion.Advance(.04);
            Assert.Equal(18, motion.Offset);
            for (int i = 0; i < 6; i++) motion.Advance(.04);
            var rest = motion.Shape(style, 24);
            Assert.True(rest.Main.Height < peak.Main.Height);
            Assert.Equal(0, rest.EchoOpacity);
            Assert.Equal(18, motion.Offset);
        }

        [Fact]
        public void ReversalHandsOverBetweenSidesWithoutABlankFrame()
        {
            Assert.Equal((0d, 1d), ScrollFeedbackOverlay.Turn(0));
            Assert.Equal((1d, 0d), ScrollFeedbackOverlay.Turn(.082));
            var previous = ScrollFeedbackOverlay.Turn(0);
            for (int i = 1; i <= 90; i++)
            {
                var next = ScrollFeedbackOverlay.Turn(i / 1000d);
                Assert.True(next.In >= previous.In && next.Out <= previous.Out);
                Assert.True(next.In + next.Out >= .999);
                previous = next;
            }
        }

        [Theory]
        [InlineData(ScrollDirection.Up, 20, 14, 100, 23)]
        [InlineData(ScrollDirection.Down, 20, 26, 100, 137)]
        [InlineData(ScrollDirection.Left, 14, 20, 43, 80)]
        [InlineData(ScrollDirection.Right, 26, 20, 157, 80)]
        public void CurvedTipStaysOnTheConfiguredTrack(
            ScrollDirection direction, int tipX, int tipY, int expectedX, int expectedY)
        {
            var (left, top) = ScrollFeedbackOverlay.GetOrigin(100, 80, 1.5, direction, 28, 10);
            Assert.Equal(expectedX, left + tipX * 1.5);
            Assert.Equal(expectedY, top + tipY * 1.5);
            var glyph = new ScrollGlyphRenderer();
            foreach (var style in Enum.GetValues<ScrollFeedbackStyle>())
            {
                glyph.Render(ScrollShape.Create(style, 38, .13, .05, .7, .5), direction, -1, 1.5, true);
                Assert.Equal(255, glyph.Pixels[((int)(tipY * 1.5) * 60 + (int)(tipX * 1.5)) * 4 + 3]);
            }
        }

        [Fact]
        public void BothStylesKeepShortTracksClearOfThePointer()
        {
            foreach (var style in Enum.GetValues<ScrollFeedbackStyle>())
            for (int d = 8; d <= 66; d++)
            for (int i = 0; i < 44; i++)
            {
                var s = ScrollShape.Create(style, d, i * .008, i * .008, .65, .44);
                Assert.True(s.Main.Height + s.Main.Thickness <= d);
                Assert.True(s.Gap + s.Echo.Height + s.Echo.Thickness <= d);
            }
        }

        [Fact]
        public void RepeatedInput_DoesNotResetTheFrameClockOrAdvanceTwice()
        {
            var state = new ScrollMotionState();
            state.AddImpulse(ScrollDirection.Up, 120, 18, 1);
            state.AddImpulse(ScrollDirection.Up, 120, 18, 1.01);
            Assert.Equal(0, state.Offset);

            Assert.True(state.AdvanceTo(1.01));
            var offset = state.Offset;
            Assert.True(offset > 2);
            Assert.True(state.AdvanceTo(1.01));
            Assert.Equal(offset, state.Offset);
        }

        [Fact]
        public void Reversal_StartsAtRestAndUsesTheNewTravelLimit()
        {
            var state = new ScrollMotionState();
            state.AddImpulse(ScrollDirection.Left, -480, 14, 0);
            Assert.True(state.AdvanceTo(0.04));
            Assert.True(state.Offset > 0);

            state.AddImpulse(ScrollDirection.Right, 120, 18, 0.05);
            Assert.Equal(ScrollDirection.Right, state.Direction);
            Assert.Equal(18, state.MaximumOffset);
            Assert.True(state.AdvanceTo(0.05));
            Assert.Equal(0, state.Offset);
            Assert.True(state.AdvanceTo(0.06));
            Assert.InRange(state.Offset, 2.05, 2.07);
        }

        [Fact]
        public void Deadline_UsesLastImpulseAndRealTimeDespiteClampedSteps()
        {
            var state = new ScrollMotionState();
            state.AddImpulse(ScrollDirection.Down, -120, 18, 0);
            state.AddImpulse(ScrollDirection.Down, -120, 18, 0.25);
            Assert.True(state.AdvanceTo(0.91));
            Assert.True(state.AdvanceTo(1.149));
            Assert.False(state.AdvanceTo(1.15));
            Assert.False(state.IsActive);
            Assert.Equal(0, state.Offset);

            state.AddImpulse(ScrollDirection.Down, -120, 18, 2);
            Assert.True(state.AdvanceTo(2));
            Assert.Equal(0, state.Offset);
        }

        [Fact]
        public void NewInputAfterStall_DiscardsExpiredMotionEvenWithoutAnInterveningFrame()
        {
            var state = new ScrollMotionState();
            state.AddImpulse(ScrollDirection.Up, 120, 18, 0);
            Assert.True(state.AdvanceTo(0.03));
            state.AddImpulse(ScrollDirection.Up, 120, 18, 1);
            Assert.True(state.AdvanceTo(1));
            Assert.Equal(0, state.Offset);
        }

        [Fact]
        public void Preview_RelativeClockRespectsPlaybackRateAndEndsWhenInvisible()
        {
            var state = new ScrollMotionState { PlaybackRate = 0.55 };
            state.Begin(ScrollDirection.Up, 18);
            state.AddImpulse(480);
            for (var i = 0; i < 10; i++)
            {
                state.Advance(0.04);
            }

            Assert.True(state.IsActive);
            for (var i = 0; i < 8; i++)
            {
                state.Advance(0.04);
            }

            Assert.False(state.IsActive);
            Assert.Equal(0, state.Opacity);
        }

        [Fact]
        public void StopBeforeFirstFrame_CancelsPendingInputAndCanBeRepeated()
        {
            using var overlay = new ScrollFeedbackOverlay();
            overlay.AddImpulse(-1, ScrollDirection.Left, -120, 14, 28, 1);
            overlay.Stop();
            overlay.Stop();
            Assert.False(overlay.RenderFrame(100, 100, 1.01));

            overlay.AddImpulse(-1, ScrollDirection.Right, 120, 18, 28, 2);
            Assert.False(overlay.RenderFrame(100, 100, 3));
        }

        [Theory]
        [InlineData(ScrollDirection.Up, -130, 17, 0, -15)]
        [InlineData(ScrollDirection.Down, -130, 83, 0, 15)]
        [InlineData(ScrollDirection.Left, -163, 50, -15, 0)]
        [InlineData(ScrollDirection.Right, -97, 50, 15, 0)]
        public void ArrowOrigin_FollowsCursorAndMovesAlongItsOwnAxis(
            ScrollDirection direction, int left, int top, int dx, int dy)
        {
            var start = ScrollFeedbackOverlay.GetOrigin(-100, 80, 1.5, direction, 28, 0);
            var moved = ScrollFeedbackOverlay.GetOrigin(-97, 78, 1.5, direction, 28, 10);
            Assert.Equal((left, top), start);
            Assert.Equal((left + 3 + dx, top - 2 + dy), moved);
        }

        [Fact]
        public void Impulse_MovesOnlyInDirectionAndClampsAtTravelDistance()
        {
            var state = new ScrollMotionState();
            state.Begin(ScrollDirection.Down, 18);
            state.AddImpulse(-120);

            for (var i = 0; i < 30; i++)
            {
                state.Advance(1.0 / 120.0);
            }

            Assert.True(state.IsActive);
            Assert.Equal(ScrollDirection.Down, state.Direction);
            Assert.InRange(state.Offset, 0, 18.0001);
            Assert.True(state.Offset > 0);
        }

        [Fact]
        public void Motion_FadesToIdleWithoutUnboundedLifetime()
        {
            var state = new ScrollMotionState();
            state.Begin(ScrollDirection.Up, 18);
            state.AddImpulse(120);

            for (var i = 0; i < 180; i++)
            {
                state.Advance(1.0 / 60.0);
            }

            Assert.False(state.IsActive);
            Assert.Equal(0, state.Opacity);
            Assert.Equal(0, state.Offset);
        }

        [Fact]
        public void LargeFrameGaps_AreClampedForVisualStability()
        {
            var normal = new ScrollMotionState();
            var stalled = new ScrollMotionState();
            normal.Begin(ScrollDirection.Down, 18);
            stalled.Begin(ScrollDirection.Down, 18);
            normal.AddImpulse(-120);
            stalled.AddImpulse(-120);

            for (var i = 0; i < 30; i++)
            {
                normal.Advance(1.0 / 60.0);
                stalled.Advance(2.0);
            }

            Assert.InRange(stalled.Offset, 0, 18.0001);
            Assert.True(float.IsFinite((float)stalled.Offset));
        }
    }
}
