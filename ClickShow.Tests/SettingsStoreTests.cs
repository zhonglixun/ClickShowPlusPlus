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
                Assert.Equal(source.Light.MouseButtonSettings[MouseButtons.Left].Color,
                    loaded.Light.MouseButtonSettings[MouseButtons.Left].Color);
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
                Assert.True(File.Exists(path + ".bak"));

                File.WriteAllText(path, "{ broken json");
                var loaded = SettingsStore.LoadFromPath(path, null, out var notice);

                Assert.Equal("en-US", loaded.Language);
                Assert.False(string.IsNullOrWhiteSpace(notice));
                Assert.True(File.Exists(path));
                Assert.NotNull(JsonNode.Parse(File.ReadAllText(path)));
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
            setting.Light.ScrollFeedbackColorMode = "Custom";
            setting.Light.ScrollFeedbackColor = "#FF2468AC";
            setting.Light.ScrollTravelDistance = 23;
            setting.Light.MouseButtonSettings[MouseButtons.Left].Color = "#FF123456";
            setting.Light.MouseButtonSettings[MouseButtons.Left].IsEnabled = false;
            setting.Dark.EnableScrollFeedback = false;
            setting.Dark.ScrollFeedbackColorMode = "Right";
            setting.Dark.ScrollTravelDistance = 17;
            return setting;
        }
    }
}
