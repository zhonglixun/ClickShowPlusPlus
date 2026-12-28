using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Input;
using ClickShow.Settings;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class EffectSceneTests
    {
        [Fact]
        public void PresentationOverridesAppButNeitherChangesTheEverydayProfile()
        {
            var settings = new AppSetting { ProfileMode = ProfileMode.Light, EnableGlow = true };
            settings.Light.IndicatorSize = 90;
            settings.Light.DoubleClickStyle = DoubleClickStyle.Lens;
            settings.Light.EnableHoverDot = settings.Light.EnableTrail = false;
            var app = new AppearanceSetting
            {
                EnableHoverDot = true, EnableTrail = true, EnableTrailShaping = true,
                IndicatorSize = 190, DoubleClickEcho = true, DoubleClickStyle = DoubleClickStyle.Bloom
            };
            settings.AppProfiles["Draw.exe"] = VisualProfile.Capture(app, false);
            var original = MyJsonConverter.Serialize(settings);
            var normal = new EffectScene(settings, true, false, false);
            Assert.False(normal.Badges);
            Assert.True(normal.AppHover && normal.AppTrail);
            Assert.Same(normal.Default, normal.Resolve(null));
            Assert.Equal(90, normal.Resolve("other.exe").Size);
            Assert.False(normal.Resolve("draw.EXE").Glow);
            Assert.True(normal.Resolve("draw.EXE").Trail.Shaping);
            Assert.Equal(DoubleClickStyle.Bloom, normal.Resolve("draw.EXE").DoubleClickStyle);
            Assert.Equal(190, normal.Resolve("draw.EXE").Size);
            var presenting = new EffectScene(settings, true, true, false);
            Assert.True(presenting.Badges);
            Assert.Same(presenting.Default, presenting.Resolve("draw.exe"));
            Assert.True(presenting.Default.AdaptiveHover);
            Assert.False(presenting.Default.DoubleClickEcho);
            Assert.Equal(DoubleClickStyle.Lens, presenting.Default.DoubleClickStyle);
            Assert.False(presenting.Default.Trail.Enabled);
            Assert.Equal(150, presenting.Default.Size);
            Assert.Equal(original, MyJsonConverter.Serialize(settings));
            settings.PresentationProfile = VisualProfile.Capture(app, true);
            var custom = new EffectScene(settings, true, true, false);
            settings.PresentationProfile.Appearance.IndicatorSize = 333;
            Assert.Equal(190, custom.Default.Size);
            Assert.True(custom.Default.DoubleClickEcho);
            Assert.Equal(DoubleClickStyle.Bloom, custom.Default.DoubleClickStyle);
            Assert.True(custom.Default.Glow);
        }

        [Theory]
        [InlineData(false, true, "statusOff")]
        [InlineData(false, false, "statusOff")]
        [InlineData(true, true, "statusMuted")]
        [InlineData(true, false, "statusDisplaysMissing")]
        public void MuteAndMissingDisplayWinOverThePresentationOverlay(bool enabled, bool muted, string reason)
        {
            var settings = new AppSetting { TargetDisplays = new[] { @"\\.\DISPLAY2" }, HighContrastFeedback = true };
            var scene = new EffectScene(settings, enabled, true, muted, new Dictionary<string, Rectangle>());
            Assert.Equal(reason, scene.Describe(IntPtr.Zero, Point.Empty, true));
            Assert.False(scene.Badges);
        }

        [Fact]
        public void NonAdjacentDisplaysKeepTheirOwnClipsAndRestoreAfterReconnection()
        {
            const string first = @"\\.\DISPLAY1", middle = @"\\.\DISPLAY2", last = @"\\.\DISPLAY3";
            var screens = new Dictionary<string, Rectangle>(StringComparer.OrdinalIgnoreCase)
            {
                [first] = new(-1920, 0, 1920, 1080), [middle] = new(0, 0, 1920, 1080), [last] = new(1920, -80, 2560, 1440)
            };
            var settings = new AppSetting { SilenceEnabled = false };
            EffectScene Snapshot() => new(settings, true, false, false, screens);
            var all = Snapshot();
            Assert.Null(all.DisplayClip(Point.Empty));
            Assert.Null(all.BlockReason(IntPtr.Zero, Point.Empty));
            settings.TargetDisplays = new[] { first.ToLowerInvariant(), last };
            var both = Snapshot();
            Assert.False(all.SameDisplays(both));
            Assert.True(both.SameDisplays(Snapshot()));
            var left = new Point(-1, 0);
            var right = new Point(1920, -80);
            Assert.Equal(screens[first], both.DisplayClip(left));
            Assert.Equal(screens[last], both.DisplayClip(right));
            Assert.Null(both.BlockReason(IntPtr.Zero, right));
            Assert.Equal("statusDisplay", both.BlockReason(IntPtr.Zero, Point.Empty));
            Assert.Equal("statusDisplay", both.BlockReason(IntPtr.Zero, new Point(1919, 20)));
            var saved = screens[last];
            screens.Remove(last);
            var partial = Snapshot();
            Assert.False(partial.SameDisplays(both));
            Assert.Null(partial.BlockReason(IntPtr.Zero, left));
            Assert.Equal("statusDisplay", partial.BlockReason(IntPtr.Zero, right));
            screens.Remove(first);
            var offline = Snapshot();
            Assert.False(offline.Active);
            Assert.False(offline.SameDisplays(all));
            Assert.Equal("statusDisplaysMissing", offline.BlockReason(IntPtr.Zero, Point.Empty));
            screens[last] = saved;
            Assert.Null(Snapshot().BlockReason(IntPtr.Zero, right));
            Assert.Equal(saved, both.DisplayClip(right));
            Assert.Equal(new[] { first.ToLowerInvariant(), last }, settings.TargetDisplays);
        }

        [Fact]
        public void SessionSwitchesAndTimedMuteDoNotRewriteSavedSettings()
        {
            using var runtime = new ClickShowRuntime();
            var settings = new AppSetting();
            runtime.ReplaceSetting(settings);
            string original = MyJsonConverter.Serialize(settings);
            Assert.True(runtime.DesktopEnabled);
            Assert.False(runtime.Presenting);
            Assert.False(runtime.Muted);
            runtime.Presenting = true;
            runtime.DesktopEnabled = false;
            runtime.MuteFor(10);
            Assert.True(runtime.Muted);
            Assert.Throws<ArgumentOutOfRangeException>(() => runtime.MuteFor(0));
            Assert.False(runtime.MuteUntilExit(Environment.ProcessId, 0));
            runtime.ResumeEffects();
            Assert.False(runtime.Muted);
            Assert.True(runtime.Presenting);
            Assert.False(runtime.DesktopEnabled);
            Assert.Equal(original, MyJsonConverter.Serialize(settings));
        }

        [Fact]
        public void CustomFocusColorDoesNotRecolorTheHudOrChangeThePreviousScene()
        {
            var settings = new AppSetting();
            var original = new EffectScene(settings, true, false, false);
            settings.FocusColor = "#8020EF44";
            settings.FocusColorMode = "Custom";
            var custom = new EffectScene(settings, true, true, false);
            Assert.Equal(unchecked((int)0xFFE6EAEE), original.Default.FocusColor);
            Assert.Equal(original.Default.Accent, custom.Default.Accent);
            Assert.Equal(unchecked((int)0x8020EF44), custom.Default.FocusColor);
            settings.FocusColorMode = "Accent";
            Assert.Equal(original.Default.Accent, new EffectScene(settings, true, true, false).Default.FocusColor);
            Assert.Equal("#8020EF44", settings.FocusColor);
        }

        [Theory]
        [InlineData(MouseButtons.Left)]
        [InlineData(MouseButtons.Middle)]
        [InlineData(MouseButtons.Right)]
        [InlineData(MouseButtons.XButton1)]
        [InlineData(MouseButtons.XButton2)]
        public void FocusFollowsLogicalButtonInTheActiveAppearanceEvenWhenRipplesAreOff(MouseButtons button)
        {
            var settings = new AppSetting { ProfileMode = ProfileMode.Light, FocusColorMode = button.ToString() };
            settings.SwapSideButtons();
            settings.Light.MouseButtonSettings[button].Color = "#80345678";
            settings.Dark.MouseButtonSettings[button] = new ButtonSetting(false, "#123456");
            var original = new EffectScene(settings, true, false, false).Default;
            Assert.True(original.TryColor(button, out int ripple));
            Assert.Equal(ripple, original.FocusColor);
            settings.Light.EnableClickCircle = false;
            settings.Light.MouseButtonSettings[button].Color = "#2080FFFF";
            var updated = new EffectScene(settings, true, false, false).Default;
            Assert.False(updated.HasRipples);
            Assert.Equal(0x2080FFFF, updated.FocusColor);
            Assert.Equal(unchecked((int)0x80345678), original.FocusColor);
            settings.ProfileMode = ProfileMode.Dark;
            Assert.Equal(unchecked((int)0xFF123456), new EffectScene(settings, true, false, false).Default.FocusColor);
        }

        [Fact]
        public void AppAndPresentationResolveFocusFromTheirOwnButtonColors()
        {
            var settings = new AppSetting { ProfileMode = ProfileMode.Light, FocusColorMode = "Left" };
            settings.Light.MouseButtonSettings[MouseButtons.Left].Color = "#20010203";
            var app = settings.AppProfiles["draw.exe"] = VisualProfile.Capture(settings.Light, false);
            app.Appearance.MouseButtonSettings[MouseButtons.Left].Color = "#40123456";
            var normal = new EffectScene(settings, true, false, false);
            Assert.Equal(0x20010203, normal.Default.FocusColor);
            Assert.Equal(0x40123456, normal.Resolve("Draw.exe").FocusColor);
            Assert.Equal(0x20010203, new EffectScene(settings, true, true, false).Resolve("draw.exe").FocusColor);
            settings.PresentationProfile = VisualProfile.Capture(settings.Light, true);
            settings.PresentationProfile.Appearance.MouseButtonSettings[MouseButtons.Left].Color = "#60789012";
            Assert.Equal(0x60789012, new EffectScene(settings, true, true, false).Resolve("draw.exe").FocusColor);
        }

        [Theory]
        [InlineData("ctrl + Alt + 1", 3, 0x31, "Ctrl+Alt+1")]
        [InlineData("Shift+ctrl+p", 6, 0x50, "Ctrl+Shift+P")]
        [InlineData("Win+Alt+Num1", 9, 0x61, "Alt+Win+Num1")]
        [InlineData("Alt+/", 1, 0xBF, "Alt+/")]
        [InlineData("Ctrl+→", 2, 0x27, "Ctrl+→")]
        [InlineData("Ctrl+Alt+F10", 3, 0x79, "Ctrl+Alt+F10")]
        [InlineData("F24", 0, 0x87, "F24")]
        public void RecordedShortcutsRoundTripAsPhysicalKeys(string text, int mods, int vk, string expected)
        {
            Assert.True(ShortcutChord.TryParse(text, out var chord));
            Assert.Equal(new ShortcutChord((ModifierKeys)mods, vk), chord);
            Assert.Equal(expected, chord.ToString());
            Assert.True(ShortcutChord.TryParse(chord.ToString(), out var read));
            Assert.Equal(chord, read);
        }

        [Fact]
        public void SpotlightRequiresOptInEvenInPresentationMode()
        {
            var settings = new AppSetting();
            Assert.Null(new EffectScene(settings, true, true, false).FocusMode);
            settings.EnableFocusBeacon = true;
            var active = new EffectScene(settings, true, false, false);
            Assert.Equal(FocusActivation.LeftCtrl, active.FocusMode);
            Assert.False(active.FocusFullScreenDim);
            settings.FocusFullScreenDim = true;
            Assert.True(new EffectScene(settings, true, true, false).FocusFullScreenDim);
            Assert.False(new EffectScene(settings, false, false, false).FocusFullScreenDim);
            Assert.False(new EffectScene(settings, true, false, true).FocusFullScreenDim);
            Assert.Null(new EffectScene(settings, false, false, false).FocusMode);
            Assert.Null(new EffectScene(settings, true, false, true).FocusMode);
            settings.FocusActivation = FocusActivation.Shake;
            Assert.Equal(FocusActivation.Shake, new EffectScene(settings, true, true, false).FocusMode);
            settings.EnableFocusBeacon = false;
            Assert.Null(new EffectScene(settings, true, false, false).FocusMode);
            Assert.False(new EffectScene(settings, true, false, false).FocusFullScreenDim);
            settings.EnableFocusBeacon = true;
            settings.TargetDisplays = new[] { @"\\.\DISPLAY2" };
            Assert.False(new EffectScene(settings, true, false, false, new Dictionary<string, Rectangle>()).FocusFullScreenDim);
            Assert.Equal(FocusActivation.LeftCtrl, active.FocusMode);
        }

        [Fact]
        public void FocusGesturesReleaseTheSavedShortcutWithoutClearingIt()
        {
            var settings = new AppSetting { FocusActivation = FocusActivation.Shortcut, FocusShortcut = "Ctrl+Shift+P" };
            Assert.False(SceneShortcuts.Duplicate(settings, SceneShortcuts.Command.Toggle, "Ctrl+Shift+P"));
            settings.EnableFocusBeacon = true;
            foreach (var mode in new[] { FocusActivation.LeftCtrl, FocusActivation.RightCtrl, FocusActivation.Shake })
            {
                settings.FocusActivation = mode;
                Assert.False(SceneShortcuts.Duplicate(settings, SceneShortcuts.Command.Toggle, "Ctrl+Shift+P"));
                Assert.True(SceneShortcuts.Duplicate(settings, SceneShortcuts.Command.Toggle, "Ctrl+Alt+2"));
                settings.FocusActivation = FocusActivation.Shortcut;
                Assert.True(SceneShortcuts.Duplicate(settings, SceneShortcuts.Command.Toggle, "Ctrl+Shift+P"));
            }
            settings.EnableFocusBeacon = false;
            Assert.False(SceneShortcuts.Duplicate(settings, SceneShortcuts.Command.Toggle, "Ctrl+Shift+P"));
            Assert.Equal("Ctrl+Shift+P", settings.FocusShortcut);
        }

        [Fact]
        public void UnsafeOrMalformedChordsDoNotStealNormalTypingOrSettingsSearch()
        {
            foreach (string invalid in new[] { null, "", "/", "Shift+A", "A", "7", "Ctrl+Ctrl+A", "Alt++Q",
                "Win+L", "Ctrl+Alt+Delete", "Ctrl+F", "Alt+F4", "Ctrl", "Ctrl+Alt+F01", "Ctrl+Shift+F12" })
                Assert.False(ShortcutChord.TryParse(invalid, out _), invalid);
            var settings = new AppSetting();
            Assert.True(SceneShortcuts.Duplicate(settings, SceneShortcuts.Command.Focus, "Alt + CTRL + 1"));
            Assert.False(SceneShortcuts.Duplicate(settings, SceneShortcuts.Command.Focus, "Ctrl+Alt+3"));
            Assert.False(SceneShortcuts.Duplicate(settings, SceneShortcuts.Command.Focus, "Ctrl+Alt+Num1"));
            Assert.False(SceneShortcuts.Duplicate(settings, SceneShortcuts.Command.Focus, ""));
        }

        [Theory]
        [InlineData(30)]
        [InlineData(120)]
        [InlineData(240)]
        public void AdaptiveMarkerSettlesAtRestAndYieldsToAHeldRing(int hz)
        {
            var light = new GlowInteraction();
            Assert.Equal(0, light.Dot(Point.Empty, 1.5, 0, 0, out bool pending, adaptive: true));
            Assert.False(pending);
            byte alpha = 0;
            for (int i = 1; i <= hz; i++)
                alpha = light.Dot(new Point(i, 0), 1.5, i / (double)hz, 0, out pending, true);
            Assert.InRange(alpha, 225, 255);
            for (int i = 1; i <= hz; i++)
                alpha = light.Dot(new Point(hz, 0), 1.5, 1 + i / (double)hz, 0, out pending, true);
            Assert.Equal(0, alpha);
            Assert.False(pending);
            Assert.True(light.Dot(Point.Empty, 1.5, 3, 0, out pending, true) > 0);
            for (int i = 1; i <= hz; i++)
                alpha = light.Dot(new Point(i, 0), 1.5, 3 + i / (double)hz, 0, out pending, true, true);
            Assert.Equal(0, alpha);
            Assert.False(pending);
        }
    }
}
