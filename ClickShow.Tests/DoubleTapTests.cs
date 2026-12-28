using System;
using System.Drawing;
using System.Windows.Forms;
using ClickShow.Entities;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class DoubleTapTests
    {
        private static readonly Point Origin = new(-1200, -340);
        private static readonly IntPtr Window = new(42);
        private static double Interval => SystemInformation.DoubleClickTime / 1000d;
        private static double Step => Math.Min(.02, Interval / 8);

        private static DoubleTap FirstTap()
        {
            var taps = new DoubleTap();
            Assert.False(taps.Press(MouseButtons.Left, Origin, Window, 0));
            taps.Release(MouseButtons.Left, Origin, Step);
            return taps;
        }

        [Theory]
        [InlineData(MouseButtons.Left)]
        [InlineData(MouseButtons.Middle)]
        [InlineData(MouseButtons.Right)]
        [InlineData(MouseButtons.XButton1)]
        [InlineData(MouseButtons.XButton2)]
        public void SecondDownRecognizesThePairImmediatelyAndConsumesIt(MouseButtons key)
        {
            var taps = new DoubleTap();
            double step = Step;
            for (int i = 0; i < 4; i++)
            {
                Assert.Equal(i % 2 == 1, taps.Press(key, Origin, Window, i * 2 * step));
                taps.Release(key, Origin, (i * 2 + 1) * step);
            }
        }

        [Fact]
        public void WindowsLimitIsMeasuredBetweenDownsNotFromRelease()
        {
            Assert.True(FirstTap().Press(MouseButtons.Left, Origin, Window, Interval));
            Assert.False(FirstTap().Press(MouseButtons.Left, Origin, Window, Interval + Step / 2));
            Assert.False(FirstTap().Press(MouseButtons.Left, Origin, Window, Step / 2));
        }

        [Fact]
        public void BothAxesUseTheCenteredWindowsRectangleInScreenPixels()
        {
            var size = SystemInformation.DoubleClickSize;
            var corner = new Point(Origin.X - size.Width / 2, Origin.Y - size.Height / 2);
            Assert.True(FirstTap().Press(MouseButtons.Left, corner, Window, Step * 2));
            Assert.False(FirstTap().Press(MouseButtons.Left, new Point(corner.X - 1, Origin.Y), Window, Step * 2));
            Assert.False(FirstTap().Press(MouseButtons.Left, new Point(Origin.X, corner.Y - 1), Window, Step * 2));
        }

        [Fact]
        public void HoldDragAndCancelledRoundTripCannotSeedTheNextClick()
        {
            var taps = new DoubleTap();
            var drag = SystemInformation.DragSize;
            Assert.False(taps.Press(MouseButtons.Left, Origin, Window, 0));
            taps.Release(MouseButtons.Left, Origin + drag, Step);
            Assert.False(taps.Press(MouseButtons.Left, Origin, Window, Step * 2));
            taps.Clear();
            taps.Release(MouseButtons.Left, Origin, Step * 3);
            Assert.False(taps.Press(MouseButtons.Left, Origin, Window, Step * 4));

            taps.Clear();
            Assert.False(taps.Press(MouseButtons.Left, Origin, Window, 0));
            taps.Release(MouseButtons.Left, Origin, MouseButtonState.HoldSeconds);
            Assert.False(taps.Press(MouseButtons.Left, Origin, Window, MouseButtonState.HoldSeconds + Step));
        }

        [Fact]
        public void RequiresMatchingReleaseButtonAndKnownForeground()
        {
            Assert.False(FirstTap().Press(MouseButtons.Right, Origin, Window, Step * 2));
            Assert.False(FirstTap().Press(MouseButtons.Left, Origin, new IntPtr(43), Step * 2));
            var taps = new DoubleTap();
            Assert.False(taps.Press(MouseButtons.Left, Origin, IntPtr.Zero, 0));
            taps.Release(MouseButtons.Left, Origin, Step);
            Assert.False(taps.Press(MouseButtons.Left, Origin, IntPtr.Zero, Step * 2));
            Assert.False(taps.Press(MouseButtons.Left, Origin, Window, Step * 3));
            Assert.False(taps.Press(MouseButtons.Left, Origin, Window, Step * 4));
            taps.Release(MouseButtons.Right, Origin, Step * 5);
            Assert.False(taps.Press(MouseButtons.Left, Origin, Window, Step * 6));
        }
    }
}
