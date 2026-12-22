using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Windows.Data;
using ClickShow.Settings;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class WheelStyleSettingsTests
    {
        [Fact]
        public void FreshAndResetProfilesStartAtPushAndClonesAreIndependent()
        {
            var fresh = new AppSetting();
            Assert.Equal(ScrollFeedbackStyle.Push, fresh.Light.ScrollStyle);
            Assert.Equal(ScrollFeedbackStyle.Push, fresh.Dark.ScrollStyle);

            fresh.Light.ScrollStyle = ScrollFeedbackStyle.DoubleArc;
            var cloned = AppSetting.FromSingleAppearance(fresh.Light);
            Assert.Equal(ScrollFeedbackStyle.DoubleArc, cloned.Light.ScrollStyle);
            Assert.Equal(ScrollFeedbackStyle.DoubleArc, cloned.Dark.ScrollStyle);
            cloned.Light.ScrollStyle = ScrollFeedbackStyle.Push;
            Assert.Equal(ScrollFeedbackStyle.DoubleArc, cloned.Dark.ScrollStyle);
            Assert.Equal(ScrollFeedbackStyle.Push, fresh.Dark.ScrollStyle);
        }

        [Fact]
        public void MissingStyleDoesNotEnableScrollOrChangeTheLegacyTravel()
        {
            var single = SettingsJson.Parse("""{"IndicatorSize":150}""");
            Assert.Equal(ScrollFeedbackStyle.Push, single.Light.ScrollStyle);
            Assert.Equal(ScrollFeedbackStyle.Push, single.Dark.ScrollStyle);
            Assert.False(single.Light.EnableScrollFeedback);
            Assert.False(single.Dark.EnableScrollFeedback);

            var dual = SettingsJson.Parse("""
                {"Light":{"EnableScrollFeedback":true,"ScrollDownDistance":21},
                 "Dark":{"EnableScrollFeedback":false,"ScrollUpDistance":14}}
                """);
            Assert.Equal(ScrollFeedbackStyle.Push, dual.Light.ScrollStyle);
            Assert.Equal(ScrollFeedbackStyle.Push, dual.Dark.ScrollStyle);
            Assert.True(dual.Light.EnableScrollFeedback);
            Assert.False(dual.Dark.EnableScrollFeedback);
            Assert.Equal(21, dual.Light.ScrollTravelDistance);
            Assert.Equal(14, dual.Dark.ScrollTravelDistance);
        }

        [Fact]
        public void ExportAndImportKeepEachStyleEvenWhenFeedbackIsDisabled()
        {
            var source = new AppSetting { EnableGlow = false };
            source.Dark.ScrollStyle = ScrollFeedbackStyle.DoubleArc;
            source.Dark.EnableScrollFeedback = false;
            source.Dark.ScrollTravelDistance = 26;
            SettingsStore.Validate(source);
            string json = MyJsonConverter.Serialize(source);
            using var doc = JsonDocument.Parse(json);
            Assert.Equal("Push", doc.RootElement.GetProperty("Light").GetProperty("ScrollStyle").GetString());
            Assert.Equal("DoubleArc", doc.RootElement.GetProperty("Dark").GetProperty("ScrollStyle").GetString());

            var imported = SettingsJson.Parse(json);
            Assert.Equal(ScrollFeedbackStyle.Push, imported.Light.ScrollStyle);
            Assert.Equal(ScrollFeedbackStyle.DoubleArc, imported.Dark.ScrollStyle);
            Assert.False(imported.Dark.EnableScrollFeedback);
            Assert.Equal(26, imported.Dark.ScrollTravelDistance);
            Assert.False(imported.EnableGlow);
        }

        [Theory]
        [InlineData("\"FutureStyle\"")]
        [InlineData("77")]
        [InlineData("-1")]
        [InlineData("null")]
        [InlineData("{\"future\":[1,2]}")]
        public void UnknownStyleFallsBackOnlyInTheAffectedProfile(string raw)
        {
            var settings = SettingsJson.Parse($$$"""
                {"Light":{"ScrollStyle":{{{raw}}},"ScrollTravelDistance":22},
                 "Dark":{"ScrollStyle":"doublearc","EnableScrollFeedback":true}}
                """);
            Assert.Equal(ScrollFeedbackStyle.Push, settings.Light.ScrollStyle);
            Assert.Equal(22, settings.Light.ScrollTravelDistance);
            Assert.Equal(ScrollFeedbackStyle.DoubleArc, settings.Dark.ScrollStyle);
            Assert.True(settings.Dark.EnableScrollFeedback);
        }

        [Fact]
        public void OnlyAnActualStyleChangeNotifiesTheRendererAndSaveHandler()
        {
            var appearance = new AppearanceSetting();
            var changes = new List<string>();
            appearance.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
            appearance.ScrollStyle = ScrollFeedbackStyle.DoubleArc;
            appearance.ScrollStyle = ScrollFeedbackStyle.DoubleArc;
            Assert.Equal(nameof(AppearanceSetting.ScrollStyle), Assert.Single(changes));

            changes.Clear();
            appearance.ScrollStyle = (ScrollFeedbackStyle)99;
            Assert.Equal(ScrollFeedbackStyle.Push, appearance.ScrollStyle);
            Assert.Equal(nameof(AppearanceSetting.ScrollStyle), Assert.Single(changes));
        }

        [Fact]
        public void UncheckingThePreviousSegmentNeverWritesBackToTheProfile()
        {
            var converter = new EnumSelectionConverter();
            var culture = CultureInfo.InvariantCulture;
            var type = typeof(ScrollFeedbackStyle);
            foreach (var choice in new[] { ScrollFeedbackStyle.Push, ScrollFeedbackStyle.DoubleArc })
            {
                Assert.Equal(true, converter.Convert(choice, typeof(bool?), choice, culture));
                Assert.Equal(choice, converter.ConvertBack(true, type, choice, culture));
                Assert.Same(Binding.DoNothing, converter.ConvertBack(false, type, choice, culture));
                Assert.Same(Binding.DoNothing, converter.ConvertBack(null, type, choice, culture));
            }
        }
    }
}
