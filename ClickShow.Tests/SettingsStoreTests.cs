using System;
using System.IO;
using System.Text.Json.Nodes;
using System.Windows.Forms;
using ClickShow.Settings;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class SettingsStoreTests
    {
        [Fact]
        public void SaveAndLoad_RoundTripsNewAppearanceFields()
        {
            var directory = TestPaths.TempDirectory(nameof(SaveAndLoad_RoundTripsNewAppearanceFields));
            try
            {
                var path = Path.Combine(directory, "setting.json");
                var source = NewDistinctSetting();

                SettingsStore.SaveToPath(source, path);
                var loaded = SettingsStore.LoadFromPath(path, null, out var notice);

                Assert.Null(notice);
                Assert.Equal(source.Language, loaded.Language);
                Assert.Equal(source.UiThemeMode, loaded.UiThemeMode);
                Assert.Equal(source.AccentColor, loaded.AccentColor);
                Assert.Equal(source.CustomAccentColor, loaded.CustomAccentColor);
                Assert.Equal(source.Light.ScrollFeedbackColorMode, loaded.Light.ScrollFeedbackColorMode);
                Assert.Equal(source.Light.ScrollFeedbackColor, loaded.Light.ScrollFeedbackColor);
                Assert.Equal(source.Light.ScrollTravelDistance, loaded.Light.ScrollTravelDistance);
                Assert.Equal(source.Dark.EnableScrollFeedback, loaded.Dark.EnableScrollFeedback);
                Assert.False(loaded.Light.EnableHoldInertia);
                Assert.Equal(source.Light.MouseButtonSettings[MouseButtons.Left].Color,
                    loaded.Light.MouseButtonSettings[MouseButtons.Left].Color);
                Assert.Equal(new[] { "obs64.exe" }, loaded.SilentWhitelist);
                Assert.False(File.Exists(path + ".tmp"));
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        [Fact]
        public void CorruptPrimary_RecoversLastAtomicBackup()
        {
            var directory = TestPaths.TempDirectory(nameof(CorruptPrimary_RecoversLastAtomicBackup));
            try
            {
                var path = Path.Combine(directory, "setting.json");
                var first = new AppSetting { Language = "en-US" };
                var second = new AppSetting { Language = "zh-CN", FrameRate = 90 };
                SettingsStore.SaveToPath(first, path);
                SettingsStore.SaveToPath(second, path);
                var backup = File.ReadAllText(path + ".bak");

                File.WriteAllText(path, "{ broken json");
                var loaded = SettingsStore.LoadFromPath(path, null, out var notice);

                Assert.Equal("en-US", loaded.Language);
                Assert.False(string.IsNullOrWhiteSpace(notice));
                Assert.Equal(backup, File.ReadAllText(path + ".bak"));
                Assert.Equal(backup, File.ReadAllText(path));
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        [Fact]
        public void Import_LegacyV2_MigratesCommonScrollTravelAndKeepsNewFields()
        {
            var directory = TestPaths.TempDirectory(nameof(Import_LegacyV2_MigratesCommonScrollTravelAndKeepsNewFields));
            try
            {
                var sourcePath = Path.Combine(directory, "source.json");
                var importPath = Path.Combine(directory, "legacy.json");
                SettingsStore.SaveToPath(NewDistinctSetting(), sourcePath);
                var root = JsonNode.Parse(File.ReadAllText(sourcePath)).AsObject();
                var light = root["Light"].AsObject();
                var dark = root["Dark"].AsObject();
                light.Remove("ScrollTravelDistance");
                light.Remove("EnableScrollFeedback");
                light["ScrollDownDistance"] = 22;
                dark.Remove("ScrollTravelDistance");
                dark.Remove("EnableScrollFeedback");
                dark["ScrollUpDistance"] = 19;
                File.WriteAllText(importPath, root.ToJsonString());

                var imported = SettingsStore.ImportFrom(importPath);

                Assert.False(imported.Light.EnableScrollFeedback);
                Assert.False(imported.Dark.EnableScrollFeedback);
                Assert.Equal(22, imported.Light.ScrollTravelDistance);
                Assert.Equal(19, imported.Dark.ScrollTravelDistance);
                Assert.Equal("Custom", imported.Light.ScrollFeedbackColorMode);
                Assert.Equal("#FF2468AC", imported.Light.ScrollFeedbackColor);
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        [Fact]
        public void SaveAndLoad_RepeatedWritesDoNotLeaveTemporaryOrCorruptFiles()
        {
            var directory = TestPaths.TempDirectory(nameof(SaveAndLoad_RepeatedWritesDoNotLeaveTemporaryOrCorruptFiles));
            try
            {
                var path = Path.Combine(directory, "setting.json");
                var setting = new AppSetting();
                for (var i = 0; i < 250; i++)
                {
                    setting.FrameRate = i % 2 == 0 ? 60 : 120;
                    SettingsStore.SaveToPath(setting, path);
                    Assert.True(File.Exists(path));
                    Assert.False(File.Exists(path + ".tmp"));
                }

                var loaded = SettingsStore.LoadFromPath(path, null, out var notice);
                Assert.Null(notice);
                Assert.Equal(120, loaded.FrameRate);
                Assert.NotNull(JsonNode.Parse(File.ReadAllText(path)));
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        [Fact]
        public void Validate_RejectsUnsafeValuesInEitherProfileBeforeReplacement()
        {
            SettingsStore.Validate(new AppSetting());
            Assert.Throws<ArgumentNullException>(() => SettingsStore.Validate(null));

            Reject(s => s.Dark = null, "Dark");
            Reject(s => s.Light.MouseButtonSettings = null, "Light.MouseButtonSettings");
            Reject(s => s.Dark.MouseButtonSettings.Remove(MouseButtons.XButton2), "Dark.MouseButtonSettings");
            Reject(s => s.Light.MouseButtonSettings[MouseButtons.Right] = null, "Light.MouseButtonSettings.Right");
            Reject(s => s.Dark.MouseButtonSettings[MouseButtons.Left].Color = "#FF00000G", "Left.Color");
            Reject(s => s.Light.HoverDotFill = null, "HoverDotFill");
            Reject(s => s.Dark.ScrollFeedbackColor = " ", "ScrollFeedbackColor");
            Reject(s => s.CustomAccentColor = "#12345", "CustomAccentColor");
            Reject(s => s.Light.IndicatorSize = double.NaN, "IndicatorSize");
            Reject(s => s.Dark.HoverDotSize = -1, "HoverDotSize");
            Reject(s => s.Light.RippleDurationMs = double.PositiveInfinity, "RippleDurationMs");
            Reject(s => s.Dark.ScrollTravelDistance = int.MaxValue, "ScrollTravelDistance");
            Reject(s => s.FrameRate = 1000000, "FrameRate");
            Reject(s => s.WindowWidth = double.MaxValue, "WindowWidth");
            Reject(s => s.WindowHeight = double.NaN, "WindowHeight");
            Reject(s => s.ProfileMode = (ProfileMode)100, "ProfileMode");
            Reject(s => s.UiThemeMode = (UiThemeMode)(-1), "UiThemeMode");
            Reject(s => s.SilentProcesses = null, "SilentProcesses");
            Reject(s => s.SilentProcesses.Add(null), "SilentProcesses[0]");
            Reject(s => s.SilentProcesses.Add("  "), "SilentProcesses[0]");
            Reject(s => s.SilentProcesses.Add(@"..\app.exe"), "SilentProcesses[0]");
            Reject(s => s.SilentProcesses.Add("a\0b.exe"), "SilentProcesses[0]");
            Reject(s => s.SilentWhitelist.Add(@"..\app.exe"), "SilentWhitelist[0]");
            Reject(s => s.SilentWhitelist.Add(" "), "SilentWhitelist[0]");

            static void Reject(Action<AppSetting> change, string field)
            {
                var setting = new AppSetting();
                change(setting);
                var ex = Assert.Throws<InvalidDataException>(() => SettingsStore.Validate(setting));
                Assert.Contains(field, ex.Message);
            }
        }

        [Theory]
        [InlineData("null")]
        [InlineData("[]")]
        [InlineData("{}")]
        [InlineData("""{"Language":"en-US","Version":2}""")]
        [InlineData("""{"Light":{},"Dark":{}}""")]
        [InlineData("""{"Light":{"Other":1},"Dark":{"Other":2}}""")]
        [InlineData("""{"light":null,"IndicatorSize":160}""")]
        [InlineData("""{"dark":{"IndicatorSize":160}}""")]
        [InlineData("""{"Light":{"IndicatorSize":160},"Dark":{"MouseButtonSettings":{"Left":{"Color":"#abcdef"}}}}""")]
        [InlineData("""{"Light":{"IndicatorSize":160},"Dark":{"HoverDotFill":"bad"}}""")]
        [InlineData("""{"EnableClickCircle":"true"}""")]
        [InlineData("""{"MouseButtonSettings":[]}""")]
        [InlineData("""{"MouseButtonSettings":[{"Key":1048576,"Value":null}]}""")]
        [InlineData("""{"IndicatorSize":1e300}""")]
        [InlineData("""{"IndicatorSize":100,"CustomAccentColor":null}""")]
        [InlineData("""{"Light":{"ScrollTravelDistance":999},"Dark":{"HoverDotSize":50}}""")]
        [InlineData("""{"Light":{"RipplePreset":null},"Dark":{"HoverDotSize":50}}""")]
        [InlineData("""{"IndicatorSize":100,"SilentProcesses":[null]}""")]
        public void Import_RejectsEmptyUnrelatedAndMalformedSettings(string json)
        {
            WithSettingsPath(path =>
            {
                File.WriteAllText(path, json);
                Assert.Throws<InvalidDataException>(() => SettingsStore.ImportFrom(path));
            });
        }

        [Fact]
        public void MixedCase_MigratesEachAppearanceIndependentlyAndHonorsCurrentFields()
        {
            WithSettingsPath(path =>
            {
                var root = JsonNode.Parse(MyJsonConverter.Serialize(NewDistinctSetting())).AsObject();
                var light = root["Light"].AsObject();
                light.Remove("RipplePreset");
                light["ScrollDownDistance"] = 12;
                var dark = root["Dark"].AsObject();
                dark["RipplePreset"] = "Ocean";
                dark["RippleEasing"] = "CubicOut";
                dark.Remove("ScrollTravelDistance");
                dark["ScrollUpDistance"] = 22;
                dark.Remove("EnableScrollFeedback");
                File.WriteAllText(path, root.ToJsonString().ToLowerInvariant());

                var loaded = SettingsStore.LoadFromPath(path, null, out var notice);

                Assert.Null(notice);
                Assert.Equal("fr-FR", loaded.Language);
                Assert.Equal(UiThemeMode.Dark, loaded.UiThemeMode);
                Assert.Equal("Custom", loaded.AccentColor);
                Assert.Equal("Custom", loaded.Light.RipplePreset);
                Assert.Equal("Ocean", loaded.Dark.RipplePreset);
                Assert.Equal("CubicOut", loaded.Dark.RippleEasing);
                Assert.True(loaded.Light.EnableScrollFeedback);
                Assert.False(loaded.Dark.EnableScrollFeedback);
                Assert.Equal(23, loaded.Light.ScrollTravelDistance);
                Assert.Equal(22, loaded.Dark.ScrollTravelDistance);
                Assert.False(loaded.Light.MouseButtonSettings[MouseButtons.Left].IsEnabled);
            });
        }

        [Theory]
        [InlineData("""[{"key":1048576,"value":{"color":"#aBcDeF","isenabled":false}}]""")]
        [InlineData("""{"left":{"color":"#aBcDeF","isenabled":false}}""")]
        public void Legacy_MigratesBothDictionaryFormatsWithIndependentProfiles(string buttons)
        {
            WithSettingsPath(path =>
            {
                var legacy = path + ".legacy";
                File.WriteAllText(legacy, $$"""
                    {"hoverdotsize":10,"silentprocesses":["Editor","my app.exe"],"silenceenabled":false,
                     "mousebuttonsettings":{{buttons}}}
                    """);

                var migrated = SettingsStore.LoadFromPath(path, legacy, out var notice);
                Assert.Null(notice);
                Assert.False(migrated.SilenceEnabled);
                Assert.Equal(new[] { "Editor", "my app.exe" }, migrated.SilentProcesses);
                Assert.Equal(10, migrated.Light.HoverDotSize);
                Assert.Equal("Custom", migrated.Dark.RipplePreset);
                Assert.False(migrated.Light.EnableScrollFeedback);
                Assert.Empty(migrated.SilentWhitelist);
                Assert.Equal(5, migrated.Dark.MouseButtonSettings.Count);
                Assert.False(migrated.Light.MouseButtonSettings[MouseButtons.Left].IsEnabled);
                migrated.Light.MouseButtonSettings[MouseButtons.Left].Color = "#000000";
                Assert.Equal("#aBcDeF", migrated.Dark.MouseButtonSettings[MouseButtons.Left].Color);
                Assert.Equal("#aBcDeF", SettingsStore.ImportFrom(path).Light.MouseButtonSettings[MouseButtons.Left].Color);
            });
        }

        [Fact]
        public void InvalidPrimary_ReadOnlyStartupAndRecoveryPreserveTheGoodBackup()
        {
            WithSettingsPath(path =>
            {
                var good = MyJsonConverter.Serialize(NewDistinctSetting());
                var invalid = JsonNode.Parse(good);
                invalid["Language"] = "ja-JP";
                invalid["Dark"]["MouseButtonSettings"]["XButton1"] = null;
                var bad = invalid.ToJsonString();
                File.WriteAllText(path, bad);
                File.WriteAllText(path + ".bak", good);

                Assert.Equal("fr-FR", SettingsStore.ReadStartupSetting(path).Language);
                Assert.Equal(bad, File.ReadAllText(path));
                Assert.Equal("fr-FR", SettingsStore.LoadFromPath(path, null, out var notice).Language);
                Assert.NotNull(notice);
                Assert.Equal(good, File.ReadAllText(path));
                Assert.Equal(good, File.ReadAllText(path + ".bak"));

                File.Delete(path);
                Assert.Equal("fr-FR", SettingsStore.LoadFromPath(path, null, out notice).Language);
                Assert.NotNull(notice);
                Assert.Equal(good, File.ReadAllText(path));
                Assert.Equal(good, File.ReadAllText(path + ".bak"));

                File.WriteAllText(path, bad);
                SettingsStore.SaveToPath(new AppSetting(), path);
                Assert.Equal(good, File.ReadAllText(path + ".bak"));
                File.WriteAllText(path, "{}");
                File.WriteAllText(path + ".bak", bad);
                Assert.Null(SettingsStore.ReadStartupSetting(path));
                var defaults = SettingsStore.LoadFromPath(path, null, out notice);
                Assert.NotNull(notice);
                SettingsStore.Validate(defaults);
                Assert.Empty(defaults.Language);
                Assert.Equal(bad, File.ReadAllText(path + ".bak"));
            });
        }

        [Fact]
        public void EquivalentAndInvalidSaves_DoNotTouchEitherFile()
        {
            WithSettingsPath(path =>
            {
                var setting = NewDistinctSetting();
                setting.Light.RippleDurationMs = 800;
                setting.Dark.RippleDurationMs = 100;
                SettingsStore.SaveToPath(new AppSetting(), path);
                SettingsStore.SaveToPath(setting, path);
                var backup = File.ReadAllText(path + ".bak");
                File.SetLastWriteTimeUtc(path, new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
                var timestamp = File.GetLastWriteTimeUtc(path);

                SettingsStore.SaveToPath(setting, path);
                Assert.Equal(timestamp, File.GetLastWriteTimeUtc(path));
                var formatted = "  " + File.ReadAllText(path) + "\n";
                File.WriteAllText(path, formatted);
                SettingsStore.SaveToPath(setting, path);
                setting.Dark.MouseButtonSettings.Clear();
                Assert.Throws<InvalidDataException>(() => SettingsStore.SaveToPath(setting, path));

                Assert.Equal(formatted, File.ReadAllText(path));
                Assert.Equal(backup, File.ReadAllText(path + ".bak"));
                Assert.False(File.Exists(path + ".tmp"));
            });
        }

        private static void WithSettingsPath(Action<string> action)
        {
            var directory = TestPaths.TempDirectory(nameof(SettingsStoreTests));
            try
            {
                action(Path.Combine(directory, "setting.json"));
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        private static AppSetting NewDistinctSetting()
        {
            var setting = new AppSetting
            {
                Language = "fr-FR",
                UiThemeMode = UiThemeMode.Dark,
                AccentColor = AccentPalette.CustomKey,
                CustomAccentColor = "#FF765432",
                FrameRate = 90
            };
            setting.Light.EnableScrollFeedback = true;
            setting.Light.EnableHoldInertia = false;
            setting.Light.ScrollFeedbackColorMode = "Custom";
            setting.Light.ScrollFeedbackColor = "#FF2468AC";
            setting.Light.ScrollTravelDistance = 23;
            setting.Light.MouseButtonSettings[MouseButtons.Left].Color = "#FF123456";
            setting.Light.MouseButtonSettings[MouseButtons.Left].IsEnabled = false;
            setting.Dark.EnableScrollFeedback = false;
            setting.Dark.ScrollFeedbackColorMode = "Right";
            setting.Dark.ScrollTravelDistance = 17;
            setting.SilentWhitelist.Add("obs64.exe");
            return setting;
        }
    }
}
