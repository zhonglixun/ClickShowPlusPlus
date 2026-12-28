using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using ClickShow.Settings;
using ClickShow.Utility;

namespace ClickShow
{
    // Immutable render-side snapshot. Scene selection never writes back into either everyday profile.
    internal sealed class EffectScene
    {
        private readonly Dictionary<string, EffectStyle> _apps = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _silent, _allowed;
        private readonly bool _fullscreen, _borderless;
        internal EffectStyle Default { get; }
        internal bool Presenting { get; }
        internal bool Contrast { get; }
        internal bool Badges => Active && (Presenting || Contrast);
        internal FocusActivation? FocusMode { get; }
        internal bool FocusFullScreenDim { get; }
        internal bool Active => DisabledReason == null;
        internal string DisabledReason { get; }
        private readonly Rectangle[] _displays;
        internal bool WatchForeground => _silent != null || _apps.Count != 0;
        internal bool AppHover { get; }
        internal bool AppTrail { get; }
        internal bool AppMorph { get; }

        internal EffectScene(AppSetting settings, bool enabled, bool presenting, bool muted,
            IReadOnlyDictionary<string, Rectangle> connected = null)
        {
            Presenting = presenting;
            Contrast = settings.HighContrastFeedback;
            DisabledReason = !enabled ? "statusOff" : muted ? "statusMuted" : null;
            if (settings.TargetDisplays.Length != 0)
            {
                connected ??= MonitorHelper.ConnectedDisplays();
                _displays = settings.TargetDisplays.Where(connected.ContainsKey).Select(id => connected[id]).ToArray();
                if (_displays.Length == 0) DisabledReason ??= "statusDisplaysMissing";
            }
            if (Active && settings.EnableFocusBeacon) FocusMode = settings.FocusActivation;
            FocusFullScreenDim = FocusMode.HasValue && settings.FocusFullScreenDim;
            if (settings.SilenceEnabled)
            {
                _fullscreen = settings.FullscreenHide;
                _borderless = settings.BorderlessFullscreenHide;
                _silent = new(settings.SilentProcesses.Select(s => s.Trim()), StringComparer.OrdinalIgnoreCase);
                _allowed = new(settings.SilentWhitelist.Select(s => s.Trim()), StringComparer.OrdinalIgnoreCase);
            }
            var appearance = settings.ActiveAppearance;
            var custom = settings.PresentationProfile;
            Default = presenting
                ? EffectStyle.Capture(custom?.Appearance ?? Recommended(appearance), settings,
                    custom?.EnableGlow ?? settings.EnableGlow)
                : EffectStyle.Capture(appearance, settings);
            if (presenting) return;
            foreach (var (exe, profile) in settings.AppProfiles)
            {
                var style = EffectStyle.Capture(profile.Appearance, settings, profile.EnableGlow);
                _apps[exe] = style;
                AppHover |= style.Hover;
                AppTrail |= style.Trail.Enabled;
                AppMorph |= style.Trail.Morph;
            }
        }

        internal static AppearanceSetting Recommended(AppearanceSetting source)
        {
            var result = source.Clone();
            result.EnableClickCircle = result.EnableHoldFeedback = result.EnableScrollFeedback = true;
            result.EnableHoverDot = result.AdaptiveHover = true;
            result.EnableTrail = false;
            result.IndicatorSize = Math.Max(150, result.IndicatorSize);
            result.RippleDurationMs = Math.Max(550, result.RippleDurationMs);
            return result;
        }

        internal EffectStyle Resolve(string exe) =>
            exe != null && _apps.TryGetValue(exe, out var style) ? style : Default;

        internal EffectStyle ForWindow(IntPtr window) =>
            _apps.Count == 0 ? Default : Resolve(SilenceChecker.ExecutableFor(window));

        internal bool SameDisplays(EffectScene other) => other != null &&
            (_displays == null ? other._displays == null
                : other._displays != null && _displays.AsSpan().SequenceEqual(other._displays));

        // A bounding box would also include unselected screens between the selected ones.
        internal Rectangle? DisplayClip(Point point)
        {
            if (_displays == null) return null;
            foreach (var bounds in _displays)
                if (bounds.Contains(point)) return bounds;
            return Rectangle.Empty;
        }

        internal string BlockReason(IntPtr window, Point point)
        {
            if (!Active) return DisabledReason;
            if (DisplayClip(point) == Rectangle.Empty) return "statusDisplay";
            return _silent == null ? null
                : SilenceChecker.SuppressionReason(window, _fullscreen, _borderless, _silent, _allowed);
        }

        internal string Describe(IntPtr window, Point point, bool paused)
        {
            var reason = BlockReason(window, point);
            if (reason != null) return reason;
            var style = ForWindow(window);
            if (!Badges && !style.Hover && !style.Trail.Enabled && !style.HasRipples && !style.Scroll)
                return "statusEmpty";
            if (paused) return "statusPaused";
            if (Presenting) return "presentMode";
            return style == Default ? "statusReady" : "statusProfile";
        }
    }
}
