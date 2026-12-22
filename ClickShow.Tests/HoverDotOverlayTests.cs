using ClickShow;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class HoverDotOverlayTests
    {
        [Fact]
        public void BitmapKey_ChangesForColorOrAlphaAlone()
        {
            using var dot = new HoverDotOverlay();
            dot.SetAppearance("#FF112233", 60);
            var original = dot.GetBitmapKey(1.5);
            dot.SetAppearance("#FF332211", 60);
            var recolored = dot.GetBitmapKey(1.5);
            Assert.NotEqual(original, recolored);
            Assert.Equal(original.Size, recolored.Size);

            dot.SetAppearance("#80332211", 60);
            Assert.NotEqual(recolored, dot.GetBitmapKey(1.5));
        }

        [Fact]
        public void BitmapKey_NormalizesColorAndRetainsSizeAndDpi()
        {
            using var dot = new HoverDotOverlay();
            dot.SetAppearance("#aabbcc", 60);
            var original = dot.GetBitmapKey(1.5);
            Assert.Equal(90, original.Size);
            Assert.Equal(unchecked((int)0xFFAABBCC), original.Argb);

            dot.Hide();
            dot.SetAppearance("FFAABBCC", 60);
            Assert.Equal(original, dot.GetBitmapKey(1.5));
            dot.SetAppearance("FFAABBCC", 90);
            Assert.NotEqual(original, dot.GetBitmapKey(1.5));
            Assert.NotEqual(original, dot.GetBitmapKey(1));
        }
    }
}
