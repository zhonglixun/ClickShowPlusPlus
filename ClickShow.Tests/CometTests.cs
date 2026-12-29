using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class CometTests
    {
        private static readonly TrailVertex[] Path = { new(100, 100, 0), new(70, 103, .38f), new(35, 90, 1) };
        private static readonly Rectangle Clip = new(0, 0, 200, 200);

        private static TrailCursorInfo CustomMouse()
        {
            var pixels = new uint[24 * 32];
            for (int y = 3; y <= 20; y++)
            for (int x = 4; x <= 4 + (y - 3) / 2; x++)
                pixels[y * 24 + x] = x == 4 ? 0xff193344u : 0xfffc4f8au;
            pixels[3 * 24 + 5] = 0x60452b1fu;
            return new TrailCursorInfo(true, false, 10, 2, 10, unchecked((int)0xfffc4f8a), true)
            {
                Image = new CursorImage(24, 32, 4, 3, pixels)
            };
        }

        private static uint Read(TrailSurface surface, int x, int y)
        {
            var b = surface.Bounds;
            if (!b.Contains(x,y)) return 0;
            return MemoryMarshal.Cast<byte, uint>(surface.Pixels.AsSpan())[(y - b.Y) * b.Width + x - b.X];
        }

        [Fact]
        public void AutomaticWhiteAndBlackTrailsStayAchromaticThroughTheEntireMorph()
        {
            var surface = new TrailSurface();
            foreach (bool light in new[] { true, false })
            {
                var image = new uint[16 * 16];
                for (int y = 2; y <= 13; y++)
                for (int x = 2; x <= 13; x++)
                    image[y * 16 + x] = light ? 0xffffffff : 0xff000000;
                var cursor = new TrailCursorInfo(true, false, 12, 6, 6, null, light)
                {
                    Image = new CursorImage(16, 16, 2, 2, image)
                };
                var style = new EffectStyle(new Settings.AppearanceSetting { EnableTrail = true }).Trail;
                var ink = TrailInk.Resolve(style, cursor, 1);
                foreach (var morph in new[] { 0f, .27f, .64f, 1f })
                {
                    surface.DrawComet(Path, ink, cursor, new CometPose(morph, .4f, 0), Clip, 1);
                    int visible = 0;
                    for (int i = 0; i < surface.Bounds.Width * surface.Bounds.Height * 4; i += 4)
                    {
                        var v = surface.Pixels;
                        Assert.Equal(v[i], v[i + 1]);
                        Assert.Equal(v[i], v[i + 2]);
                        Assert.True(v[i] <= v[i + 3]);
                        if (v[i + 3] != 0) visible++;
                    }
                    Assert.True(visible > 10);
                }
                Assert.Equal(light ? 0xffffffffu : 0xff000000u, Read(surface, 100, 100));
            }
        }

        [Fact]
        public void AutomaticShadowIsContinuousAcrossTheRoundedTipAndRibbon()
        {
            var cursor = CustomMouse();
            var ink = new TrailInk(0xffffff, unchecked((int)0xff333333), 10, true);
            // Hold width constant to isolate the join from the tail taper.
            TrailVertex[] straight = { new(100, 100, 0), new(40, 100, 0) };
            var surface = new TrailSurface();
            surface.DrawComet(straight, ink, cursor, new CometPose(1, 0, 0), Clip, 1);
            int transition = 0;
            for (int y = 100; y < 115; y++)
            {
                uint ribbon = Read(surface, 75, y);
                Assert.Equal(ribbon, Read(surface, 96, y));
                Assert.Equal(ribbon, Read(surface, 99, y));
                Assert.Equal(ribbon, Read(surface, 99, 199 - y));
                if ((ribbon >> 24) is > 32 and < 236) transition++;
            }
            Assert.True(transition >= 3);
        }

        [Fact]
        public void ReturningToRestPreservesCustomPixelsAndHotspotAfterRotation()
        {
            var cursor = CustomMouse();
            var surface = new TrailSurface();
            var ink = new TrailInk(0xff0088, unchecked((int)0xff0077ff), 8);
            surface.DrawComet(Path, ink, cursor, new CometPose(1, 2.3f, 1), Clip, 1);
            Assert.True((Read(surface, 100, 100) >> 24) >= 250);
            Assert.Equal(0u, Read(surface, 107, 117));
            surface.DrawComet(Path, ink, cursor, new CometPose(0, 2.3f, 1), Clip, .1f);
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 24; x++)
                Assert.Equal(cursor.Image.Pixels[y * 24 + x], Read(surface, x + 96, y + 97));
            Assert.Equal(0u, Read(surface, 70, 103));
        }

        [Theory]
        [InlineData(30, .08)]
        [InlineData(60, .18)]
        [InlineData(120, .40)]
        public void CometBuildsAndReleasesByTime(int fps, double fade)
        {
            var motion = new CometMotion();
            CometPose pose = default;
            for (int i = 0; i <= fps; i++)
                pose = motion.Advance(Path, i / (double)fps, 0, 1, fade);
            Assert.True(pose.Morph > .99f);
            Assert.Equal(0, pose.Pivot, 4);
            pose = motion.Advance(Path, 1 + fade, fade, 1, fade);
            Assert.Equal(0, pose.Morph);
            Assert.Equal(1, pose.Pivot);
            Assert.Equal(0, pose.Ribbon);
        }

        [Fact]
        public void ReversingMidRecoveryNeitherJumpsNorResets()
        {
            var motion = new CometMotion();
            for (int i = 0; i <= 24; i++) motion.Advance(Path, .01*i, 0, 1, .18);
            var half = motion.Advance(Path, .285, .085, 1, .18);
            var turn = motion.Advance(Path, .293, 0, 1, .18);
            Assert.InRange(half.Morph, .05f, .9f);
            Assert.InRange(turn.Morph, half.Morph, .99f);
        }

        [Fact]
        public void CannotHideOnStaleOrClippedFrame()
        {
            var p = new Point(100, 100);
            Assert.True(TrailOverlay.IsFresh(p, p, 1, .005));
            Assert.False(TrailOverlay.IsFresh(p, p, 1, .041));
            Assert.False(TrailOverlay.IsFresh(p, new Point(180, 100), 1, .005));
            Assert.False(TrailOverlay.CanCover(Clip, new Point(0, 100), CustomMouse(), 10));
            Assert.True(TrailOverlay.CanCover(Clip, p, CustomMouse(), 10));
        }

        // The test waits synchronously; keep the blocking guard off the same worker pool.
        private static Task StartGuard(Action watch) =>
            Task.Factory.StartNew(watch, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

        [Theory]
        [InlineData("exit", true)]
        [InlineData("stop", true)]
        [InlineData("stop", false)]
        public async Task RecoveryOnlyActsOnAnOutstandingHide(string scenario, bool hidden)
        {
            using var exited = new ManualResetEvent(false);
            using var stop = new ManualResetEvent(false);
            using var pulse = new AutoResetEvent(false);
            using var armed = new ManualResetEvent(hidden);
            using var ready = new ManualResetEvent(false);
            int calls = 0;
            var watch = StartGuard(() => CursorLease.WatchVisibility(exited, stop, pulse, armed, ready,
                () => ++calls == 2, 100));
            Assert.True(ready.WaitOne(2000));
            if (scenario == "exit") exited.Set();
            if (scenario == "stop") stop.Set();
            await watch.WaitAsync(TimeSpan.FromSeconds(3));
            Assert.Equal(hidden ? 2 : 0, calls);
            Assert.False(ready.WaitOne(0));
            Assert.False(armed.WaitOne(0));
        }

        [Fact]
        public async Task TimeoutRestoresAndGuardsTheNextGestureWithoutRelaunch()
        {
            using var exited = new ManualResetEvent(false);
            using var stop = new ManualResetEvent(false);
            using var pulse = new AutoResetEvent(false);
            using var armed = new ManualResetEvent(false);
            using var ready = new ManualResetEvent(false);
            using var restored = new AutoResetEvent(false);
            int calls = 0;
            var watch = StartGuard(() => CursorLease.WatchVisibility(exited, stop, pulse, armed, ready,
                () => { calls++; restored.Set(); return true; }, 50));
            try
            {
                Assert.True(ready.WaitOne(2000));
                for (int i = 1; i <= 2; i++)
                {
                    armed.Set();
                    pulse.Set();
                    Assert.True(restored.WaitOne(2000));
                    Assert.True(ready.WaitOne(2000));
                    Assert.False(armed.WaitOne(0));
                    Assert.Equal(i, calls);
                    Assert.False(watch.IsCompleted);
                }
            }
            finally
            {
                stop.Set();
                await watch.WaitAsync(TimeSpan.FromSeconds(3));
            }
            Assert.False(ready.WaitOne(0));
            Assert.Equal(2, calls);
        }
    }
}
