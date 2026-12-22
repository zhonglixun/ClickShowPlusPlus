using System;
using System.Drawing;
using System.Runtime.InteropServices;
using Xunit;
using Light = ClickShow.GlowContour.Light;

namespace ClickShow.Tests
{
    // Inspect the same premultiplied pixels that go to the DIB, without creating a window.
    public sealed class GlowFeedbackTests
    {
        private const int Size = 129;
        private const int Center = Size / 2;
        private const int Blue = unchecked((int)0xFF1854CC);
        private static Light Rest => Light.Contact(0, 0, 0, 0, 0);

        private static Color Sample(byte[] pixels, int dx, int dy)
        {
            uint argb = MemoryMarshal.Cast<byte, uint>(pixels.AsSpan())[(Center + dy) * Size + Center + dx];
            return Color.FromArgb(unchecked((int)argb));
        }

        [Fact]
        public void HandoffLiftsTheGlintAndRepeatOnlyDimsTheHalo()
        {
            var ring = new GlowContour(Blue);
            var normal = ring.Draw(Size, 30, 3, 1, Rest);
            var baseColor = Sample(normal, -21, 21);
            var glint = Sample(normal, -12, -27);
            var halo = Sample(normal, 33, 0);
            Assert.Equal(Blue, baseColor.ToArgb());
            Assert.True(glint.R > baseColor.R);
            Assert.True(halo.A > 0);

            var charged = ring.Draw(Size, 30, 3, 1, Light.Contact(0, 0, 0, 1, 0));
            Assert.Same(normal, charged);
            Assert.True(Sample(charged, -12, -27).R > glint.R);
            Assert.Equal(baseColor, Sample(charged, -21, 21));

            var repeat = ring.Draw(Size, 30, 3, 1, Light.Contact(0, 0, 0, -1, 0));
            Assert.Equal(baseColor, Sample(repeat, -21, 21));
            Assert.Equal(glint, Sample(repeat, -12, -27));
            Assert.InRange((int)Sample(repeat, 33, 0).A, 1, halo.A - 1);
        }

        [Fact]
        public void BlueKeepsItsBaseAndBothHueShiftsTravelWithTheGlint()
        {
            var ring = new GlowContour(Blue);
            var start = ring.Draw(Size, 30, 3, 1, Rest);
            var original = Sample(start, -21, 21);
            var violet = Sample(start, 12, 27);
            var cyan = Sample(start, 11, -28);
            Assert.Equal(Blue, original.ToArgb());
            Assert.True(violet.R > original.R && violet.G < original.G);
            Assert.True(cyan.G > original.G && cyan.B > cyan.G);

            // Rotate the light without changing geometry to isolate the material.
            var swept = ring.Draw(Size, 30, 3, 1, Rest.Expand(.5f, .75f));
            Assert.True(Sample(swept, 12, 27).R < violet.R);
            Assert.True(Sample(swept, 11, -28).G > cyan.G);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(115)]
        [InlineData(255)]
        public void RecolorUsesTheSameBufferAndKeepsNeutralColorsNeutral(int grey)
        {
            var ring = new GlowContour(Blue);
            var previous = ring.Draw(Size, 30, 3, 1, Rest);
            ring.SetColor(Color.FromArgb(grey, grey, grey).ToArgb());
            var pixels = ring.Draw(Size, 30, 3, 1, Light.Contact(1, .7f, .5f, 1, 0));
            Assert.Same(previous, pixels);
            foreach (uint pixel in MemoryMarshal.Cast<byte, uint>(pixels.AsSpan()))
            {
                uint r = (pixel >> 16) & 255, g = (pixel >> 8) & 255, b = pixel & 255;
                Assert.True(r == g && g == b && b <= (pixel >> 24));
            }
        }

        [Fact]
        public void ZeroRadiusClearsAPreviousRingAndTinyRadiiStayFinite()
        {
            var ring = new GlowContour(Blue);
            var pixels = ring.Draw(Size, 30, 3, 1, Rest);
            Assert.Same(pixels, ring.Draw(Size, 0, 3, 1, Rest));
            Assert.True(pixels.AsSpan().IndexOfAnyExcept((byte)0) < 0);
            var tiny = ring.Draw(Size, float.Epsilon, 3, 1, Light.Contact(0, 1, 0, 0, 0));
            Assert.True(Sample(tiny, 0, 0).A > 0);
            Assert.Equal(0, Sample(tiny, 30, 0).A);
        }

