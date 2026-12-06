using System;
using ClickShow;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class ScrollMotionStateTests
    {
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
