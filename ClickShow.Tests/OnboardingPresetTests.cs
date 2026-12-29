using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Windows.Forms;
using System.Windows.Media;
using ClickShow.Settings;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class OnboardingPresetTests
    {
        [Theory]
        [InlineData("Compact", 105, 475, "BackOut")]
        [InlineData("Balanced", 150, 475, "BackOut")]
        [InlineData("Bold", 195, 475, "BackOut")]
        [InlineData("Quick", 135, 300, "BackOut")]
        [InlineData("Natural", 135, 400, "BackOut")]
        [InlineData("Calm", 135, 550, "BackOut")]
        [InlineData("Linear", 135, 475, "Linear")]
        [InlineData("CubicOut", 135, 475, "CubicOut")]
        [InlineData("ElasticOut", 135, 475, "ElasticOut")]
        [InlineData("ExponentialOut", 135, 475, "ExponentialOut")]
        [InlineData("unrecognized", 135, 475, "BackOut")]
        public void ChangingOneChoiceDoesNotRoundTheOtherGroups(
            string choice, double size, double duration, string easing)
        {
            var profile = new AppearanceSetting
            {
                IndicatorSize = 135, RippleDurationMs = 475, RippleEasing = "BackOut"
            };
            UI.OnboardingWindow.ApplyRippleChoice(profile, choice);
            Assert.Equal(size, profile.IndicatorSize);
            Assert.Equal(duration, profile.RippleDurationMs);
            Assert.Equal(easing, profile.RippleEasing);
        }

        [Fact]
        public void FactoryColoursMatchTheClassicPresetAndHoverPreview()
        {
            var factory = new AppearanceSetting();
            var keys = new[] { MouseButtons.Left, MouseButtons.Middle, MouseButtons.Right,
                MouseButtons.XButton1, MouseButtons.XButton2 };
            Assert.True(RippleThemePresets.TryGetColors(factory.RipplePreset, out var preset));
            Assert.Equal(keys.Select(key => factory.MouseButtonSettings[key].Color), preset);
        }

        [Fact]
        public void DeferredOnboardingSurvivesSavingAndBackupRecovery()
        {
            var directory = TestPaths.TempDirectory(nameof(DeferredOnboardingSurvivesSavingAndBackupRecovery));
            try
            {
                var path = Path.Combine(directory, "setting.json");
                var first = SettingsStore.LoadFromPath(path, null, out _);
                SettingsStore.SaveToPath(first, path);
                Assert.False(SettingsStore.LoadFromPath(path, null, out _).OnboardingCompleted);
                first.OnboardingCompleted = true;
                SettingsStore.SaveToPath(first, path);
                first.Light.IndicatorSize = 135;
                SettingsStore.SaveToPath(first, path);
                File.WriteAllText(path, "{ invalid");
                Assert.True(SettingsStore.LoadFromPath(path, null, out var notice).OnboardingCompleted);
                Assert.False(string.IsNullOrEmpty(notice));
            }
            finally { Directory.Delete(directory, recursive: true); }
        }

        [Fact]
        public void EffectColorSwatches_UseFlatClassicAndRealGlowMaterialStops()
        {
            var classic = Assert.IsType<SolidColorBrush>(
                EffectColorMaterial.CreateBrush("#FF3B82F6", false));
            Assert.Equal(Color.FromArgb(255, 0x3B, 0x82, 0xF6), classic.Color);

            var glow = Assert.IsType<LinearGradientBrush>(
                EffectColorMaterial.CreateBrush("#FF3B82F6", true));
            Assert.Equal(5, glow.GradientStops.Count);
            Assert.NotEqual(glow.GradientStops[0].Color, glow.GradientStops[4].Color);
            Assert.Equal(255, glow.GradientStops[4].Color.A);

            var translucent = EffectColorMaterial.GetDisplayStops(unchecked((int)0x603B82F6));
            Assert.All(translucent, color => Assert.Equal(0x60, color.A));
        }

        [Fact]
        public void FirstRunWithoutConfig_MarksOnboardingIncomplete_OldConfigStaysComplete()
        {
            var directory = TestPaths.TempDirectory(nameof(FirstRunWithoutConfig_MarksOnboardingIncomplete_OldConfigStaysComplete));
            try
            {
                var missing = Path.Combine(directory, "setting.json");
                var first = SettingsStore.LoadFromPath(missing, null, out var notice);
                Assert.False(first.OnboardingCompleted);
                Assert.Null(notice);

                var oldPath = Path.Combine(directory, "old.json");
                var node = JsonNode.Parse(MyJsonConverter.Serialize(new AppSetting())).AsObject();
                node.Remove(nameof(AppSetting.OnboardingCompleted));
                File.WriteAllText(oldPath, node.ToJsonString());
                var old = SettingsStore.ImportFrom(oldPath);
                Assert.True(old.OnboardingCompleted);

                var restoredDefault = new AppSetting();
                Assert.True(restoredDefault.OnboardingCompleted);
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        [Fact]
        public void Clone_CopiesEverythingIndependently()
        {
            var source = new AppSetting
            {
                Language = "ko-KR",
                OnboardingCompleted = false,
                SilentProcesses = new List<string> { "a.exe" },
                SideButtonRules = new List<SideButtonRule> { new SideButtonRule { Side = 2, Process = "b.exe", Trigger = "F13" } }
            };
            source.Light.IndicatorSize = 177;
            var copy = source.Clone();
            copy.Light.IndicatorSize = 99;
            copy.SilentProcesses.Add("c.exe");
            copy.SideButtonRules[0].Process = "d.exe";
            Assert.Equal(177, source.Light.IndicatorSize);
            Assert.Single(source.SilentProcesses);
            Assert.Equal("b.exe", source.SideButtonRules[0].Process);
            Assert.False(copy.OnboardingCompleted);
            Assert.Equal("ko-KR", copy.Language);
        }

        [Fact]
        public void SearchCatalog_TargetsExist_AndMatchesTokens()
        {
            var ids = SettingsSearchCatalog.Entries.Select(e => e.Id).ToList();
            Assert.Equal(ids.Count, ids.Distinct().Count());
            var xaml = File.ReadAllText(Path.Combine(TestPaths.RepositoryRoot, "ClickShow", "UI", "MainWindow.xaml"));
            foreach (var entry in SettingsSearchCatalog.Entries)
            {
                Assert.Contains("x:Name=\"" + entry.TargetName + "\"", xaml, StringComparison.Ordinal);
            }
            Assert.True(SettingsSearchCatalog.Matches("color", "Accent color"));
            Assert.True(SettingsSearchCatalog.Matches("颜色 滚轮", "滚轮反馈 提示颜色"));
            Assert.True(SettingsSearchCatalog.Matches("FRAME", "Frame rate"));
            var focus = SettingsSearchCatalog.Entries.Single(e => e.Id == "focus");
            Assert.Contains("focusFullScreenDim", focus.KeywordKeys);
            Assert.True(SettingsSearchCatalog.Matches("置黑", string.Join(" ", focus.Aliases)));
            var capture = SettingsSearchCatalog.Entries.Single(e => e.Id == "capture");
            Assert.True(SettingsSearchCatalog.Matches("截屏 录屏", string.Join(" ", capture.Aliases)));
            var diagnostics = SettingsSearchCatalog.Entries.Single(e => e.Id == "diagnostics");
            Assert.True(SettingsSearchCatalog.Matches("卡顿 日志", string.Join(" ", diagnostics.Aliases)));
            var silence = SettingsSearchCatalog.Entries.Single(e => e.Id == "silent-apps");
            Assert.True(SettingsSearchCatalog.Matches("反作弊", string.Join(" ", silence.Aliases)));
            Assert.True(SettingsSearchCatalog.Matches("anti cheat", string.Join(" ", silence.Aliases)));
            Assert.False(SettingsSearchCatalog.Matches("不存在", "滚轮反馈"));
            Assert.False(SettingsSearchCatalog.Matches("   ", "滚轮反馈"));
        }

        [Fact]
        public void NewFeatureLocalizationKeys_ExistInEveryLanguage()
        {
            var required = new[]
            {
                "restoreCardDefaults", "resetDone", "undoButton", "holdOptionsDisabledHint",
                "rippleSizeFeelCompact", "rippleSizeFeelBalanced", "rippleSizeFeelBold",
                "rippleDurationFeelQuick", "rippleDurationFeelNatural", "rippleDurationFeelCalm", "rippleDurationFeelSlow",
                "recentColors", "displayScope", "displayAll", "displayName", "displayHint",
                "displayRequired", "displayMissing", "statusDisplay", "statusDisplaysMissing",
                "showEffectsInCapture", "showEffectsInCaptureHint",
                "diagnosisTitle", "diagnosisRecord", "diagnosisPrivacy", "diagnosisHint", "diagnosisActive",
                "diagnosisOpen", "diagnosisExport", "diagnosisSaved", "diagnosisFailed", "diagnosisOpenFailed", "diagnosisPrevious",
                "focusFullScreenDim", "focusFullScreenHint", "gameSilenceHint",
                "onboardingTitle", "onboardingStepIndicator", "onboardingStep1Title", "onboardingStep1Hint",
                "onboardingClassicDesc", "onboardingGlowDesc", "onboardingStep2Title", "onboardingStep2Hint",
                "onboardingStep3Title", "onboardingStep3Hint",
                "rippleSize", "rippleDuration", "easingStyle",
                "easingLinear", "easingDecel", "easingExpo", "easingBack", "easingElastic",
                "onboardingStep4Title", "onboardingStep4Hint", "onboardingHoldDesc", "onboardingScrollDesc",
                "onboardingHoverDesc", "onboardingTrailDesc", "onboardingBack", "onboardingNext", "onboardingFinish",
                "onboardingSkipRecommendation", "onboardingReplay", "onboardingReplayDoneNotice",
                "searchPlaceholder", "searchNoResults", "searchHint", "searchClear", "trailLengthHint"
            };
            var dir = Path.Combine(TestPaths.RepositoryRoot, "ClickShow", "Languages");
            var files = Directory.GetFiles(dir, "*.xaml");
            Assert.Equal(10, files.Length);
            foreach (var file in files)
            {
                var text = File.ReadAllText(file);
                foreach (var key in required)
                {
                    Assert.True(text.Contains("x:Key=\"" + key + "\"", StringComparison.Ordinal),
                        Path.GetFileName(file) + " missing " + key);
                }
            }
        }
    }
}
