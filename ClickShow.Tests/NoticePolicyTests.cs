using System;
using System.IO;
using System.Text.Json.Nodes;
using ClickShow.Settings;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class NoticePolicyTests
    {
        [Fact]
        public void DurationForSeverity_GivesErrorsAPersistentLifetime()
        {
            Assert.Equal(TimeSpan.FromMilliseconds(6000), NoticePolicy.DurationFor(NoticeSeverity.Info));
            Assert.Equal(TimeSpan.FromMilliseconds(4500), NoticePolicy.DurationFor(NoticeSeverity.Success));
            Assert.Equal(TimeSpan.FromMilliseconds(8000), NoticePolicy.DurationFor(NoticeSeverity.Warning));
            Assert.Equal(TimeSpan.Zero, NoticePolicy.DurationFor(NoticeSeverity.Error));
        }

        [Fact]
        public void AppNotice_UsesExplicitDurationWhenProvided()
        {
            var notice = new AppNotice
            {
                Severity = NoticeSeverity.Success,
                Duration = TimeSpan.FromSeconds(2)
            };
            Assert.Equal(TimeSpan.FromSeconds(2), notice.ResolveDuration());
        }

        [Fact]
        public void TryAccept_DeduplicatesSameKeyOnlyInsideWindow()
        {
            long now = 1000;
            var policy = new NoticePolicy(() => now);

            Assert.True(policy.TryAccept("update:v3.2.0"));
            Assert.False(policy.TryAccept("update:v3.2.0"));
            Assert.True(policy.TryAccept("side-button:x1"));

            now += (long)NoticePolicy.DedupeWindow.TotalMilliseconds + 1;
            Assert.True(policy.TryAccept("update:v3.2.0"));
        }

        [Fact]
        public void TryAccept_NoticesWithoutKeyAreNeverSuppressed()
        {
            var policy = new NoticePolicy(() => 0);
            Assert.True(policy.TryAccept(null));
            Assert.True(policy.TryAccept(""));
            Assert.True(policy.TryAccept("   "));
        }

        [Fact]
        public void DesktopNotifications_DefaultOnAndRoundTripFalse()
        {
            var defaults = new AppSetting();
            Assert.True(defaults.EnableNotifications);

            var directory = TestPaths.TempDirectory(nameof(DesktopNotifications_DefaultOnAndRoundTripFalse));
            try
            {
                var path = Path.Combine(directory, "setting.json");
                var source = new AppSetting { EnableNotifications = false };
                SettingsStore.SaveToPath(source, path);
                var loaded = SettingsStore.LoadFromPath(path, null, out var notice);
                Assert.Null(notice);
                Assert.False(loaded.EnableNotifications);
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        [Fact]
        public void OldSettingsWithoutNotificationField_KeepNotificationsEnabled()
        {
            var directory = TestPaths.TempDirectory(nameof(OldSettingsWithoutNotificationField_KeepNotificationsEnabled));
            try
            {
                var path = Path.Combine(directory, "legacy.json");
                var node = JsonNode.Parse(MyJsonConverter.Serialize(new AppSetting())).AsObject();
                Assert.True(node.Remove(nameof(AppSetting.EnableNotifications)));
                File.WriteAllText(path, node.ToJsonString());

                var loaded = SettingsStore.ImportFrom(path);

                Assert.True(loaded.EnableNotifications);
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        [Fact]
        public void EveryLanguageHasAllNotificationStrings()
        {
            var directory = Path.Combine(TestPaths.RepositoryRoot, "ClickShow", "Languages");
            var files = Directory.GetFiles(directory, "*.xaml");
            Assert.Equal(10, files.Length);
            var keys = new[]
            {
                "notificationsLabel",
                "notificationsHint",
                "noticeTitleUpdate",
                "noticeUpdateBody",
                "noticeActionViewUpdate",
                "noticeTitleSideButton",
                "noticeTitleConfig",
                "noticeTitleError"
            };
            foreach (var file in files)
            {
                var text = File.ReadAllText(file);
                foreach (var key in keys)
                {
                    Assert.True(
                        text.Contains("x:Key=\"" + key + "\"", StringComparison.Ordinal),
                        Path.GetFileName(file) + " missing " + key);
                }
            }
        }
    }
}
