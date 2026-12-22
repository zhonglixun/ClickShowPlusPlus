using System;
using System.Drawing;
using System.Runtime.InteropServices;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class CursorLandingTests
    {
        private static readonly Point Tip = new(-128, 60);
        private static readonly Rectangle Clip = new(-1920, 0, 1920, 1080);
        private static readonly CursorImage Image = new(3, 2, 1, 1, new uint[]
        {
            0, 0xff050505, 0x40101010, 0xffaaaaaa, 0xffeeeeee, 0x80808080
        });

        [Fact]
        public void OnlyStationaryCursorOnSameTargetCanKeepTheLastFrame()
        {
            var root = new IntPtr(12);
            var foreground = new IntPtr(34);
            var landing = new CursorLanding(Tip, new IntPtr(45), root, foreground, Image);
            Assert.True(landing.Matches(Tip, root, foreground, true, default));
            Assert.True(landing.Matches(Tip, root, foreground, true, new[] { new TrailSample(Tip, 1) }));
            var move = new Point(Tip.X + 1, Tip.Y);
            Assert.False(landing.Matches(move, root, foreground, true, default));
            Assert.False(landing.Matches(Tip, root, foreground, true,
                new[] { new TrailSample(move, 1), new TrailSample(Tip, 1.01) }));
            Assert.False(landing.Matches(Tip, foreground, foreground, true, default));
            Assert.False(landing.Matches(Tip, root, root, true, default));
            Assert.False(landing.Matches(Tip, root, foreground, false, default));
            Assert.False(default(CursorLanding).Matches(Tip, root, foreground, true, default));
        }

        [Fact]
        public void LastFrameHasExactOriginalPixelsAtTheActualHotspot()
        {
            var surface = new TrailSurface();
            Assert.True(surface.DrawRestingCursor(Image, Tip, Clip, false));
            Assert.Equal(new Rectangle(Tip.X - 1, Tip.Y - 1, 3, 2), surface.Bounds);
            var pixels = MemoryMarshal.Cast<byte, uint>(surface.Pixels.AsSpan());
            Assert.True(pixels[..6].SequenceEqual(Image.Pixels));
            Assert.True(surface.DrawRestingCursor(Image, Tip, new Rectangle(Tip.X, Tip.Y, 2, 1), false));
            Assert.Equal(Tip, surface.Bounds.Location);
            Assert.True(pixels[..2].SequenceEqual(Image.Pixels.AsSpan(4, 2)));
            Assert.False(surface.DrawRestingCursor(Image, Tip, Rectangle.Empty, false));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void RibbonFadesUnderTheCursorWithoutDimmingIt(bool glow)
        {
            var surface = new TrailSurface();
            var path = new TrailVertex[] { new(Tip.X, Tip.Y, 0), new(Tip.X - 90, Tip.Y, 1) };
            var ink = new TrailInk(0x0088ee, unchecked((int)0xff0088ee), 11, false, glow);
            foreach (float alpha in new[] { 1f, .25f, .01f, 0f })
            {
                surface.Draw(path, ink, 0, 0, Clip, alpha);
                var pixels = MemoryMarshal.Cast<byte, uint>(surface.Pixels.AsSpan());
                var b = surface.Bounds;
                int index = (Tip.Y - b.Y) * b.Width + Tip.X - b.X;
                uint behind = pixels[index - b.Width - 1];
                uint underShadow = pixels[index + 1];
                Assert.True(surface.DrawRestingCursor(Image, Tip, Clip, true));
                Assert.Equal(Image.Pixels[4], pixels[index]);
                Assert.Equal(behind, pixels[index - b.Width - 1]);
                Assert.Equal(128 + ((underShadow >> 24) * 127 + 127) / 255, pixels[index + 1] >> 24);
            }
        }
    }
}
