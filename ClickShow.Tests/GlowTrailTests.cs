using System;
using System.Drawing;
using System.Runtime.InteropServices;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class GlowTrailTests
    {
        private static readonly Rectangle Clip = new(0, 0, 200, 180);
        private static readonly TrailVertex[] Line = { new(140, 80, 0), new(20, 80, 1) };
        private static readonly TrailInk Blue = new(0x0066ff, unchecked((int)0xff0066ff), 16, Glow: true);

        private static uint Pixel(TrailSurface surface, int x, int y)
        {
            var bounds = surface.Bounds;
            return MemoryMarshal.Cast<byte, uint>(surface.Pixels.AsSpan())[
                (y - bounds.Top) * bounds.Width + x - bounds.Left];
        }

        private static int Red(uint pixel) => (int)(pixel >> 16 & 255);
        private static int Alpha(uint pixel) => (int)(pixel >> 24);

        private static TrailCursorInfo Arrow(bool light)
        {
            var pixels = new uint[16 * 16];
            for (int y = 2; y <= 13; y++)
            for (int x = 2; x <= 13; x++)
                pixels[y * 16 + x] = light ? 0xffffffff : 0xff000000;
            pixels[15 * 16 + 9] = 0x30202020;
            return new TrailCursorInfo(true, false, 12, 6, 6, null, light)
            {
                Image = new CursorImage(16, 16, 2, 2, pixels)
            };
        }

        [Theory]
        [InlineData(1, 300, 400, false)]
        [InlineData(1, 1000, 180, true)]
        [InlineData(1.5, 2400, 80, true)]
        [InlineData(2, 2400, 180, false)]
        public void DemoRendersRealPixelsAndRestoresTheArrowOnEveryLoop(double dpi, int speed, int fade, bool morph)
        {
            var demo = new UI.TrailPlayback();
            var bounds = new Rectangle(0, 0, (int)(240 * dpi), (int)(82 * dpi));
            var cursor = Arrow(morph);
            var options = TrailOverlay.DemoOptions(glow: true) with { Speed = speed, FadeMs = fade, Morph = morph };
            var ink = TrailInk.Resolve(options, cursor, dpi);
            void At(double seconds) => demo.Render(seconds, bounds, dpi, options, cursor, ink);

            At(0);
            Assert.False(demo.HasRibbon || demo.Morphed);
            At(.60);
            Assert.True(demo.HasRibbon);
            Assert.Equal(morph, demo.Morphed);
            var tip = demo.Tip;
            Assert.True(demo.Surface.Bounds.Contains(tip));
            Assert.True(TrailOverlay.HasVisibleHead(demo.Surface.Pixels, demo.Surface.Bounds,
                morph ? tip : new Point(tip.X + 6, tip.Y + 6), ink.Width));
            At(.617);
            Assert.True(demo.Tip.X > tip.X);

            double loop = 1.60 + fade / 500d;
            At(loop - .15);
            Assert.False(demo.HasRibbon || demo.Morphed);
            Assert.True(demo.Tip.X > tip.X);
            At(loop + .001);
            Assert.False(demo.HasRibbon || demo.Morphed);
            Assert.True(demo.Tip.X < tip.X);
            At(loop + .601);
            Assert.True(demo.HasRibbon);
            Assert.Equal(morph, demo.Morphed);
            Assert.Equal(tip, demo.Tip);
        }

        [Fact]
        public void ClassicIgnoresMotionInputsAndSurvivesPaletteSwitch()
        {
            var surface = new TrailSurface();
            var classic = new TrailInk(Blue.Core, Blue.Edge, Blue.Width);
            surface.Draw(Line, classic, 0, 0, Clip);
            var buffer = surface.Pixels;
            var area = surface.Bounds;
            var reference = buffer.AsSpan(0, area.Width * area.Height * 4).ToArray();

            surface.Draw(Line, Blue, 0, 0, Clip, energy: 1, acceleration: 1);
            Assert.Equal(area, surface.Bounds);
            Assert.False(buffer.AsSpan(0, reference.Length).SequenceEqual(reference));
            surface.Draw(Line, classic, 0, 0, Clip, energy: 1, acceleration: -1);
            Assert.Same(buffer, surface.Pixels);
            Assert.True(buffer.AsSpan(0, reference.Length).SequenceEqual(reference));
        }

        [Fact]
        public void AccelerationConcentratesAtHeadAndBrakingRetractsGlow()
        {
            var surface = new TrailSurface();
            (int Head, int Halo, int Tail) Sample(float energy, float acceleration)
            {
                surface.Draw(Line, Blue, 0, 0, Clip, energy: energy, acceleration: acceleration);
                return (Red(Pixel(surface, 136, 80)), Alpha(Pixel(surface, 136, 91)),
                    Red(Pixel(surface, 68, 80)));
            }

            var accelerating = Sample(1, 1);
            var steady = Sample(1, 0);
            var braking = Sample(1, -1);
            var quiet = Sample(0, 0);
            Assert.True(accelerating.Head > steady.Head && steady.Head > quiet.Head);
            Assert.True(accelerating.Halo > steady.Halo && steady.Halo > braking.Halo);
            Assert.Equal(steady.Tail, accelerating.Tail);
            Assert.True(steady.Tail > braking.Tail);
            Assert.True(accelerating.Head > accelerating.Tail);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(-1)]
        public void GlintMovesToOutsideOfBothBendDirections(int sign)
        {
            TrailVertex[] bend = { new(40, 80, 0), new(100, 80, .44f), new(100, 80 + 60 * sign, 1) };
            var surface = new TrailSurface();
            surface.Draw(bend, Blue with { Width = 20 }, 0, 0, Clip, energy: 1);
            int outside = sign > 0 ? 78 : 81;
            int inside = 159 - outside;
            Assert.True(Red(Pixel(surface, 101, outside)) > Red(Pixel(surface, 101, inside)));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(63)]
        [InlineData(128)]
        [InlineData(255)]
        public void ManualColorStaysSaturatedPremultipliedAndClipped(int alpha)
        {
            var clip = new Rectangle(60, 73, 85, 25);
            var surface = new TrailSurface();
            var options = new TrailOptions(true, 1000, 160, 180, false, (alpha << 24) | Blue.Core, Glow: true);
            var ink = TrailInk.Resolve(options, Arrow(true), 1);
            Assert.True(ink.Glow);
            surface.Draw(Line, ink, 0, 0, clip, energy: 1, acceleration: 1);
            var bounds = surface.Bounds;
            int peak = 0;
            for (int y = bounds.Top; y < bounds.Bottom; y++)
            for (int x = bounds.Left; x < bounds.Right; x++)
            {
                uint p = Pixel(surface, x, y);
                if (p == 0) continue;
                Assert.True(clip.Contains(x, y));
                int a = Alpha(p);
                Assert.Equal(a, (int)(p & 255));
                Assert.InRange(Red(p), 0, (int)Math.Ceiling(a * .16));
                Assert.InRange((int)(p >> 8 & 255), Red(p), a);
                peak = Math.Max(peak, a);
            }
            Assert.Equal(alpha, peak);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void SmartArrowKeepsNeutralBodyDuringMorphAndExactPixelsAtRest(bool light)
        {
            var cursor = Arrow(light);
            var surface = new TrailSurface();
            var settings = new TrailOptions(true, 1000, 160, 180, true, Blue.Edge, true, true);
            var ink = TrailInk.Resolve(settings, cursor, 1);
            Assert.True(ink.Automatic && ink.Glow);
            foreach (var m in new[] { .21f, .65f, 1f })
            {
                surface.DrawComet(Line, ink, cursor, new CometPose(m, .3f, .6f), Clip, .24f, 1, 1);
                var data = surface.Pixels;
                for (int i = 0; i < surface.Bounds.Width * surface.Bounds.Height * 4; i += 4)
                {
                    Assert.Equal(data[i], data[i + 1]);
                    Assert.Equal(data[i], data[i + 2]);
                    Assert.True(data[i] <= data[i + 3]);
                }
            }

            Assert.Equal(light ? 0xffffffffu : 0xff000000u, Pixel(surface, 140, 80));
            surface.DrawComet(Line, ink, cursor, new CometPose(0, .3f, .6f), Clip, .24f, 0, -1);
            for (int y = 0; y < cursor.Image.Height; y++)
            for (int x = 0; x < cursor.Image.Width; x++)
                Assert.Equal(cursor.Image.Pixels[y * 16 + x], Pixel(surface, 138 + x, 78 + y));
        }

        [Fact]
        public void WhitePointerUsesASoftFeatherOnlyForSmartGlow()
        {
            var ink = new TrailInk(0xf6f6f6, unchecked((int)0xff313131), 10, true, true);
            Assert.Equal(1f, ink.WhiteLight);
            Assert.Equal(0f, (ink with { Glow = false }).WhiteLight);
            Assert.Equal(0f, (ink with { Automatic = false }).WhiteLight);
            Assert.Equal(0f, (ink with { Core = 0x268bff }).WhiteLight);

            var surface = new TrailSurface();
            surface.Draw(Line, ink, 0, 0, Clip, energy: 1);
            uint front = Pixel(surface, 131, 80);
            uint middle = Pixel(surface, 80, 80);
            uint end = Pixel(surface, 34, 80);
            // On black the premultiplied channel is the visible brightness.
            Assert.True(Red(front) > Red(middle) && Red(middle) > Red(end));
            Assert.InRange(Red(front), 235, 255);
            int maxShadow = 0;
            for (int y = surface.Bounds.Top; y < surface.Bounds.Bottom; y++)
            for (int x = surface.Bounds.Left; x < surface.Bounds.Right; x++)
            {
                uint pixel = Pixel(surface, x, y);
                int loss = Alpha(pixel) - Red(pixel);
                Assert.InRange(loss, 0, 55);
                maxShadow = Math.Max(maxShadow, loss);
            }
            Assert.InRange(maxShadow, 40, 55);
        }

        [Fact]
        public void ConstantWidthRibbonAndCapShareTheSameShadow()
        {
            var cursor = Arrow(true);
            var surface = new TrailSurface();
            TrailVertex[] path = { new(140, 80, 0), new(20, 80, 0) };
            var ink = new TrailInk(0xffffff, unchecked((int)0xff333333), 12, true, true);
            surface.DrawComet(path, ink, cursor, new CometPose(1, 0, 0), Clip, 1, 1, .8f);
            int transition = 0;
            for (int y = 80; y < 97; y++)
            {
                var ribbon = Pixel(surface, 106, y);
                Assert.Equal(ribbon, Pixel(surface, 139, y));
                Assert.Equal(ribbon, Pixel(surface, 139, 159 - y));
                if (Alpha(ribbon) is > 30 and < 235) transition++;
            }
            Assert.True(transition >= 3);
        }

        [Fact]
        public void ClippingStraightAndDiagonalRunsPreservesSubpixelJoinsAndReversals()
        {
            var line = new TrailSurface { GlintMode = 1 };
            var segmented = new TrailSurface { GlintMode = 1 };
            foreach (int sign in new[] { 1, -1 })
            foreach (var (dx, dy) in new[] { (4, 0), (0, 4), (4, 4), (4, -3) })
            foreach (bool glow in new[] { true, false })
            {
                var ink = Blue with { Glow = glow, Width = 32, Automatic = true };
                TrailVertex At(int i) => new(90.49f + i * dx * sign, 85.5f + i * dy * sign, 0);
                // A single short span has two round caps, so it needs no projection clipping.
                // With constant width and centred glint a split and retraced line must agree.
                line.Draw([At(0), At(3)], ink, 0, 0, Clip);
                segmented.Draw([At(0), At(1), At(2), At(3), At(2), At(1), At(0)], ink, 0, 0, Clip);
                Assert.Equal(line.Bounds, segmented.Bounds);
                var area = line.Bounds;
                for (int y = area.Top; y < area.Bottom; y++)
                for (int x = area.Left; x < area.Right; x++)
                    Assert.InRange(Alpha(Pixel(segmented, x, y)) - Alpha(Pixel(line, x, y)), -2, 2);
            }
        }

        [Fact]
        public void ReusedSurfaceClearsBothSidesOfEveryDiagonalAcrossDpiChanges()
        {
            var reuse = new TrailSurface();
            foreach (float dpi in new[] { 2f, 1f, 1.25f, 1.5f, 2f })
            foreach (bool glow in new[] { true, false })
            foreach (int sign in new[] { 1, -1 })
            {
                var ink = Blue with { Glow = glow, Width = 9.36f * dpi };
                var path = new TrailVertex[] { new(34, 80 + sign * 56, 0), new(84, 80, .31f),
                    new(91, 80 - sign * 8, .36f), new(150, 80 - sign * 56, 1) };
                var fresh = new TrailSurface();
                fresh.Draw(path, ink, 0, 0, Clip, energy: 1);
                reuse.Draw(path, ink, 0, 0, Clip, energy: 1);
                int bytes = fresh.Bounds.Width * fresh.Bounds.Height * 4;
                Assert.True(fresh.Pixels.AsSpan(0, bytes).SequenceEqual(reuse.Pixels.AsSpan(0, bytes)));
            }
        }

        [Theory]
        [InlineData(1, true)]
        [InlineData(1.25, true)]
        [InlineData(1.5, true)]
        [InlineData(2, true)]
        [InlineData(1, false)]
        [InlineData(1.25, false)]
        [InlineData(1.5, false)]
        [InlineData(2, false)]
        public void SubpixelBendsHaveNoCracksOrBrightSeams(float dpi, bool glow)
        {
            var surface = new TrailSurface();
            var ink = Blue with { Width = 9.36f * dpi, Glow = glow, Automatic = !glow };
            var path = new TrailVertex[41];
            for (int i = 0; i < path.Length; i++)
            {
                double angle = -Math.PI * .95 + Math.PI * 1.9 * i / (path.Length - 1);
                path[i] = new(98.31f + 32 * dpi * (float)Math.Cos(angle),
                    87.63f + 32 * dpi * (float)Math.Sin(angle), 0);
            }
            surface.Draw(path, ink, 0, 0, Clip, energy: 1);
            for (int i = 1; i < path.Length; i++)
            {
                for (int s = 0; s <= 16; s++)
                {
                    var a = path[i - 1];
                    var b = path[i];
                    int x = (int)(a.X + (b.X - a.X) * s / 16);
                    int y = (int)(a.Y + (b.Y - a.Y) * s / 16);
                    Assert.InRange(Alpha(Pixel(surface, x, y)), 250, 255);
                }
            }
        }

        [Fact]
        public void ChangingEnergyReusesWarmBuffersWithoutManagedAllocations()
        {
            var surface = new TrailSurface();
            var cursor = Arrow(true);
            var pose = new CometPose(1, 0, 0);
            surface.DrawComet(Line, Blue, cursor, pose, Clip, .8f, 1, .5f);
            var buffer = surface.Pixels;
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 16; i++)
                surface.DrawComet(Line, Blue, cursor, pose, Clip, .8f, i / 16f, (i - 8) / 8f);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Same(buffer, surface.Pixels);
            Assert.Equal(0L, allocated);
        }

        [Fact]
        public void RibbonOpacityDoesNotDimTheReplacementPointer()
        {
            var cursor = Arrow(true);
            var surface = new TrailSurface();
            var ink = Blue with { Edge = 0x700066ff };
            var pose = new CometPose(1, 0, 0);
            surface.DrawComet(Line, ink, cursor, pose, Clip, 1, .83f, .4f);
            uint head = Pixel(surface, 140, 80);
            var body = Alpha(Pixel(surface, 95, 80));
            Assert.Equal(255, Alpha(head));
            Assert.InRange(Red(head), 1, 40);
            Assert.InRange(body, 1, 112);
            surface.DrawComet(Line, ink, cursor, pose, Clip, .18f, .83f, .4f);
            Assert.Equal(head, Pixel(surface, 140, 80));
            Assert.InRange(Alpha(Pixel(surface, 95, 80)), 1, body / 4);
        }
    }
}
