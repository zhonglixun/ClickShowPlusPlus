using System;
using System.Drawing;
using Xunit;
using ScreenShade = ClickShow.FocusBeacon.ScreenShade;
using Sprite = ClickShow.FocusBeacon.Sprite;

namespace ClickShow.Tests
{
    // Use the real DIB rasterizers, but never present a window or read the desktop.
    public sealed class FocusBeaconTests
    {
        private const int Blue = unchecked((int)0xFF1854CC);
        private static readonly Rectangle Screen = new(-1920, -200, 1920, 1080);
        private static readonly Point Tip = new(-900, 300);

        private static (Sprite Lens, Sprite Shade) Frame(FocusBeacon beacon, double now, bool held,
            double dpi = 1, int argb = Blue)
        {
            Assert.True(beacon.TryFrame(Tip, dpi, argb, now, held, Screen, out var lens, out var shade));
            return (lens, shade);
        }

        private static uint[] Draw(Sprite sprite)
        {
            var pixels = new uint[sprite.Size * sprite.Size];
            Array.Fill(pixels, uint.MaxValue);
            sprite.Draw(pixels);
            return pixels;
        }

        private static double PeakRadius(Sprite sprite)
        {
            var pixels = Draw(sprite);
            // Track the brightest band, not the first opaque pixel in an individual flare.
            var bands = new long[sprite.Size];
            int peak = 0, half = sprite.Size / 2;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i] == 0) continue;
                double x = i % sprite.Size + .5 - half, y = i / sprite.Size + .5 - half;
                int r = (int)Math.Round(Math.Sqrt(x * x + y * y));
                bands[r] += pixels[i] & 255;
                if (bands[r] > bands[peak]) peak = r;
            }
            return peak / sprite.Dpi;
        }

        [Fact]
        public void FullScreenShadeFollowsTheWaveEvenForAShortcutTapAndKeepsTheOriginalLens()
        {
            using var beacon = new FocusBeacon();
            beacon.Trigger(10);
            ScreenShade Mask(double time)
            {
                var frame = Frame(beacon, time, false, argb: unchecked((int)0x406090FF));
                Assert.Equal(0, frame.Shade.Opacity);
                return ScreenShade.FromLens(frame.Lens);
            }
            Assert.Equal(0, Mask(10).Opacity);
            var opening = Mask(10.13);
            Assert.InRange((int)opening.Opacity, 126, 129);
            var held = Mask(10.35);
            Assert.Equal(255, held.Opacity);
            Assert.True(held.Radius < opening.Radius);
            var wave = Mask(10.65);
            Assert.True(wave.Radius > held.Radius);
            Assert.InRange((int)wave.Opacity, 126, 129);
            Assert.False(beacon.TryFrame(Tip, 1, Blue, 10.91, false, Screen, out _, out _));
        }

        [Theory]
        [InlineData(1920, 1080, 1)]
        [InlineData(1440, 2560, 1.5)]
        [InlineData(3840, 2160, 2)]
        public void FullScreenOpeningDrawsTheEyeInWithoutEnlargingTheRing(int width, int height, double dpi)
        {
            using var beacon = new FocusBeacon();
            beacon.Trigger(0, followUntilIdle: true);
            var screen = new Rectangle(-width, -100, width, height);
            var tip = new Point(screen.Right - 1, screen.Bottom - 1);
            double shortSide = Math.Min(width, height);
            double last = double.PositiveInfinity;
            foreach (double t in new[] { 0, .08, .13, .20, .26, .30, .32 })
            {
                Assert.True(beacon.TryFrame(tip, dpi, Blue, t, false, screen, out var lens, out _));
                var mask = ScreenShade.FromLens(lens);
                Assert.Equal(tip, mask.Center);
                double radius = mask.Radius * dpi;
                Assert.True(radius < last);
                if (t == 0) Assert.Equal(shortSide / 2, radius, 2);
                if (t == .13)
                {
                    Assert.InRange((int)mask.Opacity, 126, 129);
                    Assert.InRange(radius / shortSide, .30, .40);
                    Assert.InRange(PeakRadius(lens), 53, 75);
                }
                last = radius;
            }
            Assert.Equal(52 * dpi, last, 2);
        }

        [Fact]
        public void MovingOpeningMatchesTheOriginalFeatherEvenWhenClippedOrShrinkingWithinOnePixel()
        {
            using var beacon = new FocusBeacon();
            beacon.Trigger(0, followUntilIdle: true);
            var bounds = new Rectangle(-813, -70, 813, 471);
            var pixels = new uint[bounds.Width * bounds.Height];
            var previous = default(ScreenShade);
            foreach (var (x, y, t) in new[] { (0, 0, .08), (707, 231, .13), (305, 450, .20),
                (305, 450, .2001), (812, 470, .32), (0, 470, 6.3) })
            {
                var tip = new Point(bounds.Left + x, bounds.Top + y);
                Assert.True(beacon.TryFrame(tip, 1.25, Blue, t, false, bounds, out var lens, out _));
                var mask = ScreenShade.FromLens(lens);
                mask.Paint(pixels, previous);
                float inner = (mask.Radius - 2) * mask.Dpi, outer = (mask.Radius + 18) * mask.Dpi;
                for (int i = 0; i < pixels.Length; i++)
                {
                    float dx = i % bounds.Width + .5f - (mask.Center.X - bounds.Left);
                    float dy = i / bounds.Width + .5f - (mask.Center.Y - bounds.Top);
                    float a = GlowMaterial.Smooth(inner * inner, outer * outer, dx * dx + dy * dy);
                    uint expected = (uint)(255 * a + .5f) << 24;
                    if (pixels[i] != expected) Assert.Fail($"Incorrect shade at pixel {i}, t={t}");
                }
                previous = mask;
            }
        }

        [Theory]
        [InlineData(1)]
        [InlineData(1.25)]
        [InlineData(1.5)]
        [InlineData(4)]
        public void FullScreenShadeCoversEveryEdgeAndRestoresTheOldOpening(double dpi)
        {
            using var beacon = new FocusBeacon();
            beacon.Trigger(0, followUntilIdle: true);
            var bounds = new Rectangle(-1365, -217, 1365, 769);
            int w = bounds.Width, h = bounds.Height;
            var pixels = new uint[w * h + 1];
            pixels[^1] = 42;
            var previous = default(ScreenShade);
            foreach (var (x, y) in new[] { (w / 2, h / 2), (0, 0), (w - 1, 0), (w - 1, h - 1), (0, h - 1), (0, h - 2) })
            {
                var tip = new Point(x + bounds.Left, y + bounds.Top);
                Assert.True(beacon.TryFrame(tip, dpi, Blue, 1, false, bounds, out var lens, out _));
                Assert.True(ScreenShade.CanCover(lens));
                var mask = ScreenShade.FromLens(lens);
                var dirty = mask.Paint(pixels, previous);
                Assert.True(dirty.Contains(x, y));
                Assert.Equal(0u, pixels[y * w + x]);
                Assert.Equal(42u, pixels[^1]);
                Assert.Equal(Rectangle.Empty, mask.Paint(pixels, mask));
                if (previous != default)
                {
                    var fresh = new uint[w * h];
                    mask.Paint(fresh, default);
                    Assert.True(pixels.AsSpan(0, w * h).SequenceEqual(fresh));
                }
                else
                {
                    Assert.Equal(new Rectangle(0, 0, w, h), dirty);
                    for (int i = 0; i < w; i++) Assert.Equal(0xFF000000u, pixels[i] & pixels[(h - 1) * w + i]);
                    for (int i = 0; i < h; i++) Assert.Equal(0xFF000000u, pixels[i * w] & pixels[(i + 1) * w - 1]);
                    int center = y * w + x;
                    Assert.InRange((int)(pixels[center + (int)(60 * dpi)] >> 24), 1, 254);
                }
                previous = mask;
            }
            Assert.Equal(new Rectangle(0, 0, w, h), (previous with { Opacity = 127 }).Paint(pixels, previous));
        }

        [Fact]
        public void OversizedOrMissingScreensNeverAllocateABlackout()
        {
            using var beacon = new FocusBeacon();
            beacon.Trigger(0);
            var lens = Frame(beacon, 1, true).Lens;
            Assert.True(ScreenShade.CanCover(lens with { Clip = new(-7680, 0, 7680, 4320) }));
            Assert.False(ScreenShade.CanCover(lens with { Clip = new(-16384, 0, 16384, 8640) }));
            Assert.False(ScreenShade.CanCover(lens with { Center = new Point(Screen.Right, Screen.Top) }));
        }

        [Fact]
        public void TapBetweenFramesStillGathersWithoutDimmingAndFinishesByItself()
        {
            using var beacon = new FocusBeacon();
            Assert.False(beacon.Active);
            beacon.Trigger(10);
            Assert.True(beacon.Active);
            var opening = Frame(beacon, 10.08, false);
            var focus = Frame(beacon, 10.36, false);
            var tail = Frame(beacon, 10.56, false);
            Assert.InRange(PeakRadius(opening.Lens), 65, 85);
            Assert.InRange(PeakRadius(focus.Lens), 50, 54);
            Assert.Equal(255, focus.Lens.Opacity);
            Assert.InRange((int)tail.Lens.Opacity, 190, 198);
            Assert.InRange(PeakRadius(tail.Lens), 107, 122);
            Assert.Equal(0, opening.Shade.Opacity + focus.Shade.Opacity + tail.Shade.Opacity);
            Assert.False(beacon.TryFrame(Tip, 1, Blue, 10.91, false, Screen, out _, out _));
            Assert.False(beacon.Active);

            beacon.Trigger(11);
            var delayed = Frame(beacon, 11.56, false);
            Assert.Equal(0, delayed.Shade.Opacity);
            Assert.Equal(tail.Lens.Opacity, delayed.Lens.Opacity);
        }

        [Fact]
        public void GesturesAndTryButtonMatchARealHoldUntilSixSecondsOfRest()
        {
            using var demo = new FocusBeacon();
            using var real = new FocusBeacon();
            demo.Trigger(0, followUntilIdle: true);
            real.Trigger(0);
            foreach (double t in new[] { .08, .39, .54, 1.4, 2.5, 5.99, 6, 6.1, 6.25, 6.4 })
            {
                var sample = Frame(demo, t, false);
                var actual = Frame(real, t, t < 6);
                Assert.Equal(actual.Shade, sample.Shade);
                Assert.Equal(actual.Lens.Opacity, sample.Lens.Opacity);
                Assert.Equal(Draw(actual.Lens), Draw(sample.Lens));
            }
            Assert.False(demo.TryFrame(Tip, 1, Blue, 6.5, false, Screen, out _, out _));
            demo.Trigger(7, followUntilIdle: true);
            demo.Trigger(7.1);
            Assert.Equal(0, Frame(demo, 7.6, false).Shade.Opacity);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        public void SlowMovementExtendsFocusButJitterAndTheOutgoingWaveDoNot(int dpi)
        {
            using var beacon = new FocusBeacon();
            beacon.Trigger(10, followUntilIdle: true);
            Frame(beacon, 10.1, false, dpi);
            Sprite Move(int x, double now)
            {
                var point = new Point(Tip.X + x * dpi, Tip.Y);
                Assert.True(beacon.TryFrame(point, dpi, Blue, now, false, Screen, out var lens, out _));
                return lens;
            }
            for (int x = 1; x <= 12; x++)
            {
                var ring = Move(x, 10 + x);
                Assert.Equal(Tip.X + x * dpi, ring.Center.X);
                Assert.Equal(0, ring.Travel);
                Assert.Equal(255, ring.Opacity);
            }
            Assert.Equal(0, Move(13, 27.9).Travel);
            var wave = Move(12, 28.1);
            Assert.True(wave.Travel > 0);
            Assert.False(beacon.DismissOnClick(Tip, 28.2));
            Assert.Equal(wave.Center, Move(100, 28.3).Center);
            Assert.False(beacon.TryFrame(Tip, dpi, Blue, 28.5, false, Screen, out _, out _));
        }

        [Fact]
        public void ClickReleasesOnlyTheGestureAtTheClickPointWithoutRestartingTheWave()
        {
            using var beacon = new FocusBeacon();
            Assert.False(beacon.DismissOnClick(Tip, 0));
            beacon.Trigger(0, followUntilIdle: true);
            Frame(beacon, 1, false);
            var click = new Point(Tip.X + 20, Tip.Y);
            Assert.True(beacon.DismissOnClick(click, 1.2));
            Assert.False(beacon.DismissOnClick(Tip, 1.3));
            var wave = Frame(beacon, 1.4, false);
            Assert.True(wave.Lens.Travel > 0);
            Assert.Equal(click, wave.Lens.Center);
            Assert.Equal(click, wave.Shade.Center);
            Assert.False(beacon.TryFrame(Tip, 1, Blue, 1.71, false, Screen, out _, out _));

            beacon.Trigger(2);
            Frame(beacon, 2.1, true);
            Assert.False(beacon.DismissOnClick(click, 2.2));
            Assert.Equal(255, Frame(beacon, 9, true).Shade.Opacity);
            Assert.Equal(0, Frame(beacon, 9, false).Lens.Travel);
            Assert.True(Frame(beacon, 9.1, false).Lens.Travel > 0);
        }

        [Fact]
        public void SilverHasALuminousCoreOnDarkAndALegibleEdgeOnWhite()
        {
            using var beacon = new FocusBeacon();
            beacon.Trigger(0, followUntilIdle: true);
            int silver = new EffectScene(new Settings.AppSetting(), true, false, false).Default.FocusColor;
            var (lens, shade) = Frame(beacon, 1.22, false, argb: silver);
            Assert.Equal(255, shade.Opacity);
            var pixels = Draw(lens);
            Assert.Equal(0u, pixels[(lens.Size + 1) * (lens.Size / 2)]);
            int light = 0, contrast = 0;
            foreach (uint px in pixels)
            {
                int r = (int)(px >> 16 & 255), g = (int)(px >> 8 & 255), b = (int)(px & 255);
                int min = Math.Min(r, Math.Min(g, b)), max = Math.Max(r, Math.Max(g, b));
                Assert.True(max <= (px >> 24) && max - min <= 16);
                light = Math.Max(light, min);
                contrast = Math.Max(contrast, (int)(px >> 24) - max);
            }
            Assert.True(light > 235 && contrast > 65);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(1.25)]
        [InlineData(2)]
        [InlineData(4)]
        public void ReleasedSilverRevealsTheFieldWithoutCarryingADarkOutline(double dpi)
        {
            using var beacon = new FocusBeacon();
            beacon.Trigger(0, followUntilIdle: true);
            int silver = new EffectScene(new Settings.AppSetting(), true, false, false).Default.FocusColor;
            var held = Draw(Frame(beacon, 1.4, false, dpi, silver).Shade);
            beacon.DismissOnClick(Tip, 1.4);
            var (lens, shade) = Frame(beacon, 1.52, false, dpi, silver);
            var light = Draw(lens);
            var field = Draw(shade);
            Assert.Equal(lens.Size, shade.Size);
            int center = (lens.Size + 1) * (lens.Size / 2);
            for (int i = center; i < center + lens.Size / 2; i++)
            {
                Assert.True(field[i] <= held[i]);
                Assert.InRange((int)(light[i] >> 24) - (int)(light[i] >> 8 & 255), 0, 25);
            }

            // Composite the green channel in presentation order on white paper and black.
            double Luminance(int x, double background)
            {
                uint pixel = light[x];
                double source = (pixel >> 8 & 255) * lens.Opacity / 255.0;
                double alpha = (pixel >> 24) * lens.Opacity / 65025.0;
                double dim = (field[x] >> 24) * shade.Opacity / 65025.0;
                return (source + background * (1 - alpha)) * (1 - dim);
            }
            int crest = center + (int)((53 + lens.Travel) * dpi);
            Assert.True(Luminance(crest, 255) > Luminance(crest + (int)(13 * dpi), 255) + 35);
            Assert.True(Luminance(crest, 0) > 155);
        }

        [Fact]
        public void WhiteTapStillHasContrastOnPaperWithoutASecondLayer()
        {
            using var beacon = new FocusBeacon();
            beacon.Trigger(0);
            var (lens, shade) = Frame(beacon, .52, false, argb: Color.White.ToArgb());
            Assert.Equal(0, shade.Opacity);
            int contrast = 0;
            foreach (uint pixel in Draw(lens))
                contrast = Math.Max(contrast, (int)(pixel >> 24) - (int)(pixel & 255));
            Assert.InRange(contrast, 12, 42);
        }

        [Fact]
        public void HoldBreathesWithoutPumpingTheShadeAndReleasesFromTheCurrentPose()
        {
            using var beacon = new FocusBeacon();
            beacon.Trigger(0);
            Assert.Equal(0, Frame(beacon, .20, true).Shade.Opacity);
            Assert.InRange((int)Frame(beacon, .39, true).Shade.Opacity, 125, 130);
            var high = Frame(beacon, 1.22, true);
            var low = Frame(beacon, 2.12, true);
            Assert.Equal(255, high.Shade.Opacity);
            Assert.Equal(high.Shade, low.Shade);
            Assert.True(PeakRadius(high.Lens) > PeakRadius(low.Lens) + .7);
            Assert.Equal(low, Frame(beacon, 2.12, false));
            Assert.InRange(Frame(beacon, 2.136, false).Lens.Travel, 1, 3);
            var exit = Frame(beacon, 2.22, false);
            Assert.InRange((int)exit.Shade.Opacity, 245, 253);
            Assert.InRange((int)exit.Lens.Opacity, 150, 240);
            Assert.InRange(PeakRadius(exit.Lens), 88, 98);
            int at80 = (exit.Shade.Size + 1) * (exit.Shade.Size / 2) + 80;
            var revealing = Draw(exit.Shade);
            Assert.True(revealing[at80] < Draw(low.Shade)[at80] / 2);
            Assert.True(revealing[at80 + 45] > revealing[at80]);
            var afterglow = Frame(beacon, 2.50, false);
            Assert.InRange((int)afterglow.Shade.Opacity, 1, 50);
            Assert.InRange((int)afterglow.Lens.Opacity, 30, 45);
            Assert.InRange(PeakRadius(afterglow.Lens), 160, 190);
            Assert.False(beacon.TryFrame(Tip, 1, Blue, 2.63, false, Screen, out _, out _));
            Assert.False(beacon.Active);
        }

        [Fact]
        public void ReleasedWaveStaysAtTheTipUntilRetriggerOrScreenChange()
        {
            using var beacon = new FocusBeacon();
            beacon.Trigger(0);
            Frame(beacon, .7, true);
            Frame(beacon, .8, false);
            Assert.True(beacon.TryFrame(Screen.Location, 1, Blue, .9, false, Screen, out var ring, out var shade));
            Assert.Equal(Tip, ring.Center);
            Assert.Equal(Tip, shade.Center);
            Assert.False(beacon.TryFrame(Point.Empty, 1, Blue, 1, false, new(0, 0, 1920, 1080), out _, out _));
            beacon.Trigger(1.1);
            Assert.True(beacon.TryFrame(Screen.Location, 1, Blue, 1.6, false, Screen, out ring, out _));
            Assert.Equal(Screen.Location, ring.Center);
        }

        [Fact]
        public void ReleasingDuringTheRampNeverJumpsToFullShadeAndRetriggerResetsTheClock()
        {
            using var beacon = new FocusBeacon();
            beacon.Trigger(0);
            var before = Frame(beacon, .35, true);
            Assert.Equal(before, Frame(beacon, .35, false));
            Assert.True(Frame(beacon, .44, false).Shade.Opacity < before.Shade.Opacity);
            beacon.Trigger(.5);
            Assert.Equal(255, Frame(beacon, 1.1, true).Shade.Opacity);
            beacon.Clear();
            Assert.False(beacon.TryFrame(Tip, 1, Blue, 1.2, true, Screen, out _, out _));
            beacon.Trigger(2);
            Assert.True(beacon.Active);
            beacon.Dispose();
            beacon.Trigger(3);
            Assert.False(beacon.Active);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(1.25)]
        [InlineData(2)]
        [InlineData(4)]
        public void LocalBuffersHaveAClearHotspotAndFeatheredEdgesAtEachScale(double dpi)
        {
            using var beacon = new FocusBeacon();
            beacon.Trigger(0);
            var (lens, shade) = Frame(beacon, 2.12, true, dpi);
            Assert.True(lens.Size < shade.Size && shade.Size <= 1024);
            Assert.InRange(PeakRadius(lens), 50, 54);
            Frame(beacon, 2.12, false, dpi);
            var wave = Frame(beacon, 2.54, false, dpi).Lens;
            Assert.True(wave.Size <= 1024 && PeakRadius(wave) > 85);
            foreach (var sprite in new[] { lens, shade, wave })
            {
                var pixels = Draw(sprite);
                int size = sprite.Size;
                int center = size / 2 * size + size / 2;
                Assert.Equal(0u, pixels[center]);
                Assert.Equal(0u, pixels[center + (int)(38 * dpi)]);
                Assert.Equal(0u, pixels[center - size / 2]);
                Assert.Equal(0u, pixels[^1]);
                if (sprite.Optics == null)
                {
                    int AlphaAt(int dip) => (int)(pixels[center + (int)(dip * dpi)] >> 24);
                    Assert.Equal(0, AlphaAt(52));
                    Assert.InRange(AlphaAt(66), 1, AlphaAt(80) - 1);
                    Assert.InRange(AlphaAt(80), 60, 85);
                    Assert.InRange(AlphaAt(105), 1, AlphaAt(80) - 1);
                }
            }
        }

        [Fact]
        public void LightTravelsAroundTheRingEvenAtTheSameBreathingPhase()
        {
            using var beacon = new FocusBeacon();
            beacon.Trigger(0);
            var (lens, _) = Frame(beacon, 2.12, true);
            var pixels = Draw(lens);
            foreach (uint pixel in pixels)
            {
                uint a = pixel >> 24;
                Assert.True((pixel & 255) <= a && (pixel >> 8 & 255) <= a && (pixel >> 16 & 255) <= a);
            }
            var later = Draw(Frame(beacon, 3.92, true).Lens);
            int front = (lens.Size / 2) * lens.Size + lens.Size / 2 - 53;
            var glint = Color.FromArgb(unchecked((int)pixels[front]));
            var back = Color.FromArgb(unchecked((int)pixels[pixels.Length - 1 - front]));
            Assert.True(glint.A > 200 && glint.R > back.R && glint.B > glint.R);
            int moved = 0;
            for (int i = 0; i < pixels.Length; i++)
                if (Math.Abs((int)(pixels[i] & 255) - (int)(later[i] & 255)) > 60) moved++;
            Assert.True(moved > 150);
        }

        [Fact]
        public void MovementAndOpacityReuseTheOpticsAndClipRatherThanShiftAtTheCorner()
        {
            using var beacon = new FocusBeacon();
            beacon.Trigger(0);
            var original = Frame(beacon, 1.22, true);
            Assert.True(beacon.TryFrame(Screen.Location, 1, unchecked((int)0x801854CC), 1.22, true, Screen,
                out var lens, out var shade));
            Assert.Equal(original.Lens.Optics, lens.Optics);
            foreach (var sprite in new[] { lens, shade })
            {
                Assert.Equal(128, sprite.Opacity);
                var crop = Rectangle.Intersect(sprite.Area, sprite.Clip);
                Assert.Equal(new Rectangle(Screen.X, Screen.Y, sprite.Size / 2, sprite.Size / 2), crop);
            }
            var outside = new Point(Tip.X, Screen.Bottom + 12);
            Assert.True(beacon.TryFrame(outside, 1, Blue, 1.228, true, Screen, out var partial, out _));
            Assert.Equal(outside, partial.Center);
            Assert.Equal(Screen.Bottom, Rectangle.Intersect(partial.Area, partial.Clip).Bottom);
            var changed = Frame(beacon, 1.23, true, 2, Color.Red.ToArgb());
            Assert.Equal(2 * lens.Size, changed.Lens.Size);
            Assert.NotEqual(lens.Optics, changed.Lens.Optics);
        }
    }
}
