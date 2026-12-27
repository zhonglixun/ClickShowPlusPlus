using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ClickShow.Settings;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class TrailMotionTests
    {
        private readonly TrailVertex[] _path = new TrailVertex[192];

        [Theory]
        [InlineData(1)]
        [InlineData(1.5)]
        [InlineData(2)]
        public void SpeedIsLogicalAndSmallMovementsAreQuiet(double dpi)
        {
            var motion = new TrailMotion();
            for (int i = 0; i < 20; i++)
                motion.Push(new Point((int)(i * 4 * dpi), 4), .01 * i, dpi, 1000, .18);
            Assert.False(motion.Active);
            for (int i = 0; i <= 10; i++)
                motion.Push(new Point((int)((76 + i * 20) * dpi), 4), .20 + .01 * i, dpi, 1000, .18);
            int count = motion.Sample(_path, .301, dpi, 110, .18, out var alpha);
            Assert.True(count >= 2);
            Assert.True(alpha > .5);
            Assert.Equal(276 * dpi, _path[0].X, 3);
            Assert.Equal(1f, _path[count - 1].Fraction, 4);
            // 110 is a reference length, not a ceiling. At 2000 DIP/s it
            // stretches towards 135 DIP; the approach still takes time.
            Assert.InRange((_path[0].X - _path[count - 1].X) / dpi, 120, 136);
        }

        [Theory]
        [InlineData(1000, 142)]
        [InlineData(1250, 160)]
        [InlineData(1500, 175)]
        [InlineData(2000, 197)]
        [InlineData(3000, 224)]
        [InlineData(6000, 224)]
        public void LengthRespondsToSpeedWithBoundedHeadroom(int speed, int expected)
        {
            var motion = new TrailMotion();
            for (int ms = 0; ms <= 300; ms += 4)
                motion.Push(new Point(speed * ms / 1000, 0), ms / 1000d, 1, 1000, .18);
            int count = motion.Sample(_path, .30, 1, 160, .18, out _);
            Assert.True(count > 2);
            Assert.InRange(_path[0].X - _path[count - 1].X, expected - 1f, expected + 1f);
        }

        [Theory]
        [InlineData(30)]
        [InlineData(60)]
        [InlineData(125)]
        [InlineData(500)]
        public void ConsecutiveFastPacketsDoNotCountAsRepeatedRestarts(int pollingHz)
        {
            var motion = new TrailMotion();
            for (int i = 0; i <= pollingHz; i++)
                motion.Push(new Point(1500 * i / pollingHz, 0), i / (double)pollingHz, 1, 1000, .08);
            int n = motion.Sample(_path, 1, 1, 160, .08, out var alpha);
            Assert.True(n > 2);
            Assert.InRange(_path[0].X - _path[n - 1].X, 174f, 175f);
            Assert.Equal(1f, alpha);
        }

        [Fact]
        public void RapidReturnKeepsMovingEvenWithZeroNetDisplacement()
        {
            var motion = new TrailMotion();
            for (int ms = 0; ms <= 64; ms += 2)
            {
                motion.Push(new Point(-2 * Math.Abs(ms - 40), 0), ms / 1000d, 1, 1000, .18);
                if (ms >= 40) Assert.Equal(ms / 1000d, motion.LastFast, 6);
            }
        }

        [Fact]
        public void HighPollingRateTremorCannotStartOrSustainATrail()
        {
            var cold = new TrailMotion();
            var active = FastMotion();
            for (int i = 1; i <= 350; i++)
            {
                var point = new Point(i % 2 == 0 ? 102 : 98, 0);
                double now = .05 + i * .001;
                cold.Push(point, now, 1, 300, .18);
                active.Push(point, now, 1, 1000, .18);
                Assert.False(cold.Active);
            }
            Assert.False(active.Active);
            Assert.Equal(0, active.Sample(_path, .4, 1, 160, .18, out _));
        }

        [Fact]
        public void ResumingAnAlmostFadedStrokeDoesNotFlashAtFullBrightness()
        {
            var motion = FastMotion();
            motion.Sample(_path, .18, 1, 160, .18, out var faded);
            motion.Push(new Point(110, 0), .181, 1, 1000, .18);
            motion.Push(new Point(122, 0), .187, 1, 1000, .18);
            Assert.True(motion.Sample(_path, .187, 1, 160, .18, out var fresh) >= 2);
            Assert.InRange(fresh, faded, faded + .2f);
            Assert.Equal(0, motion.Sample(_path, .368, 1, 160, .18, out _));
        }

        [Fact]
        public void SustainedMotionAboveThresholdHasAPresentAndVisibleTail()
        {
            var motion = new TrailMotion();
            var profile = new AppearanceSetting { EnableTrail = true };
            var style = new EffectStyle(profile).Trail;
            for (int i = 0; i <= 50; i++)
                motion.Push(new Point(5 * i, 40), i * .004, 1, style.Speed, style.FadeMs / 1000d);
            int count = motion.Sample(_path, .201, 1, style.Length, style.FadeMs / 1000d, out float alpha);
            Assert.True(count > 2);
            Assert.InRange(_path[0].X - _path[count - 1].X, 159f, 160f);
            var pose = new CometMotion();
            CometPose frame = default;
            for (int i = 0; i < 12; i++)
                frame = pose.Advance(_path.AsSpan(0, count), i / 120d, .002, motion.Energy, .18);
            Assert.True(frame.Morph > .96f);
            Assert.True(frame.Ribbon * alpha > .96f);

            var cursor = new TrailCursorInfo(true, false, 12, 3, 8, null, true);
            var surface = new TrailSurface();
            surface.Draw(_path.AsSpan(0, count), TrailInk.Resolve(style, cursor, 1), 0, 0,
                new Rectangle(0, 0, 300, 90));
            int k = (surface.Bounds.Width * (40 - surface.Bounds.Top) + 122 - surface.Bounds.Left) * 4;
            // 80% down the tail it must still contrast with white AND dark backgrounds.
            Assert.True(surface.Pixels[k] > 55);
            Assert.True(surface.Pixels[k + 3] - surface.Pixels[k + 2] > 65);
        }

        [Fact]
        public void TemporaryHandDoesNotOverrideTheUsersSmartArrowInk()
        {
            var arrow = new TrailCursorInfo(true, false, 12, 3, 8, null, true);
            var link = new TrailCursorInfo(true, false, 30, 9, 17, unchecked((int)0xff119923), false);
            var auto = new EffectStyle(new AppearanceSetting()).Trail;
            Assert.Equal(TrailInk.Resolve(auto, arrow, 1), TrailInk.Resolve(auto, link, 1, arrow));
            var custom = auto with { Automatic = false, Argb = 0x70ff4411 };
            Assert.Equal(custom.Argb, TrailInk.Resolve(custom, link, 1, arrow).Edge);
        }

        [Fact]
        public void ShortFlickDoesNotAverageInThePrecedingPause()
        {
            var motion = new TrailMotion();
            motion.Push(new Point(0, 0), 0, 1, 1000, .18);
            motion.Push(new Point(1, 0), .030, 1, 1000, .18);
            for (int i = 1; i <= 4; i++)
                motion.Push(new Point(1 + 8 * i, 0), .030 + .004 * i, 1, 1000, .18);
            Assert.True(motion.Active);
            Assert.True(motion.Sample(_path, .046, 1, 110, .18, out _) > 1);
        }

        [Fact]
        public void ActiveAreaFollowsDirectionWithoutThrowingAwayCapacity()
        {
            var surface = new TrailSurface();
            var ink = new TrailInk(0xffffff, -1, 16);
            var clip = new Rectangle(-100, -100, 900, 900);
            var path = new[] { new TrailVertex(0, 0, 0), new TrailVertex(480, 0, 1) };
            surface.Draw(path, ink, 0, 0, clip);
            var pixels = surface.Pixels;
            Assert.True(surface.Bounds.Height < 60);
            path[1] = new TrailVertex(0, 480, 1);
            surface.Draw(path, ink, 0, 0, clip);
            Assert.True(surface.Bounds.Width < 60);
            Assert.Same(pixels, surface.Pixels);
        }

        [Fact]
        public void StoppingOrMovingSlowlyCannotHoldATailOpen()
        {
            var motion = FastMotion();
            motion.Sample(_path, .050, 1, 110, .18, out var peak);
            motion.Sample(_path, .150, 1, 110, .18, out var dim);
            Assert.True(peak > dim && dim > 0);
            for (int i = 1; i <= 40; i++)
                motion.Push(new Point(100 + i, 0), .05 + i * .01, 1, 1000, .18);
            Assert.Equal(0, motion.Sample(_path, .451, 1, 110, .18, out _));
            Assert.False(motion.Active);
        }

        [Fact]
        public void CursorWarpAndLostContextStartANewStroke()
        {
            var motion = FastMotion();
            Assert.True(motion.Active);
            motion.Push(new Point(-1900, 530), .059, 1, 1000, .18);
            Assert.False(motion.Active);
            motion.Push(new Point(-1870, 530), .069, 1, 1000, .18);
            Assert.True(motion.Active);
            motion.Clear();
            Assert.Equal(0, motion.Sample(_path, .07, 1, 110, .18, out _));
        }

        [Fact]
        public void FastTurnTracksTheActualPathAndRemainsClipped()
        {
            var motion = FastMotion();
            motion.Push(new Point(100, 20), .06, 1, 1000, .18);
            motion.Push(new Point(100, 40), .07, 1, 1000, .18);
            int count = motion.Sample(_path, .071, 1, 110, .18, out _);
            Assert.True(count > 3);
            Assert.Equal(100, _path[0].X);
            Assert.Equal(40, _path[0].Y);
            var surface = new TrailSurface();
            var clip = new Rectangle(50, 0, 100, 80);
            var ink = new TrailInk(0x1166ee, unchecked((int)0x801166ee), 9);
            surface.Draw(_path.AsSpan(0, count), ink, 0, 0, clip);
            var buffer = surface.Pixels;
            int lit = 0;
            for (int i = 0; i < surface.Bounds.Width * surface.Bounds.Height * 4; i += 4)
            {
                int alpha = buffer[i + 3];
                for (int c = 0; c < 3; c++) Assert.InRange((int)buffer[i + c], 0, alpha);
                if (alpha == 0) continue;
                lit++;
                Assert.InRange(alpha, 1, 128);
                var b = surface.Bounds;
                Assert.True(clip.Contains(b.Left + i / 4 % b.Width, b.Top + i / 4 / b.Width));
            }
            Assert.True(lit > 50);
            surface.Draw(_path.AsSpan(0, count), ink with { Edge = 0 }, 0, 0, clip);
            Assert.Same(buffer, surface.Pixels);
            Assert.True(buffer.All(b => b == 0));
        }

        [Fact]
        public void MailboxKeepsNewestSampleAndDoesNotReplay()
        {
            var samples = new TrailSamples();
            for (int i = 0; i < 1000; i++) samples.Add(new Point(i, -i), i * .0002);
            Span<TrailSample> points = stackalloc TrailSample[TrailSamples.Capacity];
            int count = samples.Take(points);
            Assert.InRange(count, 2, points.Length);
            Assert.Equal(999, points[count - 1].Point.X);
            Assert.Equal(0, samples.Take(points));
        }

        [Fact]
        public void AutoUsesCursorBodyAndExplicitModesPreserveUserAlpha()
        {
            var source = new AppearanceSetting { EnableTrail = true };
            var cursor = new TrailCursorInfo(true, false, 14, 4, 6, null, true);
            var auto = new EffectStyle(source).Trail;
            Assert.Equal(0xffffff, TrailInk.Resolve(auto, cursor, 1).Core);
            Assert.Equal(unchecked((int)0xff333333), TrailInk.Resolve(auto, cursor, 1).Edge);
            int pink = unchecked((int)0xffcb4477);
            var coloured = cursor with { DominantArgb = pink };
            Assert.Equal(pink & 0xffffff, TrailInk.Resolve(auto, coloured, 1).Core);
            source.TrailColorMode = "Accent";
            Assert.Equal(-1, auto.Argb);
            Assert.Equal(unchecked((int)0xff3b82f6), TrailInk.Resolve(new EffectStyle(source).Trail, coloured, 1).Edge);
            source.TrailColorMode = "Right";
            source.MouseButtonSettings[MouseButtons.Right].Color = "#251122AA";
            source.MouseButtonSettings[MouseButtons.Right].IsEnabled = false;
            Assert.Equal(0x251122aa, new EffectStyle(source).Trail.Argb);
            source.TrailColorMode = "Custom";
            source.TrailColor = "#50EE0088";
            Assert.Equal(0x50ee0088, new EffectStyle(source).Trail.Argb);
        }

        private static TrailMotion FastMotion()
        {
            var motion = new TrailMotion();
            for (int i = 0; i <= 5; i++) motion.Push(new Point(20 * i, 0), i * .01, 1, 1000, .18);
            return motion;
        }
    }
}
