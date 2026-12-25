using System;
using System.IO;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class UpdateNoticeTests
    {
        [Fact]
        public void FirstRunCanShowHighlightsOnce()
        {
            var state = new UpdateNoticeState();

            Assert.False(UpdateNoticePolicy.RegisterRun(state, new Version(3, 0, 1)));
            Assert.Equal(new Version(3, 0, 1, 0).ToString(), state.LastRunVersion);
            Assert.Equal("", state.LastShownVersion);
            Assert.True(UpdateNoticePolicy.ShouldShow(state, new Version(3, 0, 1), true));
            Assert.False(UpdateNoticePolicy.ShouldShow(state, new Version(3, 0, 1), false));

            UpdateNoticePolicy.MarkShown(state, new Version(3, 0, 1));
            Assert.False(UpdateNoticePolicy.ShouldShow(state, new Version(3, 0, 1), true));
        }

        [Fact]
        public void VersionChangeCanShowHighlightsOnce()
        {
            var state = new UpdateNoticeState();
            UpdateNoticePolicy.RegisterRun(state, new Version(3, 0, 1));
            UpdateNoticePolicy.MarkShown(state, new Version(3, 0, 1));

            Assert.True(UpdateNoticePolicy.RegisterRun(state, new Version(3, 1, 0)));
            Assert.Equal(new Version(3, 1, 0, 0).ToString(), state.LastRunVersion);
            Assert.Equal(new Version(3, 0, 1, 0).ToString(), state.LastShownVersion);
            Assert.True(UpdateNoticePolicy.ShouldShow(state, new Version(3, 1, 0), true));
            Assert.False(UpdateNoticePolicy.ShouldShow(state, new Version(3, 1, 0), false));

            UpdateNoticePolicy.MarkShown(state, new Version(3, 1, 0));
            Assert.Equal(new Version(3, 1, 0, 0).ToString(), state.LastShownVersion);
            Assert.False(UpdateNoticePolicy.ShouldShow(state, new Version(3, 1, 0), true));
        }

        [Fact]
        public void SameReleaseWithUnspecifiedRevisionIsRecognizedAsCurrentVersion()
        {
            Assert.True(UpdateNoticePolicy.IsSameVersion(
                new Version(3, 0, 1), new Version(3, 0, 1, 0)));
            Assert.False(UpdateNoticePolicy.IsSameVersion(
                new Version(3, 0, 1), new Version(3, 0, 2, 0)));
        }

        [Fact]
        public void DowngradeDoesNotRewindSeenVersion()
        {
            var state = new UpdateNoticeState
            {
                LastRunVersion = "3.1.0",
                LastShownVersion = "3.1.0"
            };

            Assert.False(UpdateNoticePolicy.RegisterRun(state, new Version(3, 0, 1)));
            Assert.Equal(new Version(3, 0, 1, 0).ToString(), state.LastRunVersion);
            Assert.Equal(new Version(3, 1, 0, 0).ToString(), state.LastShownVersion);
            Assert.False(UpdateNoticePolicy.ShouldShow(state, new Version(3, 0, 1), true));
        }

        [Fact]
        public void StoreRoundTripsNoticeState()
        {
            var directory = TestPaths.TempDirectory(nameof(StoreRoundTripsNoticeState));
            try
            {
                var path = Path.Combine(directory, "update-notice.json");
                UpdateNoticeStore.SaveToPath(new UpdateNoticeState
                {
                    LastRunVersion = "3.1.0",
                    LastShownVersion = "3.0.1"
                }, path);

                var loaded = UpdateNoticeStore.LoadFromPath(path);
                Assert.Equal("3.1.0", loaded.LastRunVersion);
                Assert.Equal("3.0.1", loaded.LastShownVersion);
                Assert.False(File.Exists(path + ".tmp"));
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }
}
