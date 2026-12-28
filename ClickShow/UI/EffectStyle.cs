using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ClickShow.Settings;
using ClickShow.Utility;

namespace ClickShow
{
    // Read the mutable WPF model once, never from a hook or a frame callback.
    internal sealed class EffectStyle
    {
        private readonly Dictionary<MouseButtons, int> _enabled = new();
        public double Size { get; }
        public double Duration { get; }
        public bool Hold { get; }
        public bool Breathing { get; }
        public bool Inertia { get; }
        public bool SuppressText { get; }
        public float[] Easing { get; }
        public double Peak { get; }
        public bool Scroll { get; }
        public ScrollFeedbackStyle ScrollStyle { get; }
        public int UpStart { get; }
        public int DownStart { get; }
        public int Travel { get; }
        public int ScrollColor { get; }
        public bool Hover { get; }
        public bool HoverGlow { get; }
        public bool AdaptiveHover { get; }
        public bool DoubleClickEcho { get; }
        public DoubleClickStyle DoubleClickStyle { get; }
        public bool HasRipples => _enabled.Count != 0;
        public int Accent { get; }
        public int FocusColor { get; }
        public HoverDotShape HoverShape { get; }
        public double HoverSize { get; }
        public string HoverColor { get; }

        public bool Glow { get; }
        public TrailOptions Trail { get; }

        public static EffectStyle Capture(AppearanceSetting source, AppSetting settings) =>
            Capture(source, settings, settings.EnableGlow);

        internal static EffectStyle Capture(AppearanceSetting source, AppSetting settings, bool glow)
        {
            var accent = System.Windows.Application.Current?.TryFindResource("Accent")
                as System.Windows.Media.SolidColorBrush;
            var rgb = accent?.Color ?? AccentPalette.Find(settings.AccentColor).Light;
            return new EffectStyle(source, glow, Color.FromArgb(255, rgb.R, rgb.G, rgb.B).ToArgb(),
                settings.ResolveFocusColor(source, settings.FocusColorMode));
        }

        public EffectStyle(AppearanceSetting source, bool glow = false, int accent = unchecked((int)0xFF3B82F6),
            string focusColor = null)
        {
            Glow = glow;
            Accent = accent;
            FocusColor = EffectColorMaterial.ParseArgb(focusColor, accent);
            AdaptiveHover = source.AdaptiveHover;
            DoubleClickEcho = source.DoubleClickEcho;
            DoubleClickStyle = source.DoubleClickStyle;
            int color = source.TrailColorMode switch
            {
                "Custom" => Argb(source.TrailColor),
                "Auto" => Color.White.ToArgb(),
                "Accent" => accent,
                _ => Enum.TryParse<MouseButtons>(source.TrailColorMode, out var trailButton)
                    && source.MouseButtonSettings.TryGetValue(trailButton, out var trailSetting)
                    ? Argb(trailSetting.Color) : accent
            };
            Trail = new TrailOptions(source.EnableTrail, source.TrailSpeed, source.TrailLength,
                source.TrailFadeMs, source.TrailColorMode == "Auto", color,
                source.EnableTrail && source.EnableTrailMorph, Glow: glow, Shaping: source.EnableTrailShaping);
            Size = source.IndicatorSize;
            Duration = source.RippleDurationMs / 1000.0;
            Hold = source.EnableHoldFeedback;
            Breathing = source.EnableHoldBreathing;
            Inertia = source.EnableHoldInertia;
            SuppressText = source.SuppressHoldOnTextSelection;
            Easing = RippleEasingFactory.Sample(RippleEasingFactory.Create(source.RippleEasing));
            Peak = Easing.Max();
            if (source.EnableClickCircle)
            {
                foreach (var (button, item) in source.MouseButtonSettings)
                    if (item.IsEnabled) _enabled.Add(button, Argb(item.Color));
            }
            Scroll = source.EnableScrollFeedback;
            ScrollStyle = source.ScrollStyle;
            UpStart = source.ScrollUpStartDistance;
            DownStart = source.ScrollDownStartDistance;
            Travel = source.ScrollTravelDistance;
            ScrollColor = Enum.TryParse<MouseButtons>(source.ScrollFeedbackColorMode, true, out var key)
                && source.MouseButtonSettings.TryGetValue(key, out var selected)
                ? Argb(selected.Color) : Argb(source.ScrollFeedbackColor);
            Hover = source.EnableHoverDot;
            HoverShape = source.HoverDotShape;
            HoverGlow = ResolveHoverGlow(source.HoverDotEffect, glow);
            HoverSize = source.HoverDotSize;
            HoverColor = source.HoverDotFill;
        }

        internal static bool ResolveHoverGlow(HoverDotEffect effect, bool globalGlow) => effect switch
        {
            HoverDotEffect.Classic => false,
            HoverDotEffect.Glow => true,
            _ => globalGlow
        };

        public bool TryColor(MouseButtons button, out int color) => _enabled.TryGetValue(button, out color);

        private static int Argb(string hex)
        {
            var c = hex.ToBrush().Color;
            return Color.FromArgb(c.A, c.R, c.G, c.B).ToArgb();
        }
    }
}
