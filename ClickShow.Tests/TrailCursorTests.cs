using System;
using System.Drawing;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class TrailCursorTests
    {
        // 用普通 ARGB 合成两种底色，故意不保留源 Alpha，模拟 DrawIconEx 的 RGB 结果。
        private static TrailCursorInfo Analyze(Func<int, int, Color> pixel,
            int hotX = 0, int hotY = 0, double dpi = 1, bool allowText = false)
        {
            const int width = 32, height = 24;
            var black = new int[width * height];
            var white = new int[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var color = pixel(x, y);
                int i = y * width + x;
                int r = (color.R * color.A + 127) / 255;
                int g = (color.G * color.A + 127) / 255;
                int b = (color.B * color.A + 127) / 255;
                black[i] = (r << 16) | (g << 8) | b;
                white[i] = black[i] + (255 - color.A) * 0x010101;
            }
            return TrailCursor.Analyze(black, white, width, height, hotX, hotY, dpi,
                allowText: allowText);
        }

        [Fact]
        public void ImageRetainsBothColorsSoftEdgesShadowAndPhysicalHotspot()
        {
            var result = Analyze((x, y) =>
            {
                if (x is >= 4 and <= 11 && y is >= 5 and <= 12)
                    return x < 8 ? Color.FromArgb(224, 64, 32) : Color.FromArgb(18, 119, 238);
                if (x == 12 && y == 7) return Color.FromArgb(128, 255, 128, 0);
                if (x == 13 && y == 8) return Color.FromArgb(32, 0, 0, 0);
                if (x == 25 && y == 20) return Color.Lime;
                return Color.Transparent;
            }, hotX: 3, hotY: 4, dpi: 2);

            var image = Assert.IsType<CursorImage>(result.Image);
            Assert.Equal((32, 24, 3, 4), (image.Width, image.Height, image.HotX, image.HotY));
            Assert.Equal(32 * 24, image.Pixels.Length);
            Assert.Equal(0u, image.Pixels[0]);
            Assert.Equal(0xffe04020u, image.Pixels[5 * 32 + 4]);
            Assert.Equal(0xff1277eeu, image.Pixels[5 * 32 + 11]);
            Assert.Equal(0x80804000u, image.Pixels[7 * 32 + 12]);
            Assert.Equal(0x20000000u, image.Pixels[8 * 32 + 13]);
            Assert.Equal(0xff00ff00u, image.Pixels[20 * 32 + 25]);
            Assert.Equal(8f, result.WidthPx);
        }

        [Fact]
        public void TranslucentCustomSilhouetteKeepsItsOriginalOpacity()
        {
            var result = Analyze((x, y) => x is >= 3 and <= 12 && y is >= 4 and <= 15
                ? Color.FromArgb(96, 255, 0, 255) : Color.Transparent);
            var image = Assert.IsType<CursorImage>(result.Image);
            Assert.Equal(0x60600060u, image.Pixels[4 * 32 + 3]);
            Assert.Equal(0u, image.Pixels[4 * 32 + 2]);
        }

        [Fact]
        public void RecheckReusesUnchangedImageButNeverMutatesPreviouslyPublishedPixels()
        {
            var black = new int[16];
            var white = new int[16];
            Array.Fill(black, unchecked((int)0xff113355));
            Array.Fill(white, 0x00113355);
            var first = TrailCursor.Analyze(black, white, 4, 4, 0, 1).Image;
            Assert.NotNull(first);
            black[0] = 0x55113355; // DIB 的高字节不参与解码。
            var same = TrailCursor.Analyze(black, white, 4, 4, 0, 1, previousImage: first).Image;
            Assert.Same(first, same);
            var moved = TrailCursor.Analyze(black, white, 4, 4, 2, 3, previousImage: first).Image;
            Assert.NotSame(first, moved);
            Assert.Equal((2, 3), (moved.HotX, moved.HotY));

            black[0] = white[0] = 0x00ff0000;
            var changed = TrailCursor.Analyze(black, white, 4, 4, 0, 1, previousImage: first).Image;
            Assert.NotSame(first, changed);
            Assert.Equal(0xffff0000u, changed.Pixels[0]);
            Assert.Equal(0xff113355u, first.Pixels[0]);
        }

        [Theory]
        [InlineData(128, 128, true)]
        [InlineData(129, 32, false)]
        [InlineData(32, 129, false)]
        public void CaptureLimitIsPerAxisAndPreservesOrdinaryTrailAnalysis(int width, int height, bool expected)
        {
            var pixels = new int[width * height];
            Array.Fill(pixels, 0x1020ff);
            var result = TrailCursor.Analyze(pixels, pixels, width, height, 1, 2);
            Assert.True(result.Visible);
            Assert.False(result.Suppress);
            Assert.Equal((float)width, result.WidthPx);
            Assert.Equal(expected, result.Image != null);
        }

        [Theory]
        [InlineData(0xffffff, 0)]
        [InlineData(0x800001, 0x7ffffe)]
        [InlineData(0x002000, 0x808080)]
        [InlineData(0x000000, 0x808081)]
        public void OneUnrecoverablePixelOutsideMainBodyDisablesDeformation(int onBlack, int onWhite)
        {
            var black = new int[64];
            var white = new int[64];
            Array.Fill(white, 0xffffff);
            for (int y = 1; y < 5; y++)
            for (int x = 1; x < 5; x++)
                black[y * 8 + x] = white[y * 8 + x] = 0x0099ee;
            black[63] = onBlack;
            white[63] = onWhite;

            var result = TrailCursor.Analyze(black, white, 8, 8, 1, 1);
            Assert.True(result.Visible);
            Assert.Equal(4f, result.WidthPx);
            Assert.Null(result.Image);
        }

        [Fact]
        public void GrayProbeSeparatesXorFromAnIdenticalBlackWhiteAlphaPair()
        {
            var black = new int[16];
            var white = new int[16];
            var gray = new int[16];
            black[0] = 0x404040;
            white[0] = 0xbfbfbf;
            Assert.Null(TrailCursor.Analyze(black, white, 4, 4, 0, 0).Image);
            gray[0] = 0x808080 ^ 0x404040;
            Assert.Null(TrailCursor.Analyze(black, white, 4, 4, 0, 0, gray: gray).Image);
            gray[0] = 0x808080;
            var image = TrailCursor.Analyze(black, white, 4, 4, 0, 0, gray: gray).Image;
            Assert.Equal(0x80404040u, image.Pixels[0]);
        }

        [Theory]
        [InlineData(0, 1, false)]
        [InlineData(1, 0, false)]
        [InlineData(1, 1, true)]
        [InlineData(2, 1, false)]
        [InlineData(3, 1, false)]
        public void HiddenAndTouchSuppressedCursorsStayHidden(int flags, int handle, bool visible)
        {
            Assert.Equal(visible, TrailCursor.IsVisible(flags, new IntPtr(handle)));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void BodyExcludesPaddingShadowAndBadgeAndUsesInteriorBrightness(bool light)
        {
            var fill = light ? Color.White : Color.Black;
            var outline = light ? Color.Black : Color.White;
            var result = Analyze((x, y) =>
            {
                if (x is >= 5 and <= 13 && y is >= 6 and <= 16)
                    return x is 5 or 13 || y is 6 or 16 ? outline : fill;
                if (x is >= 4 and <= 18 && y is >= 5 and <= 20)
                    return Color.FromArgb(96, 0, 0, 0);
                if (x is 24 or 25 && y is 13 or 14) return Color.Red;
                return Color.Transparent;
            }, hotX: 3, hotY: 4, dpi: 2);

            Assert.True(result.Visible);
            Assert.False(result.Suppress);
            Assert.Equal(9f, result.WidthPx);
            Assert.Equal(6f, result.AnchorX);
            Assert.Equal(7f, result.AnchorY);
            Assert.Null(result.DominantArgb);
            Assert.Equal(light, result.IsLight);
            Assert.Equal(fill.ToArgb(), result.BodyArgb);
        }

        [Fact]
        public void ColorIsUnpremultipliedAndSmallContrastingAccentDoesNotTintIt()
        {
            var result = Analyze((x, y) =>
            {
                if (x is >= 8 and <= 16 && y is >= 4 and <= 12)
                    return x == 8 ? Color.Orange : Color.FromArgb(204, 45, 135, 230);
                return Color.FromArgb(80, 255, 0, 0);
            }, hotX: 17, hotY: 14);

            Assert.Equal<int?>(Color.FromArgb(45, 135, 230).ToArgb(), result.DominantArgb);
            Assert.Equal(9f, result.WidthPx);
            Assert.Equal(-5f, result.AnchorX);
            Assert.Equal(-6f, result.AnchorY);
        }

        [Fact]
        public void AlmostGrayWithOneColoredPixelHasNoDominantHue()
        {
            var result = Analyze((x, y) => x == 8 && y == 7
                ? Color.Magenta : Color.FromArgb(206, 214, 220));
            Assert.True(result.IsLight);
            Assert.Null(result.DominantArgb);
            Assert.Equal(Color.FromArgb(206, 214, 220).ToArgb(), result.BodyArgb);
        }

        [Theory]
        [InlineData(0xffffff)]
        [InlineData(0x000000)]
        [InlineData(0x8e8e8e)]
        [InlineData(0xff4e9d)]
        [InlineData(0x15604a)]
        [InlineData(0xf6e9d4)]
        public void AutoRejectsAContrastingBorderAndPreservesBodyColour(int rgb)
        {
            var fill = Color.FromArgb(rgb | unchecked((int)0xff000000));
            var result = Analyze((x, y) => x is >= 5 and <= 25 && y is >= 4 and <= 19
                ? x is 5 or 25 || y is 4 or 19 ? Color.RoyalBlue : fill
                : Color.Transparent);
            Assert.Equal(fill.ToArgb(), result.BodyArgb);
            var style = new EffectStyle(new Settings.AppearanceSetting(), true, Color.OrangeRed.ToArgb());
            Assert.Equal(rgb, TrailInk.Resolve(style.Trail, result, 1).Core);
        }

        [Fact]
        public void HollowBodyCannotAttachInsideTransparentHole()
        {
            static Color Ring(int x, int y)
            {
                int radius = Math.Max(Math.Abs(x - 10), Math.Abs(y - 10));
                return radius is >= 3 and <= 5 ? Color.Black : Color.Transparent;
            }

            var result = Analyze(Ring, 10, 10);
            Assert.False(result.Suppress);
            Assert.Equal(11f, result.WidthPx);
            Assert.Equal(Color.Black, Ring(10 + (int)result.AnchorX, 10 + (int)result.AnchorY));
        }

        [Fact]
        public void DiagonalArrowStaysConnectedAndRelocatingHotspotOnlyShiftsAnchor()
        {
            static Color Arrow(int x, int y) => (x == 2 && y == 2)
                || (x >= 3 && x <= 10 && y >= x && y <= 15) ? Color.White : Color.Transparent;
            var first = Analyze(Arrow, 2, 2);
            var shifted = Analyze(Arrow, 5, 9);
            Assert.False(first.Suppress);
            Assert.Equal(9f, first.WidthPx);
            Assert.Equal(first.AnchorX - 3, shifted.AnchorX);
            Assert.Equal(first.AnchorY - 7, shifted.AnchorY);
            Assert.Equal(Color.White, Arrow(2 + (int)first.AnchorX, 2 + (int)first.AnchorY));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CustomCrossAndTextBeamAreSuppressed(bool cross)
        {
            var result = Analyze((x, y) =>
            {
                bool stem = x == 10 && y is >= 2 and <= 18;
                bool bar = cross ? y == 10 && x is >= 2 and <= 18
                    : y is 2 or 18 && x is >= 6 and <= 14;
                return stem || bar ? Color.White : Color.Transparent;
            }, 10, 10);
            Assert.True(result.Visible);
            Assert.True(result.Suppress);
            Assert.Null(result.Image);
        }

        [Fact]
        public void TextBeamKeepsCometImageOutsideTextSelection()
        {
            static Color Beam(int x, int y)
            {
                bool stem = x == 10 && y is >= 2 and <= 18;
                bool bars = y is 2 or 18 && x is >= 6 and <= 14;
                return stem || bars ? Color.White : Color.Transparent;
            }

            var selecting = Analyze(Beam, 10, 10);
            Assert.True(selecting.Suppress);
            Assert.False(selecting.IsTextCursor);

            var crossing = Analyze(Beam, 10, 10, allowText: true);
            Assert.True(crossing.Visible);
            Assert.False(crossing.Suppress);
            Assert.True(crossing.IsTextCursor);
            Assert.Equal(9f, crossing.WidthPx);
            var image = Assert.IsType<CursorImage>(crossing.Image);
            Assert.Equal((10, 10), (image.HotX, image.HotY));
            Assert.NotEqual(0u, image.Pixels[10 * 32 + 10]);
        }

        [Fact]
        public void CrosshairStaysSuppressedEvenWhenTextRibbonIsAllowed()
        {
            static Color Cross(int x, int y)
            {
                bool stem = x == 10 && y is >= 2 and <= 18;
                bool bar = y == 10 && x is >= 2 and <= 18;
                return stem || bar ? Color.White : Color.Transparent;
            }

            Assert.True(Analyze(Cross, 10, 10, allowText: true).Suppress);
        }

        [Fact]
        public void DisconnectedCrosshairArmsDoNotBecomeAPointerImage()
        {
            var result = Analyze((x, y) =>
            {
                bool arm = (x == 10 && Math.Abs(y - 10) is >= 3 and <= 8)
                    || (y == 10 && Math.Abs(x - 10) is >= 3 and <= 8);
                return arm ? Color.White : Color.Transparent;
            }, 10, 10);
            Assert.True(result.Suppress);
            Assert.Null(result.Image);
        }

        [Fact]
        public void TransparentImageIsNotMistakenForSamplingFailure()
        {
            var transparent = Analyze((_, _) => Color.Transparent, dpi: 2);
            Assert.False(transparent.Visible);
            Assert.Null(transparent.DominantArgb);
            Assert.Null(transparent.Image);
        }

        [Theory]
        [InlineData(1.0, 12f)]
        [InlineData(1.5, 18f)]
        [InlineData(2.0, 24f)]
        public void UnreadableVisibleCursorFallsBackToHotspotAndScaledWidth(double dpi, float width)
        {
            var missing = TrailCursor.Analyze(Array.Empty<int>(), Array.Empty<int>(), 32, 32, 0, 0, dpi);
            Assert.Equal(new TrailCursorInfo(true, false, width, 0, 0, null, true), missing);
            Assert.Null(missing.Image);
            Assert.Equal(missing, Analyze((_, _) => Color.Black, hotX: 32, dpi: dpi));
            Assert.Equal(missing, Analyze((x, y) => x == 0 && y == 0 ? Color.Black : Color.Transparent, dpi: dpi));
            Assert.Equal(missing, Analyze((_, _) => Color.FromArgb(90, 80, 160, 240), dpi: dpi));
        }

        [Fact]
        public void InvertingMaskKeepsPrecisionShapeButDoesNotInventAColor()
        {
            var black = new int[17 * 17];
            var white = new int[black.Length];
            Array.Fill(white, 0xffffff);
            for (int i = 0; i < black.Length; i++)
            {
                if (i % 17 != 8 && i / 17 != 8) continue;
                black[i] = 0xffffff;
                white[i] = 0;
            }
            Assert.True(TrailCursor.Analyze(black, white, 17, 17, 8, 8).Suppress);
            Array.Fill(black, 0xffffff);
            Array.Clear(white);
            var neutral = TrailCursor.Analyze(black, white, 17, 17, 0, 0);
            Assert.True(neutral.Visible);
            Assert.False(neutral.Suppress);
            Assert.Null(neutral.DominantArgb);
            Assert.Null(neutral.Image);
        }

        [Fact]
        public void DisposedReaderCannotAcquireNewNativeResources()
        {
            var reader = new TrailCursor();
            reader.Dispose();
            reader.Dispose();
            Assert.False(reader.Read(1).Visible);
            Assert.False(reader.Read(2, preview: true).Visible);
        }
    }
}
