using System;
using System.Windows.Forms;
using ClickShow.MouseHook;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class FocusGestureTests
    {
        [Theory]
        [InlineData(Keys.ControlKey, 0, Keys.LControlKey)]
        [InlineData(Keys.ControlKey, 1, Keys.LControlKey)]
        [InlineData(Keys.ControlKey, 2, Keys.RControlKey)]
        [InlineData(Keys.ControlKey, 3, Keys.RControlKey)]
        [InlineData(Keys.ControlKey, 4, Keys.None)]
        [InlineData(Keys.RControlKey, 0, Keys.RControlKey)]
        [InlineData(Keys.C, 0, Keys.None)]
        public void RawInputKeepsOnlyTheControlSide(Keys key, int flags, Keys expected) =>
            Assert.Equal(expected, RawSideButtonMonitor.ControlKey(key, (ushort)flags));

        private static bool Tap(ControlDoubleTap taps, Keys key, long time, int device = 0)
        {
            Assert.False(taps.Input(key, true, time, keyboard: (IntPtr)device));
            return taps.Input(key, false, time + 15, keyboard: (IntPtr)device);
        }

        [Theory]
        [InlineData(Keys.LControlKey, Keys.RControlKey)]
        [InlineData(Keys.RControlKey, Keys.LControlKey)]
        public void OnlyTwoReleasesOnTheChosenSideAndKeyboardTrigger(Keys selected, Keys other)
        {
            var taps = new ControlDoubleTap(selected);
            Assert.False(Tap(taps, selected, 0));
            Assert.False(Tap(taps, other, 60));
            Assert.False(Tap(taps, selected, 120));
            Assert.False(Tap(taps, selected, 180, 2));
            Assert.True(Tap(taps, selected, 240, 2));
            Assert.False(Tap(taps, selected, 300, 2));
        }

        [Fact]
        public void AHoldRepeatOrExpiredPairDoesNotCountAsTwoTaps()
        {
            const Keys key = Keys.LControlKey;
            var taps = new ControlDoubleTap(key);
            Assert.False(taps.Input(key, true, 0));
            Assert.False(taps.Input(key, true, 280));
            Assert.False(taps.Input(key, false, 301));
            Assert.False(Tap(taps, key, 330));
            int late = 331 + SystemInformation.DoubleClickTime;
            Assert.False(Tap(taps, key, late));
            Assert.True(Tap(taps, key, late + 60));
        }

        [Fact]
        public void ChordsClicksAndCaptureInterruptPendingTaps()
        {
            const Keys key = Keys.RControlKey;
            var taps = new ControlDoubleTap(key);
            Assert.False(Tap(taps, key, 0));
            Assert.False(taps.Input(key, true, 60));
            Assert.False(taps.Input(Keys.None, true, 65)); // Ctrl, then Ctrl+C
            Assert.False(taps.Input(key, false, 80));
            Assert.False(Tap(taps, key, 120));
            Assert.False(taps.Input(key, true, 180, modified: true));
            Assert.False(taps.Input(key, false, 200));
            Assert.False(Tap(taps, key, 240));
            taps.Interrupt();
            Assert.False(Tap(taps, key, 300));
            Assert.True(Tap(taps, key, 360));
        }

        [Theory]
        [InlineData(96, 0)]
        [InlineData(0, -120)]
        [InlineData(-112, 104)]
        public void FourStrokesTriggerOnceThenCoolDown(int dx, int dy)
        {
            var shake = new MouseShake();
            bool Move(int step, int time) => shake.Move(-800 + step % 2 * dx, 600 + step % 2 * dy, 96, time);
            for (int i = 0; i <= 12; i++) Assert.Equal(i == 4, Move(i, i * 80));
            for (int i = 0; i <= 4; i++) Assert.Equal(i == 4, Move(i, 1900 + i * 80));
        }

        [Fact]
        public void StraightTravelJitterSlowMovementAndInterruptedStrokesDoNotTrigger()
        {
            var shake = new MouseShake();
            for (int i = 0; i < 50; i++)
                Assert.False(shake.Move(i * 100, i % 2 * 95, 96, i * 10));
            for (int i = 0; i < 10; i++)
                Assert.False(shake.Move(i % 2 * 160, 0, 96, 1000 + i * 230));
            for (int i = 0; i < 4; i++)
                Assert.False(shake.Move(i % 2 * 100, 0, 96, 4000 + i * 90));
            shake.Interrupt();
            Assert.False(shake.Move(0, 0, 96, 4360));
            for (int i = 1; i <= 3; i++)
                Assert.False(shake.Move(i % 2 * 100, 0, 96, 4360 + i * 70));
            Assert.False(shake.Move(0, 0, 96, 4850));
        }
    }
}
