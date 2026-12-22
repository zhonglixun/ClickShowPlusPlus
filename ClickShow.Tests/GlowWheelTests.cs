using System;
using System.Runtime.InteropServices;
using ClickShow.Settings;
using Xunit;

namespace ClickShow.Tests
{
    // Exercise the shared rasterizer without creating a window or reading live input.
    public sealed class GlowWheelTests
    {
        private const int Blue = unchecked((int)0xFF1E90FF);
        private const int Tint = unchecked((int)0x8048D02A);

        private static ScrollShape Still(ScrollFeedbackStyle style) =>
            ScrollShape.Create(style, 24, .2, 0, .6, .55);

        private static ScrollGlyphRenderer Draw(ScrollShape shape, bool glow,
            double dpi = 2, ScrollDirection direction = ScrollDirection.Up, int color = Blue)
        {
            var glyph = new ScrollGlyphRenderer();
            Assert.True(glyph.Render(shape, direction, color, dpi, glow));
            return glyph;
        }

        // Pixels can be larger than the current frame after a DPI reduction.
        private static ReadOnlySpan<uint> Pixels(ScrollGlyphRenderer glyph) =>
            MemoryMarshal.Cast<byte, uint>(glyph.Pixels.AsSpan(0, glyph.Size * glyph.Size * 4));

        private static int Alpha(ScrollGlyphRenderer glyph, int x, int y) =>
            (int)(Pixels(glyph)[y * glyph.Size + x] >> 24);

