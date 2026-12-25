using ClickShow;
using ClickShow.Settings;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class SilenceDetectionTests
    {
        [Fact]
        public void BorderlessFullscreen_IsEnabledByDefaultAndCanBeDisabled()
        {
            var defaults = new AppSetting();
            Assert.True(defaults.BorderlessFullscreenHide);

            var legacy = SettingsJson.Parse("""{"IndicatorSize":150}""");
            Assert.True(legacy.BorderlessFullscreenHide);

            var disabled = SettingsJson.Parse(
                """{"IndicatorSize":150,"BorderlessFullscreenHide":false}""");
            Assert.False(disabled.BorderlessFullscreenHide);
        }

        [Fact]
        public void BorderlessFullscreen_RequiresTheVisibleFrameToCoverTheWholeMonitor()
        {
            Assert.True(SilenceChecker.CoversMonitor(0, 0, 1920, 1080, 0, 0, 1920, 1080));
            Assert.True(SilenceChecker.CoversMonitor(-8, -8, 1928, 1088, 0, 0, 1920, 1080));

            // A normal maximized window leaves the taskbar uncovered.
            Assert.False(SilenceChecker.CoversMonitor(0, 0, 1920, 1032, 0, 0, 1920, 1080));
            // The game's native maximized borderless rect still leaves the taskbar visible.
            Assert.False(SilenceChecker.CoversMonitor(-8, -31, 1914, 1049, 0, 0, 1920, 1080));
            Assert.False(SilenceChecker.CoversMonitor(100, 100, 100, 100, 0, 0, 1920, 1080));
        }

        [Fact]
        public void BorderlessFullscreen_DoesNotTreatFramedMaximizedWindowsAsGames()
        {
            // Normal WinForms/WPF maximize: WS_MAXIMIZE | WS_CAPTION | WS_THICKFRAME, zoomed.
            Assert.False(SilenceChecker.IsBorderlessFullscreenCandidate(
                coversMonitor: true, zoomed: true, unchecked((int)0x17CF0000)));

            // Popup-style borderless fullscreen has no caption/thick frame and is not zoomed.
            Assert.True(SilenceChecker.IsBorderlessFullscreenCandidate(
                coversMonitor: true, zoomed: false, unchecked((int)0x96000000)));
            Assert.False(SilenceChecker.IsBorderlessFullscreenCandidate(
                coversMonitor: false, zoomed: false, unchecked((int)0x96000000)));
        }

        [Fact]
        public void Whitelist_OverridesFullscreenAndProgramSilence()
        {
            var silent = new System.Collections.Generic.HashSet<string>(
                new[] { "game.exe" }, System.StringComparer.OrdinalIgnoreCase);
            var whitelist = new System.Collections.Generic.HashSet<string>(
                new[] { "game.exe" }, System.StringComparer.OrdinalIgnoreCase);

            Assert.True(SilenceChecker.ShouldSuppress(
                false, "game", "game.exe", false, true, false, true, true, silent));
            Assert.False(SilenceChecker.ShouldSuppress(
                false, "game", "game.exe", false, true, false, true, true, silent, whitelist));
            Assert.True(SilenceChecker.ShouldSuppress(
                true, "game", "game.exe", false, true, false, true, true, silent, whitelist));
            Assert.False(SilenceChecker.ShouldSuppress(
                false, "browser", "browser.exe", false, false, false, true, true, silent, whitelist));
        }
    }
}
