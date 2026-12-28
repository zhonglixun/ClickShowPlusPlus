using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Windows.Media;
using ClickShow.Settings;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class MarkerChoiceTests
    {
        [Theory]
        [InlineData(false, HoverDotEffect.Follow, false)]
        [InlineData(true, HoverDotEffect.Follow, true)]
        [InlineData(false, HoverDotEffect.Glow, true)]
        [InlineData(true, HoverDotEffect.Glow, true)]
        [InlineData(false, HoverDotEffect.Classic, false)]
        [InlineData(true, HoverDotEffect.Classic, false)]
        public void DotCanOverrideEitherGlobalStyleWithoutChangingOtherEffects(
            bool global, HoverDotEffect effect, bool expectedGlow)
        {
            var converter = new EffectSwatchBrushConverter();
            var swatch = converter.Convert(new object[] { "#7F08ACEE", global, effect }, typeof(Brush), null, null);
            var ripple = converter.Convert(new object[] { "#7F08ACEE", global }, typeof(Brush), null, null);
            Assert.Equal(expectedGlow ? typeof(LinearGradientBrush) : typeof(SolidColorBrush), swatch.GetType());
            Assert.Equal(global ? typeof(LinearGradientBrush) : typeof(SolidColorBrush), ripple.GetType());
            foreach (var shape in Enum.GetValues<HoverDotShape>())
            {
                var appearance = new AppearanceSetting
                {
                    EnableHoverDot = true, HoverDotShape = shape, HoverDotEffect = effect,
                    HoverDotFill = "#7F08ACEE", HoverDotSize = 75, ScrollStyle = ScrollFeedbackStyle.DoubleArc
                };
                var style = new EffectStyle(appearance, global);
                Assert.Equal(global, style.Glow);
                Assert.Equal(global, style.Trail.Glow);
                Assert.Equal(ScrollFeedbackStyle.DoubleArc, style.ScrollStyle);
                Assert.Equal(expectedGlow, style.HoverGlow);
                Assert.Equal(shape, style.HoverShape);
                Assert.Equal("#7F08ACEE", style.HoverColor);
                Assert.Equal(75, style.HoverSize);
            }
        }

        [Fact]
        public void FreshAndPreviouslyEnabledProfilesKeepTheirExpectedFill()
        {
            var fresh = new AppSetting();
            foreach (var data in new[] { fresh.Light, fresh.Dark })
            {
                Assert.Equal(HoverDotShape.Solid, data.HoverDotShape);
                Assert.Equal(HoverDotEffect.Follow, data.HoverDotEffect);
            }
            var old = SettingsJson.Parse("""
                {"EnableGlow":true,"Light":{"EnableHoverDot":true,"HoverDotFill":"#517891AB"},
                 "Dark":{"EnableHoverDot":false}}
                """);
            Assert.Equal(HoverDotShape.Hollow, old.Light.HoverDotShape);
            Assert.Equal("#517891AB", old.Light.HoverDotFill);
            Assert.Equal(HoverDotShape.Solid, old.Dark.HoverDotShape);
            Assert.False(old.Dark.EnableHoverDot);
            var classic = SettingsJson.Parse("""{"EnableHoverDot":true,"HoverDotSize":75}""");
            Assert.Equal(HoverDotShape.Solid, classic.Light.HoverDotShape);
            Assert.False(new EffectStyle(classic.Dark, classic.EnableGlow).HoverGlow);
        }

        [Fact]
        public void CloningAndRoundTripPreserveBothIndependentSettings()
        {
            var original = new AppSetting();
            original.Light.EnableHoverDot = true;
            original.Light.HoverDotEffect = HoverDotEffect.Glow;
            original.Dark.HoverDotEffect = HoverDotEffect.Classic;
            original.Dark.HoverDotShape = HoverDotShape.Hollow;
            var clone = original.Dark.Clone();
            Assert.Equal(HoverDotShape.Hollow, clone.HoverDotShape);
            Assert.Equal(HoverDotEffect.Classic, clone.HoverDotEffect);
            var json = MyJsonConverter.Serialize(original);
            using var doc = JsonDocument.Parse(json);
            Assert.Equal("Hollow", doc.RootElement.GetProperty("Dark").GetProperty("HoverDotShape").GetString());
            var roundTrip = SettingsJson.Parse(json);
            Assert.Equal(HoverDotShape.Solid, roundTrip.Light.HoverDotShape);
            Assert.Equal(HoverDotShape.Hollow, roundTrip.Dark.HoverDotShape);
            Assert.Equal(HoverDotEffect.Glow, roundTrip.Light.HoverDotEffect);
            Assert.Equal(HoverDotEffect.Classic, roundTrip.Dark.HoverDotEffect);
        }

        [Fact]
        public void InvalidFutureValuesDoNotDiscardValidSettings()
        {
            var data = SettingsJson.Parse("""
                {"Light":{"HoverDotShape":"Future","HoverDotEffect":100,"HoverDotSize":95},
                 "Dark":{"HoverDotShape":"hollow","HoverDotEffect":"classic"}}
                """);
            Assert.Equal(95, data.Light.HoverDotSize);
            Assert.Equal(HoverDotShape.Solid, data.Light.HoverDotShape);
            Assert.Equal(HoverDotEffect.Follow, data.Light.HoverDotEffect);
            Assert.Equal(HoverDotShape.Hollow, data.Dark.HoverDotShape);
            Assert.Equal(HoverDotEffect.Classic, data.Dark.HoverDotEffect);
        }

        [Theory]
        [InlineData(10, 1)]
        [InlineData(20, 1.25)]
        [InlineData(55, 1.5)]
        [InlineData(60, 1.75)]
        [InlineData(200, 2)]
        public void AllFourCachedSurfacesAreDistinctAndHonorUserAlpha(int size, double dpi)
        {
            using var dot = new HoverDotOverlay();
            var keys = new HashSet<HoverDotOverlay.BitmapKey>();
            var images = new List<uint[]>();
            foreach (var shape in Enum.GetValues<HoverDotShape>())
            foreach (bool glow in new[] {false,true})
            {
                dot.SetAppearance("#801854CC", size, glow, shape);
                var key = dot.GetBitmapKey(dpi);
                Assert.True(keys.Add(key));
                var pixels = new uint[key.Size * key.Size];
                HoverDotOverlay.DrawMarker(key, pixels);
                int center = key.Size / 2;
                Assert.Equal(shape == HoverDotShape.Solid ? 128u : 0u, pixels[center * key.Size + center] >> 24);
                Assert.Equal(0u, pixels[0]);
                int max = 0;
                foreach (uint p in pixels)
                {
                    uint a = p >> 24;
                    Assert.True(a <= 128 && (p & 255) <= a && ((p >> 8) & 255) <= a && ((p >> 16) & 255) <= a);
                    max = Math.Max(max, (int)a);
                }
                Assert.InRange(max, 70, 128);
                foreach (var other in images)
                    Assert.False(pixels.AsSpan().SequenceEqual(other));
                images.Add(pixels);
                var transparent = new uint[pixels.Length];
                Array.Fill(transparent, uint.MaxValue);
                HoverDotOverlay.DrawMarker(key with { Argb = 0 }, transparent);
                Assert.True(transparent.AsSpan().IndexOfAnyExcept(0u) < 0);
            }
        }

        [Fact]
        public void ChangesNotifyExactlyOnceWithoutResettingTheColorOrSize()
        {
            var data = new AppearanceSetting { HoverDotFill = "#4077BB99", HoverDotSize = 75 };
            var changed = new List<string>();
            data.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
            data.HoverDotShape = HoverDotShape.Hollow;
            data.HoverDotShape = HoverDotShape.Hollow;
            data.HoverDotEffect = HoverDotEffect.Classic;
            data.HoverDotEffect = HoverDotEffect.Classic;
            Assert.Equal(new[] { "HoverDotShape", "HoverDotEffect" }, changed);
            Assert.Equal("#4077BB99", data.HoverDotFill);
            Assert.Equal(75, data.HoverDotSize);
        }
    }
}