        // Count separated solid strokes, not the faint halo between them.
        private static int Strokes(ScrollGlyphRenderer glyph, int column)
        {
            int runs = 0;
            bool inside = false;
            for (int y = 0; y < glyph.Size; y++)
            {
                bool solid = Alpha(glyph, column, y) >= 96;
                if (solid && !inside) runs++;
                inside = solid;
            }
            return runs;
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void StaticSprites_DistinguishOneBendFromTwoSeparateArcs(bool glow)
        {
            var push = Draw(Still(ScrollFeedbackStyle.Push), glow);
            var pair = Draw(Still(ScrollFeedbackStyle.DoubleArc), glow);
            foreach (int x in new[] { 32, 40, 47 })
            {
                Assert.Equal(1, Strokes(push, x));
                Assert.Equal(2, Strokes(pair, x));
            }

            // At 2x the leading tip is at (40, 28). The echo trails it by about 18 px.
            Assert.Equal(255, Alpha(pair, 40, 28));
            Assert.InRange(Alpha(pair, 40, 46), 130, 155);
            Assert.True(Alpha(pair, 40, 36) < 64);
            Assert.True(Alpha(push, 40, 45) < 8);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void DoubleArc_EchoAppearsAfterLaunchAndRetractsBeforeTheTip(bool glow)
        {
            var motion = new ScrollMotionState();
            motion.Begin(ScrollDirection.Up, 18);
            motion.AddImpulse(120);
            var glyph = new ScrollGlyphRenderer();
            for (int i = 1; i <= 18; ++i)
            {
                motion.Advance(1d / 60);
                var shape = motion.Shape(ScrollFeedbackStyle.DoubleArc, 24);
                glyph.Render(shape, motion.Direction, Blue, 2, glow);
                Assert.Equal(255, Alpha(glyph, 40, 28));
                if (i == 1 || i >= 15) Assert.Equal(1, Strokes(glyph, 40));
                if (i is >= 7 and <= 9)
                {
                    Assert.Equal(2, Strokes(glyph, 40));
                    // The echo contracts and fades even while the main tip is fully lit.
                    int echoY = (int)Math.Floor((14 + shape.Gap) * 2);
                    int expected = (int)Math.Round(shape.EchoOpacity * 255);
                    Assert.InRange(Alpha(glyph, 40, echoY), expected - 1, expected + 2);
                }
            }
        }

        [Fact]
        public void Push_RetractsBothWingsWithoutMovingOrFlatteningTheTip()
        {
            var motion = new ScrollMotionState();
            motion.Begin(ScrollDirection.Up, 18);
            motion.AddImpulse(480);
            for (int i = 0; i < 3; i++) motion.Advance(.02);
            var loaded = Draw(motion.Shape(ScrollFeedbackStyle.Push, 24), false, 3);
            for (int i = 0; i < 12; i++) motion.Advance(.02);
            var easing = Draw(motion.Shape(ScrollFeedbackStyle.Push, 24), false, 3);

            static (int Width, int Depth) Extents(ScrollGlyphRenderer g)
            {
                int minX = g.Size, maxX = 0, maxY = 0;
                for (int y = 0; y < g.Size; y++)
                for (int x = 0; x < g.Size; x++)
                {
                    if (Alpha(g, x, y) < 128) continue;
                    minX = Math.Min(minX, x);
                    maxX = Math.Max(maxX, x);
                    maxY = Math.Max(maxY, y);
                }
                return (maxX - minX + 1, maxY - 42);
            }

            var a = Extents(loaded);
            var b = Extents(easing);
            Assert.True(b.Width < a.Width - 8 && b.Depth < a.Depth - 4);
            Assert.InRange(2d * b.Depth / b.Width, .83, 1.08);
            Assert.Equal(255, Alpha(loaded, 60, 42));
            Assert.Equal(255, Alpha(easing, 60, 42));
        }

        [Theory]
        [InlineData(ScrollFeedbackStyle.Push)]
        [InlineData(ScrollFeedbackStyle.DoubleArc)]
        public void DirectionStaysFocusedEvenAtTheShortestStart(ScrollFeedbackStyle style)
        {
            foreach (int start in new[] { 8, 24, 34 })
            foreach (int fps in new[] { 30, 60, 120, 180, 240 })
            {
                var motion = new ScrollMotionState();
                motion.Begin(ScrollDirection.Up, 18);
                motion.AddImpulse(120);
                var lastWidth = double.PositiveInfinity;
                for (int i = 0; i < fps; i++)
                {
                    motion.Advance(1d / fps);
                    if (!motion.IsActive) break;
                    var shape = motion.Shape(style, start);
                    double slope = shape.Main.Height / shape.Main.Width;
                    Assert.InRange(slope, .92, 1.10);
                    if (shape.EchoOpacity > .001)
                        Assert.Equal(slope, shape.Echo.Height / shape.Echo.Width, 8);
                    if (motion.Offset == 18)
                    {
                        Assert.True(shape.Main.Width <= lastWidth + .0001);
                        lastWidth = shape.Main.Width;
                    }
                }
                Assert.True(double.IsFinite(lastWidth));
                Assert.False(motion.IsActive);
            }
        }

        [Theory]
        [InlineData(ScrollFeedbackStyle.Push)]
        [InlineData(ScrollFeedbackStyle.DoubleArc)]
        public void ImpulseDuringTheExitDoesNotSnapOpen(ScrollFeedbackStyle style)
        {
            var motion = new ScrollMotionState();
            motion.Begin(ScrollDirection.Up, 18);
            motion.AddImpulse(120);
            for (int i = 0; i < 14; i++) motion.Advance(.02);
            var before = motion.Shape(style, 24);
            motion.AddImpulse(120);
            Assert.Equal(before, motion.Shape(style, 24));
            motion.Advance(.01);
            var next = motion.Shape(style, 24);
            Assert.InRange(next.Main.Width - before.Main.Width, 0, 1.1);
            Assert.Equal(18, motion.Offset);
        }

        [Theory]
        [InlineData(ScrollFeedbackStyle.Push, 1.375, false)]
        [InlineData(ScrollFeedbackStyle.Push, 1.5, true)]
        [InlineData(ScrollFeedbackStyle.DoubleArc, 1.375, true)]
        [InlineData(ScrollFeedbackStyle.DoubleArc, 1.5, false)]
        public void AllDirections_RotateEveryPremultipliedPixel(ScrollFeedbackStyle style, double dpi, bool glow)
        {
            var shape = Still(style);
            var up = Draw(shape, glow, dpi);
            int n = up.Size;
            Assert.Equal((int)Math.Round(40 * dpi), n);
            Assert.Equal(255, Alpha(up, n / 2, (int)(14 * dpi)));
            var right = Pixels(Draw(shape, glow, dpi, ScrollDirection.Right));
            var down = Pixels(Draw(shape, glow, dpi, ScrollDirection.Down));
            var left = Pixels(Draw(shape, glow, dpi, ScrollDirection.Left));
            var source = Pixels(up);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                uint p = source[y * n + x];
                Assert.Equal(p, source[y * n + n - 1 - x]);
                Assert.Equal(p, right[x * n + n - 1 - y]);
                Assert.Equal(p, down[(n - 1 - y) * n + n - 1 - x]);
                Assert.Equal(p, left[(n - 1 - x) * n + y]);
            }
        }

        [Theory]
        [InlineData(ScrollFeedbackStyle.Push)]
        [InlineData(ScrollFeedbackStyle.DoubleArc)]
        public void CustomTint_PreservesAlphaAndHueAndOnlyGlowLightsTheHalo(ScrollFeedbackStyle style)
        {
            var shape = Still(style);
            var plain = Draw(shape, false, color: Tint);
            var glow = Draw(shape, true, color: Tint);
            Assert.Equal(0, Alpha(plain, 40, 20));
            Assert.InRange(Alpha(glow, 40, 20), 1, 40);
            Assert.Equal(128, Alpha(glow, 40, 28));
            Assert.Equal(128, Alpha(plain, 40, 28));
            Assert.Equal(0, Alpha(glow, 40, 0));
            int tip = 28 * glow.Size + 40;
            Assert.True((Pixels(glow)[tip] & 255) > (Pixels(plain)[tip] & 255));

            foreach (var glyph in new[] { plain, glow })
            {
                foreach (uint pixel in Pixels(glyph))
                {
                    uint a = pixel >> 24, r = pixel >> 16 & 255, g = pixel >> 8 & 255, b = pixel & 255;
                    Assert.True(a <= 128 && b <= r && r <= g && g <= a);
                    if (glyph == plain)
                        Assert.True(r == 72 * a / 255 && g == 208 * a / 255 && b == 42 * a / 255);
                }
                Assert.True(glyph.Render(shape, ScrollDirection.Up, Tint & 0xFFFFFF, 2, glyph == glow));
                Assert.True(Pixels(glyph).IndexOfAnyExcept(0u) < 0);
            }
        }

        [Theory]
        [InlineData(ScrollFeedbackStyle.Push)]
        [InlineData(ScrollFeedbackStyle.DoubleArc)]
        public void PrecisionPackets_ProduceOneNotchSpriteWithoutAPerPacketKick(ScrollFeedbackStyle style)
        {
            var fine = new ScrollMotionState();
            var notch = new ScrollMotionState();
            fine.Begin(ScrollDirection.Left, 30);
            notch.Begin(ScrollDirection.Left, 30);
            for (int i = 0; i < 120; i++) fine.AddImpulse(-1);
            notch.AddImpulse(-120);
            for (int i = 0; i < 8; i++)
            {
                fine.Advance(.016);
                notch.Advance(.016);
                AssertSameFrame(fine, notch, style);
            }
        }

        [Theory]
        [InlineData(ScrollFeedbackStyle.Push)]
        [InlineData(ScrollFeedbackStyle.DoubleArc)]
        public void ThirtyHzMatchesFourSubframesDuringAttackAndDecay(ScrollFeedbackStyle style)
        {
            var low = new ScrollMotionState();
            var high = new ScrollMotionState();
            low.Begin(ScrollDirection.Down, 30);
            high.Begin(ScrollDirection.Down, 30);
            for (int i = 0; i < 12; i++)
            {
                if (i is 0 or 3)
                {
                    low.AddImpulse(-120);
                    high.AddImpulse(-120);
                }
                low.Advance(1d / 30);
                for (int j = 0; j < 4; j++) high.Advance(1d / 120);
                AssertSameFrame(low, high, style);
            }
        }

        [Theory]
        [InlineData(ScrollFeedbackStyle.Push)]
        [InlineData(ScrollFeedbackStyle.DoubleArc)]
        public void NativeAndSlowPreview_StayInPhaseAcrossMultipleImpulses(ScrollFeedbackStyle style)
        {
            var live = new ScrollMotionState();
            var preview = new ScrollMotionState { PlaybackRate = .55 };
            preview.Begin(ScrollDirection.Up, 30);
            for (int i = 0; i < 48; i++)
            {
                if (i is 0 or 7 or 13 or 31)
                {
                    int delta = i == 7 ? 15 : 120;
                    preview.AddImpulse(delta);
                    live.AddImpulse(ScrollDirection.Up, delta, 30, 20 + i * .011);
                }
                preview.Advance(.02);
                Assert.True(live.AdvanceTo(20 + (i + 1) * .011));
                AssertSameFrame(live, preview, style);
            }
        }

        private static void AssertSameFrame(ScrollMotionState a, ScrollMotionState b, ScrollFeedbackStyle style)
        {
            Assert.Equal(a.Offset, b.Offset, 8);
            Assert.Equal(a.Opacity, b.Opacity, 8);
            var first = Draw(a.Shape(style, 24), true, 1.5, a.Direction);
            var second = Draw(b.Shape(style, 24), true, 1.5, b.Direction);
            // The two clocks can straddle a rounding boundary by one channel level.
            for (int i = 0; i < first.Pixels.Length; i++)
                if (first.Pixels[i] != second.Pixels[i])
                    Assert.InRange(Math.Abs(first.Pixels[i] - second.Pixels[i]), 0, 1);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void RapidScroll_EchoDoesNotBlinkOrRestartAtTheTravelLimit(bool glow)
        {
            var motion = new ScrollMotionState();
            var glyph = new ScrollGlyphRenderer();
            motion.AddImpulse(ScrollDirection.Up, 120, 4, 0);
            for (int i = 1; i <= 60; i++)
            {
                double now = i / 120d;
                motion.AddImpulse(ScrollDirection.Up, 30, 4, now);
                Assert.True(motion.AdvanceTo(now));
                if (i < 16) continue;
                Assert.Equal(4, motion.Offset);
                glyph.Render(motion.Shape(ScrollFeedbackStyle.DoubleArc, 24), motion.Direction, Blue, 2, glow);
                Assert.Equal(2, Strokes(glyph, 40));
            }
        }

        [Theory]
        [InlineData(ScrollFeedbackStyle.Push)]
        [InlineData(ScrollFeedbackStyle.DoubleArc)]
        public void MinimumStartAndTravel_KeepTheHighDpiCoreClearOfThePointer(ScrollFeedbackStyle style)
        {
            var motion = new ScrollMotionState();
            motion.Begin(ScrollDirection.Up, 4);
            motion.AddImpulse(120);
            for (int i = 0; i < 8; i++) motion.Advance(.016);
            var shape = motion.Shape(style, 8);
            var glyph = Draw(shape, true, 4);
            Assert.Equal(160, glyph.Size);
            Assert.Equal(4, motion.Offset);
            Assert.Equal(255, Alpha(glyph, 80, 56));
            Assert.Equal(style == ScrollFeedbackStyle.DoubleArc ? 2 : 1, Strokes(glyph, 80));
            // The pointer is 8 + 4 DIPs behind the tip. Only the halo may reach that row.
            for (int y = 56 + 12 * 4; y < glyph.Size; y++)
            for (int x = 0; x < glyph.Size; x++)
                Assert.True(Alpha(glyph, x, y) < 96);
        }

        [Fact]
        public void Cache_InvalidatesOnAllVisualInputsAndClearsTheReusedBuffer()
        {
            var glyph = new ScrollGlyphRenderer();
            var b = Still(ScrollFeedbackStyle.Push);
            var c = Still(ScrollFeedbackStyle.DoubleArc);
            const ScrollDirection up = ScrollDirection.Up;
            Assert.True(glyph.Render(b, up, Blue, 3, true));
            var buffer = glyph.Pixels;
            Assert.False(glyph.Render(b, up, Blue, 3, true));
            Assert.True(glyph.Render(c, up, Blue, 3, true));
            Assert.True(glyph.Render(c, up, Blue, 3, false));
            Assert.True(glyph.Render(c, up, Tint, 3, false));
            Assert.True(glyph.Render(c, ScrollDirection.Right, Tint, 3, false));
            Assert.True(glyph.Render(c, ScrollDirection.Right, Tint, 1, false));
            Assert.Same(buffer, glyph.Pixels);
            Assert.True(Pixels(glyph).SequenceEqual(Pixels(Draw(c, false, 1, ScrollDirection.Right, Tint))));
            Assert.False(glyph.Render(c, ScrollDirection.Right, Tint, 1, false));
        }

        [Fact]
        public void WarmCache_HitsAndChangingSpritesAllocateNoManagedBytes()
        {
            var glyph = Draw(Still(ScrollFeedbackStyle.DoubleArc), true, 3);
            var buffer = glyph.Pixels;
            var motion = new ScrollMotionState();
            motion.Begin(ScrollDirection.Up, 18);

            int PaintBatch()
            {
                int changes = 0;
                for (int i = 0; i < 32; i++)
                {
                    if (i % 5 == 0) motion.AddImpulse(60);
                    motion.Advance(1d / 120);
                    var style = i % 2 == 0 ? ScrollFeedbackStyle.Push : ScrollFeedbackStyle.DoubleArc;
                    var shape = motion.Shape(style, 24);
                    var direction = (ScrollDirection)(i % 4);
                    var dpi = 1 + .5 * (i % 3);
                    bool glow = i % 3 != 0;
                    if (glyph.Render(shape, direction, Tint, dpi, glow)) changes++;
                    if (glyph.Render(shape, direction, Tint, dpi, glow)) changes++;
                }
                return changes;
            }

            PaintBatch();
            long before = GC.GetAllocatedBytesForCurrentThread();
            int changed = PaintBatch();
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Equal(32, changed);
            Assert.Same(buffer, glyph.Pixels);
            Assert.Equal(0L, allocated);
        }
    }
}
