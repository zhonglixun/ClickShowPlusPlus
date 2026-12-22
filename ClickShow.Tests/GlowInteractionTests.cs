using System.Drawing;
using ClickShow.Settings;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class GlowInteractionTests
    {
        [Fact]
        public void OneStyleSwitchSelectsTheTrailMaterialWithoutChangingSettings()
        {
            var appearance = new AppearanceSetting { EnableTrail = true };
            var classic = new EffectStyle(appearance, false).Trail;
            var glow = new EffectStyle(appearance, true).Trail;
            Assert.True(glow.Glow);
            Assert.Equal(classic, glow with { Glow = false });
        }

        [Theory]
        [InlineData(30, 1)]
        [InlineData(60, 1.25)]
        [InlineData(120, 1.5)]
        [InlineData(180, 2)]
        [InlineData(240, 3)]
        public void CometDimsDotAndHandsOffToClickWithoutAnIdleFrameLoop(int fps, double dpi)
        {
            var response = new GlowInteraction();
            var other = new GlowInteraction();
            var point = new Point(30, 70);
            Assert.Equal(255, response.Dot(point, dpi, 0, 0, out bool moving));
            Assert.False(moving);
            byte opacity = 0;
            for (int i = 1; i <= fps; i++)
                opacity = response.Dot(point, dpi, i / (double)fps, 1, out moving);
            Assert.InRange(opacity, 50, 75);
            Assert.Equal(.94f, response.Contact(point, dpi, 1, .94f));
            Assert.Equal(255, other.Dot(point, dpi, 1, 0, out moving));
            Assert.False(moving);
            for (int i = 1; i <= fps; i++)
                opacity = response.Dot(point, dpi, 1 + i / (double)fps, 0, out moving);
            Assert.Equal(255, opacity);
            Assert.False(moving);
        }

        [Fact]
        public void RepeatAttenuationIsLocalAndClearedByStyleChanges()
        {
            var response = new GlowInteraction();
            var p = new Point(45, 55);
            Assert.Equal(0, response.Contact(p, 2, 1, 0));
            Assert.True(response.Contact(new Point(85, 55), 2, 1.05, 0) < 0);
            Assert.Equal(0, response.Contact(p, 1, 1.10, 0));
            response.Reset();
            Assert.Equal(0, response.Contact(p, 1, 1.12, 0));
        }
    }
}