        [Fact]
        public void GlintMovesWithExpansionAndTheFringeRecedes()
        {
            var ring = new GlowContour(Blue);
            var start = ring.Draw(Size, 30, 3, 1, Rest);
            Assert.True(Sample(start, -12, -27).R > Sample(start, 11, -28).R);
            Assert.True(Sample(start, 34, 0).A > 0);
            var expanded = ring.Draw(Size, 45, 2, 1, Rest.Expand(.5f, .75f));
            Assert.True(Sample(expanded, 17, -42).R > Sample(expanded, -18, -41).R);
            Assert.Equal(0, Sample(expanded, 30, 0).A);
            var end = ring.Draw(Size, 50, 1.15f, 1, Rest.Expand(1, 1));
            Assert.Equal(0, Sample(end, 54, 0).A);
            Assert.InRange((int)Sample(end, 51, 0).A, 1, 254);
        }

        [Fact]
        public void BreathingModulatesBothCoreAndHaloAtTheExistingPeriod()
        {
            var ring = new GlowContour(Blue);
            Light At(double time) => Light.Contact(0, 0,
                (float)NativeClickIndicator.EvaluateBreathingWave(time), 0, 0);
            var low = ring.Draw(Size, 30, 3.4f, 1, At(0));
            var core = Sample(low, 30, 0);
            var halo = Sample(low, 33, 0);
            var high = ring.Draw(Size, 30, 3.4f, 1, At(.9));
            Assert.True(Sample(high, 30, 0).R > core.R);
            Assert.True(Sample(high, 33, 0).A > halo.A);
            Assert.Equal(At(0), At(1.8));
            Assert.Equal(.55, NativeClickIndicator.HoldPose(.9, false).Scale, 6);
        }

        [Theory]
        [InlineData(1, 0)]
        [InlineData(-1, 0)]
        [InlineData(0, 1)]
        [InlineData(0, -1)]
        public void LeadingEdgeIsLongerAndBrighterAndReleaseInheritsIt(int x, int y)
        {
            var ring = new GlowContour(Blue);
            var held = Light.Contact(MathF.Atan2(y, x), 1, .7f, 0, .5f);
            var pixels = ring.Draw(Size, 30, 3.4f, 1, held);
            var tip = Sample(pixels, 36 * x, 36 * y);
            Assert.True(tip.A > Sample(pixels, -36 * x, -36 * y).A);
            Assert.True(tip.R > Sample(pixels, -33 * x, -33 * y).R);
            Assert.Equal(held, held.Expand(0, 0));
            Assert.InRange(held.Expand(.25f, .3f).Stretch, .01f, .99f);
            Assert.Equal(0f, held.Expand(.5f, .9f).Stretch);
        }

        [Theory]
        [InlineData(20, 1)]
        [InlineData(60, 1.25)]
        [InlineData(200, 2)]
        public void DotKeepsTheCenterClearAndUsesPremultipliedUserAlpha(int dip, double dpi)
        {
            using var dot = new HoverDotOverlay();
            dot.SetAppearance("#801854CC", dip, shape: Settings.HoverDotShape.Hollow);
            var classic = dot.GetBitmapKey(dpi);
            dot.SetAppearance("#801854CC", dip, glow: true, shape: Settings.HoverDotShape.Hollow);
            var glow = dot.GetBitmapKey(dpi);
            Assert.Equal(classic with { Glow = true }, glow);
            Assert.NotEqual(classic, glow);
            dot.SetAppearance("#801854CC", dip, shape: Settings.HoverDotShape.Hollow);
            Assert.Equal(classic, dot.GetBitmapKey(dpi));

            var pixels = new uint[glow.Size * glow.Size];
            Array.Fill(pixels, uint.MaxValue);
            HoverDotOverlay.DrawMarker(glow, pixels);
            int center = glow.Size / 2;
            Assert.Equal(0u, pixels[center * glow.Size + center]);
            Assert.Equal(0u, pixels[0]);
            uint peak = 0;
            foreach (uint pixel in pixels)
            {
                uint alpha = pixel >> 24;
                peak = Math.Max(peak, alpha);
                Assert.True((pixel & 255) <= alpha && ((pixel >> 8) & 255) <= alpha
                    && ((pixel >> 16) & 255) <= alpha);
            }
            Assert.InRange(peak, 80u, 128u);
            HoverDotOverlay.DrawMarker(glow with { Argb = 0x001854CC }, pixels);
            Assert.True(pixels.AsSpan().IndexOfAnyExcept(0u) < 0);
        }
    }
}
