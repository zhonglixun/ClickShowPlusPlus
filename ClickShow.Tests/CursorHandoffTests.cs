using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    // Model the OS and the other process. No test changes desktop cursor visibility.
    public sealed class CursorHandoffTests : IDisposable
    {
        private readonly ManualResetEvent _armed = new(false);
        private readonly AutoResetEvent _pulse = new(false);
        private readonly ManualResetEvent _ready = new(true);
        private readonly ManualResetEvent _stop = new(false);

        private CursorHandoff Create(Func<bool, bool> show) =>
            new(_armed, _pulse, _ready, _stop, show);

        [Fact]
        public void TimedOutGuardCannotLeaveALateHideUnbalanced()
        {
            bool visible = true;
            var cursor = Create(show =>
            {
                if (!show)
                {
                    Assert.True(_armed.WaitOne(0));
                    // Renderer suspended between arming and hiding. The other
                    // process has already shown the pointer and cleared armed.
                    _ready.Reset();
                    _armed.Reset();
                    _ready.Set();
                }
                visible = show;
                return true;
            });
            Assert.False(cursor.Commit(100));
            Assert.True(visible);
            Assert.False(cursor.Hidden);
        }

        [Fact]
        public void FailedHideDoesNotChangeVisibilityOwnedByAnotherApplication()
        {
            var calls = new List<bool>();
            var cursor = Create(show => { calls.Add(show); return false; });
            _ready.Reset();
            Assert.False(cursor.Commit(0));
            Assert.Empty(calls);
            _ready.Set();
            Assert.False(cursor.Commit(10));
            Assert.True(cursor.Restore());
            Assert.False(_armed.WaitOne(0));
            Assert.Equal(new[] { false }, calls);
        }

        [Fact]
        public void AGuardTimeoutDoesNotImmediatelyRehideThePointer()
        {
            var changes = new List<bool>();
            var cursor = Create(show => { changes.Add(show); return true; });
            Assert.True(cursor.Commit(0));
            Assert.True(cursor.Commit(50));
            _armed.Reset();
            Assert.False(cursor.Commit(500));
            Assert.Equal(new[] { false, true }, changes);
            Assert.True(cursor.Restore());
            Assert.Equal(2, changes.Count);
        }

        [Fact]
        public void RestoreFailureKeepsRecoveryArmedUntilSuccessAndRetiresTheLease()
        {
            int attempts = 0;
            var cursor = Create(show => !show || ++attempts == 3);
            Assert.True(cursor.Commit(0));
            Assert.False(cursor.Restore());
            Assert.True(_armed.WaitOne(0));
            Assert.True(_stop.WaitOne(0));
            Assert.False(_ready.WaitOne(0));
            Assert.True(cursor.Hidden);
            Assert.False(cursor.Restore());
            Assert.True(cursor.Restore());
            Assert.False(_armed.WaitOne(0));
            _ready.Set();
            Assert.False(cursor.Commit(300));
            Assert.False(cursor.Hidden);
        }

        [Fact]
        public void RepeatedGesturesAndDuplicateRestoresAreBalanced()
        {
            int outstanding = 0;
            var cursor = Create(show =>
            {
                outstanding += show ? -1 : 1;
                Assert.InRange(outstanding, 0, 1);
                return true;
            });
            for (int i = 0; i < 500; i++)
            {
                Assert.True(cursor.Commit(i * 100));
                Assert.True(cursor.Commit(i * 100 + 10));
                Assert.True(cursor.Restore());
                Assert.True(cursor.Restore());
                Assert.Equal(0, outstanding);
            }
        }

        [Theory]
        [InlineData(30, .08)]
        [InlineData(60, .18)]
        [InlineData(120, .40)]
        [InlineData(180, .18)]
        [InlineData(240, .40)]
        public void StopsBeforeTheTailIsGoneAndCannotAcquireOnStaleInput(int fps, double fade)
        {
            Assert.True(TrailOverlay.CanMorph(0, fade, false));
            Assert.False(TrailOverlay.CanMorph(.045, fade, false));
            double age = 0;
            while (age < fade && TrailOverlay.CanMorph(age, fade, true)) age += 1d / fps;
            Assert.True(age < fade);
            Assert.True(age <= .134 + 1d / fps);
            Assert.False(TrailOverlay.CanMorph(age, fade, false));
        }

        [Fact]
        public void SuccessfulPresentOfAnEmptyOrClippedHeadCannotHideThePointer()
        {
            var b = new Rectangle(-1280, 10, 32, 16);
            var tip = new Point(-1260, 18);
            var buf = new byte[32 * 16 * 4];
            Assert.False(TrailOverlay.HasVisibleHead(buf, b, tip, 10));
            Array.Fill(buf, (byte)90);
            Assert.False(TrailOverlay.HasVisibleHead(buf, b, tip, 10));
            Array.Fill(buf, (byte)255);
            Assert.False(TrailOverlay.HasVisibleHead(buf, b, new Point(-1300, 18), 10));
            Assert.True(TrailOverlay.HasVisibleHead(buf, b, tip, 10));
        }

        public void Dispose()
        {
            _armed.Dispose();
            _pulse.Dispose();
            _ready.Dispose();
            _stop.Dispose();
        }
    }
}
