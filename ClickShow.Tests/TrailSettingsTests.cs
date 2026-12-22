using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;
using System.Windows.Forms;
using ClickShow.Settings;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class TrailSettingsTests
    {
        [Fact]
        public void PreMorphDefaultsUpgradeButCustomAndExplicitLengthsRoundTrip()
        {
            var loaded = SettingsJson.Parse("""
                {"Light":{"TrailLength":110,"TrailSpeed":1000,"TrailFadeMs":180,"TrailColorMode":"Auto"},
                 "Dark":{"TrailLength":125}}
                """);
            Assert.Equal(160, loaded.Light.TrailLength);
            Assert.Equal(125, loaded.Dark.TrailLength);
            loaded.Light.TrailLength = 110;
            Assert.Equal(110, SettingsJson.Parse(MyJsonConverter.Serialize(loaded)).Light.TrailLength);
        }

        [Fact]
        public void FreshAndResetProfiles_StartWithTrailsOff()
        {
            var setting = new AppSetting();
            AssertDefaults(setting.Light);
            AssertDefaults(setting.Dark);
            ConfigureTrail(setting.Light);
            AssertDefaults(setting.Dark);

            var reset = new AppSetting();
            AssertDefaults(reset.Light);
            AssertDefaults(reset.Dark);
        }

        [Theory]
        [InlineData("{\"EnableClickCircle\":false,\"HoverDotSize\":70}")]
        [InlineData("{\"Light\":{\"IndicatorSize\":140},\"Dark\":{\"IndicatorSize\":180}}")]
        public void LegacyProfiles_KeepTrailsOffWhenFieldsAreMissing(string json)
        {
            var loaded = SettingsJson.Parse(json);
            AssertDefaults(loaded.Light);
            AssertDefaults(loaded.Dark);
            loaded.Dark.EnableTrail = true;
            Assert.True(new EffectStyle(loaded.Dark).Trail.Morph);
            Assert.False(loaded.Light.EnableTrail);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ExplicitOptInSurvivesUpgradeWithoutEnablingTheOtherProfile(bool glow)
        {
            var loaded = SettingsJson.Parse("""
                {"Light":{"EnableTrail":true,"TrailLength":145},"Dark":{"IndicatorSize":180}}
                """);
            loaded.EnableGlow = glow;
            var saved = SettingsJson.Parse(MyJsonConverter.Serialize(loaded));
            var enabled = new EffectStyle(saved.Light, saved.EnableGlow).Trail;
            var disabled = new EffectStyle(saved.Dark, saved.EnableGlow).Trail;
            Assert.True(enabled.Enabled);
            Assert.True(enabled.Morph);
            Assert.Equal(145, enabled.Length);
            Assert.False(disabled.Enabled);
            Assert.False(disabled.Morph);
        }

        [Fact]
        public void TrailMorph_MissingPreferenceDefaultsOnAndOptOutSurvivesDisablingTrail()
        {
            var setting = SettingsJson.Parse("""
                {"Light":{"EnableTrail":true},"Dark":{"EnableTrail":false}}
                """);
            Assert.True(setting.Light.EnableTrail);
            Assert.True(setting.Light.EnableTrailMorph);
            setting.Light.EnableTrailMorph = false;
            Assert.True(setting.Light.EnableTrail);
            setting.Light.EnableTrail = false;

            var loaded = SettingsJson.Parse(MyJsonConverter.Serialize(setting));
            Assert.False(loaded.Light.EnableTrail);
            loaded.Light.EnableTrail = true;
            Assert.False(loaded.Light.EnableTrailMorph);
            Assert.True(loaded.Dark.EnableTrailMorph);
            Assert.False(loaded.Dark.EnableTrail);
        }

        [Fact]
        public void Clone_PreservesCustomAlphaAndIndependentButtonColors()
        {
            var original = new AppearanceSetting();
            ConfigureTrail(original);
            var copy = original.Clone();
            AssertConfigured(copy);

            copy.EnableTrailMorph = true;
            copy.TrailColor = "#80998877";
            copy.MouseButtonSettings[MouseButtons.Left].Color = "#FF123456";
            AssertConfigured(original);
            Assert.NotEqual(original.MouseButtonSettings[MouseButtons.Left].Color,
                copy.MouseButtonSettings[MouseButtons.Left].Color);
        }

        [Fact]
        public void Editing_NotifiesTheRuntimeForEachTrailProperty()
        {
            var profile = new AppearanceSetting { EnableTrail = false };
            var changed = new List<string>();
            profile.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
            ConfigureTrail(profile);
            Assert.Equal(new[] { "EnableTrail", "EnableTrailMorph", "TrailColorMode", "TrailColor",
                "TrailSpeed", "TrailLength", "TrailFadeMs" }, changed);
        }

        [Theory]
        [InlineData("Auto")]
        [InlineData("Accent")]
        [InlineData("Left")]
        [InlineData("Middle")]
        [InlineData("Right")]
        [InlineData("XButton1")]
        [InlineData("XButton2")]
        [InlineData("Custom")]
        public void RoundTrip_PreservesBothProfilesAndLimits(string mode)
        {
            var source = new AppSetting();
            ConfigureTrail(source.Light);
            source.Dark.EnableTrail = false;
            source.Dark.TrailColorMode = mode.ToLowerInvariant();
            source.Dark.TrailColor = "#123456";
            source.Dark.TrailSpeed = 300;
            source.Dark.TrailLength = 30;
            source.Dark.TrailFadeMs = 80;

            var result = SettingsJson.Parse(MyJsonConverter.Serialize(source));
            AssertConfigured(result.Light);
            Assert.False(result.Dark.EnableTrail);
            Assert.True(result.Dark.EnableTrailMorph);
            Assert.Equal(mode, result.Dark.TrailColorMode);
            Assert.Equal("#123456", result.Dark.TrailColor);
            Assert.Equal(300, result.Dark.TrailSpeed);
            Assert.Equal(30, result.Dark.TrailLength);
            Assert.Equal(80, result.Dark.TrailFadeMs);
        }

        [Theory]
        [InlineData("TrailSpeed", "250")]
        [InlineData("TrailSpeed", "1025")]
        [InlineData("TrailSpeed", "2450")]
        [InlineData("TrailLength", "25")]
        [InlineData("TrailLength", "111")]
        [InlineData("TrailLength", "245")]
        [InlineData("TrailFadeMs", "70")]
        [InlineData("TrailFadeMs", "185")]
        [InlineData("TrailFadeMs", "410")]
        [InlineData("TrailColorMode", "\"Blue\"")]
        [InlineData("TrailColorMode", "null")]
        [InlineData("TrailColor", "\"#GG123456\"")]
        [InlineData("TrailColor", "\"#123\"")]
        [InlineData("TrailColor", "null")]
        public void InvalidFields_AreRejectedEvenInADisabledProfile(string field, string rawValue)
        {
            var root = JsonNode.Parse(MyJsonConverter.Serialize(new AppSetting()));
            root["Dark"][field] = JsonNode.Parse(rawValue);
            var error = Assert.Throws<InvalidDataException>(() => SettingsJson.Parse(root.ToJsonString()));
            Assert.Contains("Dark." + field, error.Message);
        }

        private static void ConfigureTrail(AppearanceSetting profile)
        {
            profile.EnableTrail = true;
            profile.EnableTrailMorph = false;
            profile.TrailColorMode = "Custom";
            profile.TrailColor = "#00112233";
            profile.TrailSpeed = 2400;
            profile.TrailLength = 240;
            profile.TrailFadeMs = 400;
        }

        private static void AssertDefaults(AppearanceSetting profile)
        {
            Assert.False(profile.EnableTrail);
            Assert.True(profile.EnableTrailMorph);
            var trail = new EffectStyle(profile).Trail;
            Assert.False(trail.Enabled);
            Assert.False(trail.Morph);
            Assert.Equal("Auto", profile.TrailColorMode);
            Assert.Equal("#FF3B82F6", profile.TrailColor);
            Assert.Equal(1000, profile.TrailSpeed);
            Assert.Equal(160, profile.TrailLength);
            Assert.Equal(180, profile.TrailFadeMs);
        }

        private static void AssertConfigured(AppearanceSetting profile)
        {
            Assert.True(profile.EnableTrail);
            Assert.False(profile.EnableTrailMorph);
            Assert.Equal("Custom", profile.TrailColorMode);
            Assert.Equal("#00112233", profile.TrailColor);
            Assert.Equal(2400, profile.TrailSpeed);
            Assert.Equal(240, profile.TrailLength);
            Assert.Equal(400, profile.TrailFadeMs);
        }
    }
}
