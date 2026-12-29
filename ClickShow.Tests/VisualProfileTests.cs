using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;
using System.Windows.Forms;
using ClickShow.Settings;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class VisualProfileTests
    {
        [Fact]
        public void NewAndLegacySettingsKeepTheOriginalEffects()
        {
            foreach (var setting in new[]
            {
                new AppSetting(),
                SettingsJson.Parse("""{"IndicatorSize":150}"""),
                SettingsJson.Parse("""{"Light":{"EnableTrail":true},"Dark":{"EnableHoverDot":true}}""")
            })
            {
                Assert.True(setting.ShowEffectsInCapture);
                Assert.False(setting.HighContrastFeedback);
                Assert.Empty(setting.TargetDisplays);
                Assert.Equal("Ctrl+Alt+1", setting.ToggleShortcut);
                Assert.Equal("Ctrl+Alt+2", setting.PresentationShortcut);
                Assert.False(setting.EnableFocusBeacon);
                Assert.False(setting.FocusFullScreenDim);
                Assert.Equal(FocusActivation.LeftCtrl, setting.FocusActivation);
                Assert.Equal("Ctrl+Alt+3", setting.FocusShortcut);
                Assert.Equal("Silver", setting.FocusColorMode);
                Assert.Equal("", setting.FocusColor);
                Assert.Empty(setting.AppProfiles);
                Assert.Null(setting.PresentationProfile);
                foreach (var appearance in new[] { setting.Light, setting.Dark })
                {
                    Assert.False(appearance.EnableTrailShaping);
                    Assert.False(appearance.AdaptiveHover);
                    Assert.False(appearance.DoubleClickEcho);
                    Assert.Equal(DoubleClickStyle.Chase, appearance.DoubleClickStyle);
                }
            }
        }

        [Fact]
        public void SingleDisplaySettingsMigrateWithoutBroadeningTheSelection()
        {
            var old = new JsonObject { ["IndicatorSize"] = 150, ["targetdisplay"] = "" };
            Assert.Empty(SettingsJson.Parse(old.ToJsonString()).TargetDisplays);
            old["targetdisplay"] = @"\\.\display2";
            Assert.Equal(new[] { @"\\.\display2" }, SettingsJson.Parse(old.ToJsonString()).TargetDisplays);
            old["targetdisplay"] = @"\\.\DISPLAY2;\\.\DISPLAY3";
            Assert.Throws<InvalidDataException>(() => SettingsJson.Parse(old.ToJsonString()));
            old["targetdisplay"] = null;
            Assert.Throws<InvalidDataException>(() => SettingsJson.Parse(old.ToJsonString()));
            old["TargetDisplays"] = new JsonArray(@"\\.\DISPLAY1", @"\\.\DISPLAY3");
            Assert.Equal(new[] { @"\\.\DISPLAY1", @"\\.\DISPLAY3" }, SettingsJson.Parse(old.ToJsonString()).TargetDisplays);
            old["TargetDisplays"] = null;
            Assert.Throws<InvalidDataException>(() => SettingsJson.Parse(old.ToJsonString()));
        }

        [Fact]
        public void OnlyUntouchedPreviewDefaultsAreMigratedOnce()
        {
            var settings = new AppSetting
            {
                ToggleShortcut = "Ctrl+Alt+F8", PresentationShortcut = "Ctrl+Alt+F9", FocusShortcut = "Ctrl+Alt+F10"
            };
            var json = MyJsonConverter.Serialize(settings);
            Assert.Equal(json, MyJsonConverter.Serialize(SettingsJson.Parse(json)));
            var preview = JsonNode.Parse(json).AsObject();
            preview.Remove("FocusColor");
            var upgraded = SettingsJson.Parse(preview.ToJsonString());
            Assert.Equal("Ctrl+Alt+1", upgraded.ToggleShortcut);
            Assert.Equal("Ctrl+Alt+2", upgraded.PresentationShortcut);
            Assert.Equal("Ctrl+Alt+3", upgraded.FocusShortcut);
            foreach (var edited in new[] { "", "Ctrl+Shift+F5" })
            {
                preview["FocusShortcut"] = edited;
                var saved = SettingsJson.Parse(preview.ToJsonString());
                Assert.Equal(edited, saved.FocusShortcut);
                Assert.Equal("Ctrl+Alt+F8", saved.ToggleShortcut);
            }
        }

        [Fact]
        public void NewPropertiesNotifyTheirOwners()
        {
            var changes = new List<string>();
            var setting = new AppSetting();
            var profile = new VisualProfile();
            setting.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
            setting.Light.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
            profile.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

            setting.Light.EnableTrailShaping = true;
            setting.Light.AdaptiveHover = true;
            setting.Light.DoubleClickEcho = true;
            setting.Light.DoubleClickStyle = DoubleClickStyle.Lens;
            setting.Light.DoubleClickStyle = DoubleClickStyle.Lens;
            setting.ShowEffectsInCapture = false;
            setting.ShowEffectsInCapture = false;
            setting.HighContrastFeedback = true;
            setting.TargetDisplays = new[] { @"\\.\DISPLAY1" };
            setting.ToggleShortcut = "";
            setting.PresentationShortcut = "";
            setting.EnableFocusBeacon = true;
            setting.EnableFocusBeacon = true;
            setting.FocusFullScreenDim = true;
            setting.FocusFullScreenDim = true;
            setting.FocusActivation = FocusActivation.RightCtrl;
            setting.FocusActivation = FocusActivation.RightCtrl;
            setting.FocusShortcut = "";
            setting.FocusColorMode = "Left";
            setting.FocusColor = "#EE11AACC";
            setting.AppProfiles = new();
            setting.PresentationProfile = profile;
            profile.Appearance = setting.Light.Clone();
            profile.EnableGlow = true;

            Assert.Equal(new[] { "EnableTrailShaping", "AdaptiveHover", "DoubleClickEcho", "DoubleClickStyle",
                "ShowEffectsInCapture", "HighContrastFeedback", "TargetDisplays", "ToggleShortcut", "PresentationShortcut",
                "EnableFocusBeacon", "FocusFullScreenDim", "FocusActivation", "FocusShortcut", "FocusColorMode", "FocusColor", "AppProfiles", "PresentationProfile", "Appearance", "EnableGlow" }, changes);
        }

        [Fact]
        public void SettingsCloneAndRoundTripKeepIndependentProfilesAndDisabledShortcuts()
        {
            var source = new AppSetting
            {
                ShowEffectsInCapture = false,
                HighContrastFeedback = true, TargetDisplays = new[] { @"\\.\DISPLAY1", @"\\.\DISPLAY12" },
                EnableFocusBeacon = true, FocusFullScreenDim = true, FocusActivation = FocusActivation.Shake,
                ToggleShortcut = "", PresentationShortcut = "Ctrl+Shift+P", FocusShortcut = "", FocusColor = "#8010A0FF"
            };
            source.Dark.EnableTrailShaping = source.Dark.AdaptiveHover = source.Dark.DoubleClickEcho = true;
            source.Dark.DoubleClickStyle = DoubleClickStyle.Bloom;
            source.PresentationProfile = VisualProfile.Capture(source.Dark, false);
            source.AppProfiles["My App.EXE"] = source.PresentationProfile;
            var json = MyJsonConverter.Serialize(source);

            foreach (var copy in new[] { source.Clone(), SettingsJson.Parse(json) })
            {
                Assert.Equal(json, MyJsonConverter.Serialize(copy));
                Assert.False(copy.ShowEffectsInCapture);
                Assert.True(copy.FocusFullScreenDim);
                Assert.NotSame(source.TargetDisplays, copy.TargetDisplays);
                Assert.NotSame(source.AppProfiles, copy.AppProfiles);
                var app = copy.AppProfiles["my app.exe"];
                Assert.NotSame(source.PresentationProfile, copy.PresentationProfile);
                Assert.NotSame(copy.PresentationProfile, app);
                app.Appearance.MouseButtonSettings[MouseButtons.Left].Color = "#123456";
                Assert.NotEqual("#123456", copy.PresentationProfile.Appearance.MouseButtonSettings[MouseButtons.Left].Color);
                Assert.NotEqual("#123456", source.AppProfiles["MY APP.EXE"].Appearance.MouseButtonSettings[MouseButtons.Left].Color);
            }
        }

        [Fact]
        public void LegacyFocusTintAndSavedCustomColorSurviveChangingSources()
        {
            var old = JsonNode.Parse(MyJsonConverter.Serialize(new AppSetting()));
            old.AsObject().Remove("FocusColorMode");
            Assert.Equal("Silver", SettingsJson.Parse(old.ToJsonString()).FocusColorMode);
            old["FocusColor"] = "#80112233";
            var setting = SettingsJson.Parse(old.ToJsonString());
            Assert.Equal("Custom", setting.FocusColorMode);
            foreach (var mode in new[] { "Silver", "Left", "Middle", "Right", "XButton1", "XButton2", "Accent", "Custom" })
            {
                setting.FocusColorMode = mode.ToLowerInvariant();
                Assert.Equal(mode, setting.FocusColorMode);
                var restored = SettingsJson.Parse(MyJsonConverter.Serialize(setting)).Clone();
                Assert.Equal(mode, restored.FocusColorMode);
                Assert.Equal("#80112233", restored.FocusColor);
            }
        }

        [Fact]
        public void VisualExchangeOnlyCarriesAnIndependentAppearanceAndGlow()
        {
            var appearance = new AppearanceSetting
            {
                EnableTrailShaping = true, AdaptiveHover = true, DoubleClickEcho = true,
                DoubleClickStyle = DoubleClickStyle.Lens,
                HoverDotShape = HoverDotShape.Hollow, HoverDotEffect = HoverDotEffect.Glow,
                ScrollStyle = ScrollFeedbackStyle.DoubleArc, TrailColor = "#00112233",
                IndicatorSize = 215, RippleDurationMs = 625
            };
            appearance.MouseButtonSettings[MouseButtons.Left] = new ButtonSetting(false, "#AABBCC");
            var profile = VisualProfile.Capture(appearance, true);
            var json = profile.Export();
            var root = JsonNode.Parse(json).AsObject();
            Assert.Equal(2, root.Count);
            Assert.True(root["EnableGlow"].GetValue<bool>());
            Assert.True(JsonNode.DeepEquals(JsonNode.Parse(MyJsonConverter.Serialize(appearance)), root["Appearance"]));
            Assert.Throws<InvalidDataException>(() => SettingsJson.Parse(json));

            var clone = profile.Clone();
            var imported = VisualProfile.Import(json);
            appearance.MouseButtonSettings[MouseButtons.Left].Color = "#123456";
            Assert.Equal(json, profile.Export());
            profile.Appearance.MouseButtonSettings[MouseButtons.Left].IsEnabled = true;
            Assert.Equal(json, clone.Export());
            Assert.Equal(json, imported.Export());
        }

        [Theory]
        [InlineData(null)]
        [InlineData("Layered")]
        public void TrialProfilesUseChaseWithoutChangingTheSwitchOrOtherPreferences(string oldStyle)
        {
            var profile = JsonNode.Parse(VisualProfile.Capture(new AppearanceSetting
            {
                DoubleClickEcho = true, RippleDurationMs = 555
            }, true).Export());
            if (oldStyle == null) profile["Appearance"].AsObject().Remove("DoubleClickStyle");
            else profile["Appearance"]["DoubleClickStyle"] = oldStyle;
            var settings = JsonNode.Parse(MyJsonConverter.Serialize(new AppSetting()));
            settings["PresentationProfile"] = profile.DeepClone();
            settings["AppProfiles"]["app.exe"] = profile.DeepClone();
            settings["Light"]["DoubleClickStyle"] = "Future";
            settings["Dark"]["DoubleClickStyle"] = "Layered";
            var migrated = SettingsJson.Parse(settings.ToJsonString());
            Assert.Equal(DoubleClickStyle.Chase, migrated.Light.DoubleClickStyle);
            Assert.Equal(DoubleClickStyle.Chase, migrated.Dark.DoubleClickStyle);
            Assert.False(migrated.Dark.DoubleClickEcho);
            foreach (var saved in new[] { migrated.PresentationProfile, migrated.AppProfiles["app.exe"],
                         VisualProfile.Import(profile.ToJsonString()) })
            {
                Assert.True(saved.Appearance.DoubleClickEcho);
                Assert.Equal(555, saved.Appearance.RippleDurationMs);
                Assert.Equal(DoubleClickStyle.Chase, saved.Appearance.DoubleClickStyle);
                Assert.DoesNotContain("Layered", saved.Export());
            }
        }

        [Fact]
        public void OnlyTheThreeChosenStylesRemainWithStableTrialIds()
        {
            var choices = new[] { DoubleClickStyle.Chase, DoubleClickStyle.Bloom, DoubleClickStyle.Lens };
            Assert.Equal(choices, Enum.GetValues<DoubleClickStyle>());
            for (int i = 0; i < choices.Length; i++)
            {
                var source = SettingsJson.Parse("{\"Light\":{\"DoubleClickStyle\":" + (i + 1) +
                    "},\"Dark\":{\"DoubleClickStyle\":0}}");
                Assert.Equal(choices[i], source.Light.DoubleClickStyle);
                Assert.Equal(DoubleClickStyle.Chase, source.Dark.DoubleClickStyle);
            }
        }

        [Fact]
        public void VisualImportRejectsMixedIncompleteAndCorruptContent()
        {
            var json = VisualProfile.Capture(new AppearanceSetting(), false).Export();
            foreach (var invalid in new[] { null, "{", "null", "[]", "{}", MyJsonConverter.Serialize(new AppSetting()),
                         json.Insert(1, "\"EnableGlow\":true,") })
                Assert.Throws<InvalidDataException>(() => VisualProfile.Import(invalid));

            Reject(root => root.Remove("EnableGlow"));
            Reject(root => root["Language"] = "zh-CN");
            Reject(root => root["AppProfiles"] = new JsonObject());
            Reject(root => root["TargetDisplays"] = new JsonArray());
            Reject(root => root["ShowEffectsInCapture"] = false);
            Reject(root => root["ToggleShortcut"] = "");
            Reject(root => root["FocusColor"] = "#FF000000");
            Reject(root => root["FocusColorMode"] = "Right");
            Reject(root => root["Appearance"]["HighContrastFeedback"] = true);
            Reject(root => root["Appearance"].AsObject().Remove("TrailSpeed"));
            Reject(root => root["Appearance"]["ScrollStyle"] = "FutureStyle");
            Reject(root => root["Appearance"]["DoubleClickStyle"] = "Unknown");
            Reject(root => root["Appearance"]["DoubleClickStyle"] = null);
            Reject(root => root["Appearance"]["HoverDotShape"] = 99);
            Reject(root => root["Appearance"]["HoverDotEffect"] = null);
            Reject(root => root["Appearance"]["TrailLength"] = 111);
            Reject(root => root["Appearance"]["RippleDurationMs"] = 801);
            Reject(root => root["Appearance"]["MouseButtonSettings"]["Left"]["Color"] = "#12345Z");
            Reject(root => root["Appearance"]["MouseButtonSettings"]["Left"]["Language"] = "en-US");
            Reject(root => root["Appearance"]["MouseButtonSettings"]["Left"].AsObject().Remove("IsEnabled"));
            Reject(root => root["Appearance"]["MouseButtonSettings"].AsObject().Remove("Right"));

            void Reject(Action<JsonObject> change)
            {
                var root = JsonNode.Parse(json).AsObject();
                change(root);
                Assert.Throws<InvalidDataException>(() => VisualProfile.Import(root.ToJsonString()));
            }
        }

        [Fact]
        public void FullSettingsAndExportValidateInactiveProfilesToo()
        {
            var profile = new VisualProfile();
            var setting = new AppSetting { PresentationProfile = profile };
            setting.AppProfiles["test.exe"] = profile.Clone();
            var root = JsonNode.Parse(MyJsonConverter.Serialize(setting));
            root["PresentationProfile"]["Appearance"]["ScrollStyle"] = "Unknown";
            Assert.Throws<InvalidDataException>(() => SettingsJson.Parse(root.ToJsonString()));
            root["PresentationProfile"] = null;
            root["AppProfiles"]["test.exe"]["Language"] = "en-US";
            Assert.Throws<InvalidDataException>(() => SettingsJson.Parse(root.ToJsonString()));

            profile.Appearance.IndicatorSize = double.NaN;
            Assert.Throws<InvalidDataException>(() => profile.Export());
            Assert.Throws<InvalidDataException>(() => SettingsStore.Validate(setting));
            setting.PresentationProfile = null;
            setting.AppProfiles["test.exe"].Appearance = null;
            Assert.Throws<InvalidDataException>(() => SettingsStore.Validate(setting));
        }

        [Fact]
        public void GlobalSettingsRejectNullOversizedAndUnsafeValues()
        {
            SettingsStore.Validate(new AppSetting { ToggleShortcut = new string('x', 64) });
            Reject(s => s.ToggleShortcut = null);
            Reject(s => s.PresentationShortcut = null);
            Reject(s => s.FocusActivation = (FocusActivation)99);
            Reject(s => s.FocusShortcut = null);
            Reject(s => s.FocusColor = null);
            Reject(s => s.FocusColor = "#11XYDD");
            foreach (var invalid in new[] { null, "", "Custom", "Auto", "XButton3", "None", "1048576", "Left, Right" })
                Reject(s => s.FocusColorMode = invalid);
            Reject(s => s.ToggleShortcut = new string('x', 65));
            Reject(s => s.PresentationShortcut = new string('x', 65));
            Reject(s => s.FocusShortcut = new string('x', 65));
            Reject(s => s.TargetDisplays = null);
            Reject(s => s.TargetDisplays = new string[] { null });
            Reject(s => s.TargetDisplays = new[] { "" });
            Reject(s => s.TargetDisplays = new[] { @"\\.\DISPLAY1", @"\\.\DISPLAY1\bad" });
            Reject(s => s.TargetDisplays = new[] { @"\\.\DISPLAY1", @"\\.\display1" });
            Reject(s => s.AppProfiles = null);
            Reject(s => s.AppProfiles["app.exe"] = null);
            Reject(s => s.AppProfiles[@"..\app.exe"] = new VisualProfile());
            Reject(s => s.AppProfiles["app"] = new VisualProfile());
            Reject(s => s.AppProfiles[" .exe"] = new VisualProfile());

            static void Reject(Action<AppSetting> change)
            {
                var setting = new AppSetting();
                change(setting);
                Assert.Throws<InvalidDataException>(() => SettingsStore.Validate(setting));
            }
        }
    }
}
