using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ClickShow.Settings;
using ClickShow.Utility;

namespace ClickShow.UI
{
    public enum NativePreviewKind
    {
        Click,
        Hold,
        Hover,
        Scroll,
        Trail
    }

    internal static class NativePreviewMath
    {
        internal static float[] EasingSamples(string code) =>
            RippleEasingFactory.Sample(RippleEasingFactory.Create(code));

        internal static double Evaluate(float[] samples, double progress)
        {
            if (samples == null || samples.Length < 2) return progress;
            var position = Math.Clamp(progress, 0, 1) * (samples.Length - 1);
            var index = Math.Min((int)position, samples.Length - 2);
            var fraction = position - index;
            return samples[index] + (samples[index + 1] - samples[index]) * fraction;
        }

        internal static double Peak(float[] samples)
        {
            var peak = 1.0;
            if (samples != null)
                foreach (var sample in samples) peak = Math.Max(peak, sample);
            return peak;
        }

        internal static double ClickMaxScale(bool glow, double peak)
        {
            var end = NativeClickIndicator.ClickEndScale(glow);
            return end + Math.Max(0, peak - 1) * (glow ? .87 : .80);
        }

        internal static NativeClickIndicator.Pose ClickPose(
            bool glow, double progress, double eased, out GlowContour.Light light)
        {
            var from = new NativeClickIndicator.Pose(
                NativeClickIndicator.ClickStartScale, 1.0, NativeClickIndicator.ClickStrokeDip);
            var endScale = NativeClickIndicator.ClickEndScale(glow);
            var pose = NativeClickIndicator.Expand(from, progress, eased, endScale);
            if (!glow)
            {
                light = default;
                return pose;
            }

            pose = pose with
            {
                Alpha = Math.Min(1, from.Alpha + .18 * Math.Sin(Math.PI * progress))
                    * (.5 + .5 * Math.Cos(Math.PI * Math.Clamp((progress - .1) / .9, 0, 1))),
                Stroke = from.Stroke + (1.15 - from.Stroke) * progress
            };
            light = new GlowContour.Light(
                0, 0, 0, 0, 1,
                .82f * (float)eased + .38f * (float)progress,
                GlowMaterial.Smooth(.1f, 1, (float)progress));
            return pose;
        }

        internal static GlowContour.Light HoldLight(float breath, double progress, double eased) =>
            new GlowContour.Light(0, 0, breath, 0, 1).Expand((float)progress, (float)eased);
    }

    /// <summary>
    /// Rasterises one click/hold pose by calling the same native shaders used by
    /// the desktop overlay. Classic uses the same GDI-equivalent ellipse and
    /// stroke formula; Glow reads pixels straight from <see cref="GlowContour"/>.
    /// </summary>
    internal sealed class NativeClickPainter
    {
        private readonly GlowContour _glow = new(unchecked((int)0xFF3B82F6));
        private int _argb = unchecked((int)0xFF3B82F6);
        private WriteableBitmap _bitmap;

        internal void Draw(DrawingContext dc, Point center, bool glow, int argb,
            double sizeDip, NativeClickIndicator.Pose pose, GlowContour.Light light,
            double maxScale)
        {
            var sizePx = NativeClickIndicator.EvaluatePixelSize(sizeDip, 1);
            var stroke = NativeClickIndicator.EvaluateStrokePixels(pose.Stroke, 1, pose.Scale);
            var alpha = (byte)Math.Round((argb >> 24 & 255) * Math.Clamp(pose.Alpha, 0, 1));
            var diameter = Math.Max(1f, (sizePx - stroke * 2) * (float)pose.Scale);

            if (glow)
            {
                if (argb != _argb)
                {
                    _glow.SetColor(argb);
                    _argb = argb;
                }
                var buffer = NativeClickIndicator.BufferSize(sizePx, 1, maxScale, true);
                var pixels = _glow.Draw(buffer, diameter * .5f, stroke, 1, light);
                if (_bitmap == null || _bitmap.PixelWidth != buffer)
                {
                    _bitmap = new WriteableBitmap(buffer, buffer, 96, 96, PixelFormats.Pbgra32, null);
                }
                _bitmap.WritePixels(new Int32Rect(0, 0, buffer, buffer), pixels, buffer * 4, 0);
                dc.PushOpacity(alpha / 255.0);
                dc.DrawImage(_bitmap, new Rect(
                    center.X - buffer * .5, center.Y - buffer * .5, buffer, buffer));
                dc.Pop();
                return;
            }

            var colour = System.Drawing.Color.FromArgb(argb);
            var pen = new Pen(
                new SolidColorBrush(Color.FromArgb(alpha, colour.R, colour.G, colour.B)), stroke);
            pen.Freeze();
            var radius = diameter * .5;
            dc.DrawEllipse(null, pen, center, radius, radius);
        }
    }

    /// <summary>The real system arrow drawn over a preview at the true hotspot.</summary>
    internal static class PreviewCursor
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct IconInfo
        {
            public bool IsIcon;
            public int HotspotX;
            public int HotspotY;
            public IntPtr MaskBitmap;
            public IntPtr ColorBitmap;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetIconInfo(IntPtr icon, out IconInfo info);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr obj);

        private static readonly object Sync = new();
        private static CursorData _current;

        private sealed class CursorData
        {
            internal BitmapSource Image;
            internal double Width, Height, HotX, HotY;
            internal TrailCursorInfo Arrow = new(true, false, 15, 0, 0, null, true);
            internal double Scale = 1;
        }

        private static CursorData Create()
        {
            try
            {
                var handle = System.Windows.Forms.Cursors.Arrow.Handle;
                var source = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                    handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();
                var hotX = 0;
                var hotY = 0;
                if (GetIconInfo(handle, out var info))
                {
                    hotX = info.HotspotX;
                    hotY = info.HotspotY;
                    if (info.MaskBitmap != IntPtr.Zero) DeleteObject(info.MaskBitmap);
                    if (info.ColorBitmap != IntPtr.Zero) DeleteObject(info.ColorBitmap);
                }
                const double max = 32;
                var scale = Math.Min(1, Math.Min(max / source.PixelWidth, max / source.PixelHeight));
                var result = new CursorData
                {
                    Image = source,
                    Width = source.PixelWidth * scale,
                    Height = source.PixelHeight * scale,
                    HotX = hotX * scale,
                    HotY = hotY * scale,
                    Scale = scale
                };
                // Use the same body/outline separation as the live trail. Sampling
                // this scheme handle does not inspect or hide the live pointer.
                try
                {
                    var arrow = TrailCursor.Sample(handle, 1 / scale, null);
                    if (arrow.Visible && !arrow.Suppress) result.Arrow = arrow;
                }
                catch (Exception ex) when (ex is ExternalException or ArgumentException or OverflowException)
                {
                    // An unreadable mask must not remove the rest of the WPF preview.
                }
                return result;
            }
            catch
            {
                return new CursorData();
            }
        }

        /// <summary>
        /// Re-reads the current Windows arrow scheme and its hotspot. Called when
        /// onboarding opens so a mid-session cursor-scheme change is reflected.
        /// </summary>
        internal static void Refresh()
        {
            var data = Create();
            lock (Sync) _current = data;
        }

        private static CursorData Current()
        {
            lock (Sync)
            {
                return _current ??= Create();
            }
        }

        internal static TrailCursorInfo Arrow => Current().Arrow;
        internal static double Scale => Current().Scale;

        internal static void Draw(DrawingContext dc, Point hotspot)
        {
            var cursor = Current();
            if (cursor.Image != null)
            {
                dc.DrawImage(cursor.Image, new Rect(
                    hotspot.X - cursor.HotX, hotspot.Y - cursor.HotY,
                    cursor.Width, cursor.Height));
                return;
            }

            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                ctx.BeginFigure(hotspot, true, true);
                ctx.LineTo(new Point(hotspot.X, hotspot.Y + 18), true, true);
                ctx.LineTo(new Point(hotspot.X + 4.6, hotspot.Y + 13.8), true, true);
                ctx.LineTo(new Point(hotspot.X + 8, hotspot.Y + 21), true, true);
                ctx.LineTo(new Point(hotspot.X + 11, hotspot.Y + 19.6), true, true);
                ctx.LineTo(new Point(hotspot.X + 7.8, hotspot.Y + 12.6), true, true);
                ctx.LineTo(new Point(hotspot.X + 14, hotspot.Y + 12.6), true, true);
            }
            geometry.Freeze();
            dc.DrawGeometry(Brushes.Black, null, geometry);
        }
    }

    /// <summary>
    /// Compact, non-interactive preview fed by the native effect renderers.
    /// It is used for onboarding cards and the small settings samples; the real
    /// interactive preview remains the top appearance stage.
    /// </summary>
    public sealed class NativeEffectPreview : FrameworkElement
    {
        private static DependencyProperty Register<T>(string name, T fallback,
            FrameworkPropertyMetadataOptions options = FrameworkPropertyMetadataOptions.AffectsRender) =>
            DependencyProperty.Register(name, typeof(T), typeof(NativeEffectPreview),
                new FrameworkPropertyMetadata(fallback, options, OnAppearanceChanged));

        public static readonly DependencyProperty KindProperty = Register(
            nameof(Kind), NativePreviewKind.Click,
            FrameworkPropertyMetadataOptions.AffectsRender);
        public static readonly DependencyProperty ColorHexProperty = Register(nameof(ColorHex), "#FF3B82F6");
        public static readonly DependencyProperty GlowProperty = Register(nameof(Glow), false);
        public static readonly DependencyProperty SizeDipProperty = Register(nameof(SizeDip), 150d);
        public static readonly DependencyProperty DurationMsProperty = Register(nameof(DurationMs), 400d);
        public static readonly DependencyProperty EasingProperty = Register(nameof(Easing), "Linear");
        public static readonly DependencyProperty BreathingProperty = Register(nameof(Breathing), true);
        public static readonly DependencyProperty HoverFillProperty = Register(nameof(HoverFill), "#60FFFF5A");
        public static readonly DependencyProperty HoverSizeProperty = Register(nameof(HoverSize), 60d);
        public static readonly DependencyProperty HoverShapeProperty = Register(nameof(HoverShape), HoverDotShape.Solid);
        public static readonly DependencyProperty HoverEffectProperty = Register(nameof(HoverEffect), HoverDotEffect.Follow);
        public static readonly DependencyProperty AppGlowProperty = Register(nameof(AppGlow), true);
        public static readonly DependencyProperty ScrollStyleProperty = Register(nameof(ScrollStyle), ScrollFeedbackStyle.Push);
        public static readonly DependencyProperty ScrollColorHexProperty = Register(nameof(ScrollColorHex), "#FF1E90FF");
        public static readonly DependencyProperty ScrollUpStartProperty = Register(nameof(ScrollUpStart), 24d);
        public static readonly DependencyProperty ScrollTravelProperty = Register(nameof(ScrollTravel), 18d);
        public static readonly DependencyProperty TrailColorHexProperty = Register(nameof(TrailColorHex), "#FF3B82F6");
        public static readonly DependencyProperty TrailLengthProperty = Register(nameof(TrailLength), 160d);
        public static readonly DependencyProperty TrailSpeedProperty = Register(nameof(TrailSpeed), 1000);
        public static readonly DependencyProperty TrailFadeMsProperty = Register(nameof(TrailFadeMs), 180);
        public static readonly DependencyProperty TrailAutomaticProperty = Register(nameof(TrailAutomatic), false);
        public static readonly DependencyProperty TrailMorphProperty = Register(nameof(TrailMorph), true);
        public static readonly DependencyProperty TrailShapingProperty = Register(nameof(TrailShaping), false);
        public static readonly DependencyProperty ActiveProperty = Register(nameof(Active), true,
            FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.BindsTwoWayByDefault);

        private readonly DispatcherTimer _timer = new(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };
        private readonly NativeClickPainter _clickPainter = new();
        private readonly ScrollGlyphRenderer _scrollRenderer = new();
        private readonly ScrollMotionState _scrollMotion = new();
        private TrailPlayback _trail;
        private bool _hooked;
        private long _started = Stopwatch.GetTimestamp();
        private string _easingCode;
        private float[] _easingSamples;
        private WriteableBitmap _hoverBitmap;
        private WriteableBitmap _scrollBitmap;
        private byte[] _hoverPixels = Array.Empty<byte>();
        private int _hoverKey;
        private double _scrollLast;
        private int _scrollImpulses;

        public NativeEffectPreview()
        {
            Loaded += (_, _) => UpdateHook();
            Unloaded += (_, _) => UpdateHook();
            IsVisibleChanged += (_, _) => UpdateHook();
            _timer.Tick += (_, _) => OnTick();
        }

        public NativePreviewKind Kind { get => (NativePreviewKind)GetValue(KindProperty); set => SetValue(KindProperty, value); }
        public string ColorHex { get => (string)GetValue(ColorHexProperty); set => SetValue(ColorHexProperty, value); }
        public bool Glow { get => (bool)GetValue(GlowProperty); set => SetValue(GlowProperty, value); }
        public double SizeDip { get => (double)GetValue(SizeDipProperty); set => SetValue(SizeDipProperty, value); }
        public double DurationMs { get => (double)GetValue(DurationMsProperty); set => SetValue(DurationMsProperty, value); }
        public string Easing { get => (string)GetValue(EasingProperty); set => SetValue(EasingProperty, value); }
        public bool Breathing { get => (bool)GetValue(BreathingProperty); set => SetValue(BreathingProperty, value); }
        public string HoverFill { get => (string)GetValue(HoverFillProperty); set => SetValue(HoverFillProperty, value); }
        public double HoverSize { get => (double)GetValue(HoverSizeProperty); set => SetValue(HoverSizeProperty, value); }
        public HoverDotShape HoverShape { get => (HoverDotShape)GetValue(HoverShapeProperty); set => SetValue(HoverShapeProperty, value); }
        public HoverDotEffect HoverEffect { get => (HoverDotEffect)GetValue(HoverEffectProperty); set => SetValue(HoverEffectProperty, value); }
        public bool AppGlow { get => (bool)GetValue(AppGlowProperty); set => SetValue(AppGlowProperty, value); }
        public ScrollFeedbackStyle ScrollStyle { get => (ScrollFeedbackStyle)GetValue(ScrollStyleProperty); set => SetValue(ScrollStyleProperty, value); }
        public string ScrollColorHex { get => (string)GetValue(ScrollColorHexProperty); set => SetValue(ScrollColorHexProperty, value); }
        public double ScrollUpStart { get => (double)GetValue(ScrollUpStartProperty); set => SetValue(ScrollUpStartProperty, value); }
        public double ScrollTravel { get => (double)GetValue(ScrollTravelProperty); set => SetValue(ScrollTravelProperty, value); }
        public string TrailColorHex { get => (string)GetValue(TrailColorHexProperty); set => SetValue(TrailColorHexProperty, value); }
        public double TrailLength { get => (double)GetValue(TrailLengthProperty); set => SetValue(TrailLengthProperty, value); }
        public int TrailSpeed { get => (int)GetValue(TrailSpeedProperty); set => SetValue(TrailSpeedProperty, value); }
        public int TrailFadeMs { get => (int)GetValue(TrailFadeMsProperty); set => SetValue(TrailFadeMsProperty, value); }
        public bool TrailAutomatic { get => (bool)GetValue(TrailAutomaticProperty); set => SetValue(TrailAutomaticProperty, value); }
        public bool TrailMorph { get => (bool)GetValue(TrailMorphProperty); set => SetValue(TrailMorphProperty, value); }
        public bool TrailShaping { get => (bool)GetValue(TrailShapingProperty); set => SetValue(TrailShapingProperty, value); }
        public bool Active { get => (bool)GetValue(ActiveProperty); set => SetValue(ActiveProperty, value); }

        public void Replay()
        {
            _started = Stopwatch.GetTimestamp();
            ResetScroll();
            _trail?.Reset();
            InvalidateVisual();
        }

        private static void OnAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var preview = (NativeEffectPreview)d;
            preview._easingSamples = null;
            preview._hoverKey = 0;
            if (e.Property == KindProperty || e.Property == EasingProperty || e.Property == DurationMsProperty
                || e.Property == SizeDipProperty || e.Property == ColorHexProperty
                || e.Property == HoverSizeProperty || e.Property == HoverFillProperty
                || e.Property == HoverShapeProperty || e.Property == HoverEffectProperty
                || e.Property == ScrollStyleProperty || e.Property == ScrollColorHexProperty
                || e.Property == ScrollUpStartProperty || e.Property == ScrollTravelProperty
                || e.Property == TrailColorHexProperty || e.Property == TrailLengthProperty
                || e.Property == TrailAutomaticProperty || e.Property == TrailMorphProperty
                || e.Property == TrailShapingProperty
                || e.Property == TrailFadeMsProperty || e.Property == TrailSpeedProperty
                || e.Property == ActiveProperty)
            {
                preview._started = Stopwatch.GetTimestamp();
                preview.ResetScroll();
                preview._trail?.Reset();
            }
            preview.UpdateHook();
            preview.InvalidateVisual();
        }

        private void ResetScroll()
        {
            _scrollMotion.End();
            _scrollLast = 0;
            _scrollImpulses = 0;
        }

        private void UpdateHook()
        {
            var shouldHook = Active && IsLoaded && IsVisible && SystemParameters.ClientAreaAnimation;
            if (shouldHook == _hooked) return;
            _hooked = shouldHook;
            if (shouldHook) _timer.Start();
            else _timer.Stop();
        }

        private void OnTick()
        {
            InvalidateVisual();
        }

        private double Seconds => _hooked
            ? (Stopwatch.GetTimestamp() - _started) / (double)Stopwatch.Frequency
            : StaticSeconds();

        private double StaticSeconds()
        {
            switch (Kind)
            {
                case NativePreviewKind.Click: return Math.Max(.08, DurationMs / 1000.0) * .58;
                case NativePreviewKind.Hold: return .62;
                case NativePreviewKind.Hover: return .55;
                case NativePreviewKind.Scroll: return .34;
                case NativePreviewKind.Trail: return .8;
                default: return .5;
            }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            return new Size(
                double.IsInfinity(availableSize.Width) ? 260 : availableSize.Width,
                double.IsInfinity(availableSize.Height) ? 96 : availableSize.Height);
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            var width = ActualWidth;
            var height = ActualHeight;
            if (width < 24 || height < 24) return;
            if (Kind == NativePreviewKind.Trail)
            {
                _trail ??= new TrailPlayback();
                var options = new TrailOptions(true, TrailSpeed, (int)Math.Round(TrailLength), TrailFadeMs,
                    TrailAutomatic, EffectColorMaterial.ParseArgb(TrailColorHex), TrailMorph, Glow, TrailShaping);
                _trail.Draw(this, dc, Seconds, options);
                return;
            }
            PreviewSurface.Draw(dc, width, height, this);
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, width, height), 8, 8));
            try
            {
                switch (Kind)
                {
                    case NativePreviewKind.Click: DrawClick(dc, width, height); break;
                    case NativePreviewKind.Hold: DrawHold(dc, width, height); break;
                    case NativePreviewKind.Hover: DrawHover(dc, width, height); break;
                    case NativePreviewKind.Scroll: DrawScroll(dc, width, height); break;
                }
            }
            finally
            {
                dc.Pop();
            }
        }

        private float[] EasingSamples()
        {
            if (_easingSamples == null || !string.Equals(_easingCode, Easing, StringComparison.Ordinal))
            {
                _easingCode = Easing;
                _easingSamples = NativePreviewMath.EasingSamples(Easing);
            }
            return _easingSamples;
        }

        private void DrawClick(DrawingContext dc, double width, double height)
        {
            var samples = EasingSamples();
            var peak = NativePreviewMath.Peak(samples);
            var duration = Math.Max(.08, DurationMs / 1000.0);
            var local = Seconds % (duration + .22);
            var progress = Math.Clamp(local / duration, 0, 1);
            var eased = NativePreviewMath.Evaluate(samples, progress);
            var pose = NativePreviewMath.ClickPose(Glow, progress, eased, out var light);
            var maxScale = NativePreviewMath.ClickMaxScale(Glow, peak);
            var sizePx = NativeClickIndicator.EvaluatePixelSize(SizeDip, 1);
            var buffer = NativeClickIndicator.BufferSize(sizePx, 1, maxScale, Glow);
            var scale = Math.Min(1, Math.Min((width - 8) / buffer, (height - 8) / buffer));
            var centre = new Point(width * .5, height * .54);
            dc.PushTransform(new ScaleTransform(scale, scale, centre.X, centre.Y));
            try
            {
                _clickPainter.Draw(dc, centre, Glow, EffectColorMaterial.ParseArgb(ColorHex),
                    SizeDip, pose, light, maxScale);
                PreviewCursor.Draw(dc, centre);
            }
            finally
            {
                dc.Pop();
            }
        }

        private void DrawHold(DrawingContext dc, double width, double height)
        {
            var elapsed = Seconds % 1.8;
            var pose = NativeClickIndicator.HoldPose(elapsed, Breathing);
            var breath = Breathing ? (float)NativeClickIndicator.EvaluateBreathingWave(elapsed) : 0f;
            var light = Glow ? new GlowContour.Light(0, 0, breath, 0, 1) : default;
            var maxScale = Math.Max(pose.Scale, 0.58);
            var sizePx = NativeClickIndicator.EvaluatePixelSize(SizeDip, 1);
            var visual = Math.Max(1, sizePx * maxScale + (Glow ? 14 : 2));
            var scale = Math.Min(1, Math.Min((width - 8) / visual, (height - 8) / visual));
            var centre = new Point(width * .5, height * .54);
            dc.PushTransform(new ScaleTransform(scale, scale, centre.X, centre.Y));
            try
            {
                _clickPainter.Draw(dc, centre, Glow, EffectColorMaterial.ParseArgb(ColorHex),
                    SizeDip, pose, light, maxScale);
                PreviewCursor.Draw(dc, centre);
            }
            finally
            {
                dc.Pop();
            }
        }

        private void DrawHover(DrawingContext dc, double width, double height)
        {
            var angle = Seconds * Math.PI * 2 / 2.6;
            var pointer = new Point(
                width * .5 + Math.Sin(angle) * Math.Min(width * .18, 84),
                height * .5 + Math.Sin(angle * 2) * Math.Min(height * .10, 6));
            pointer.X = Math.Clamp(pointer.X, 12, width - 12);
            pointer.Y = Math.Clamp(pointer.Y, 12, height - 12);
            var sizePx = Math.Max(1, (int)Math.Round(Math.Clamp(HoverSize, 4, 512)));
            var argb = EffectColorMaterial.ParseArgb(HoverFill, unchecked((int)0x60FFFF5A));
            var glow = HoverEffect == HoverDotEffect.Glow
                || (HoverEffect == HoverDotEffect.Follow && AppGlow);
            var key = HashCode.Combine(sizePx, argb, glow, HoverShape);
            if (key != _hoverKey || _hoverBitmap == null)
            {
                _hoverKey = key;
                var bytes = sizePx * sizePx * 4;
                if (_hoverPixels.Length < bytes) _hoverPixels = new byte[bytes];
                HoverDotOverlay.DrawMarker(
                    new HoverDotOverlay.BitmapKey(sizePx, 1, argb, glow, HoverShape),
                    MemoryMarshal.Cast<byte, uint>(_hoverPixels.AsSpan(0, bytes)));
                _hoverBitmap = new WriteableBitmap(sizePx, sizePx, 96, 96, PixelFormats.Pbgra32, null);
                _hoverBitmap.WritePixels(new Int32Rect(0, 0, sizePx, sizePx),
                    _hoverPixels, sizePx * 4, 0);
            }

            var scale = Math.Min(1, (height - 6) / (sizePx + 6.0));
            dc.PushTransform(new ScaleTransform(scale, scale, pointer.X, pointer.Y));
            try
            {
                dc.DrawImage(_hoverBitmap, new Rect(
                    pointer.X - sizePx * .5, pointer.Y - sizePx * .5, sizePx, sizePx));
                PreviewCursor.Draw(dc, pointer);
            }
            finally
            {
                dc.Pop();
            }
        }

        private void DrawScroll(DrawingContext dc, double width, double height)
        {
            var local = Seconds % 2.15;
            var travel = Math.Clamp((int)Math.Round(ScrollTravel), 4, 30);
            if (local < _scrollLast) ResetScroll();
            // Replay four notches using their real timestamps, then let the
            // arrow disappear. A static preview samples the same timeline.
            while (_scrollImpulses < 4 && local >= _scrollImpulses * .17)
            {
                AdvanceScrollTo(_scrollImpulses * .17);
                if (_scrollImpulses == 0) _scrollMotion.Begin(ScrollDirection.Up, travel);
                _scrollMotion.AddImpulse(120);
                _scrollImpulses++;
            }
            AdvanceScrollTo(local);

            var argb = EffectColorMaterial.ParseArgb(ScrollColorHex, unchecked((int)0xFF1E90FF));
            var shape = _scrollMotion.Shape(ScrollStyle, Math.Clamp(ScrollUpStart, 4, 88));
            var changed = _scrollRenderer.Render(shape, ScrollDirection.Up, argb, 1, Glow);
            if (_scrollBitmap == null || _scrollBitmap.PixelWidth != _scrollRenderer.Size)
            {
                var size = _scrollRenderer.Size;
                _scrollBitmap = new WriteableBitmap(size, size, 96, 96, PixelFormats.Pbgra32, null);
                changed = true;
            }
            if (changed)
            {
                var size = _scrollRenderer.Size;
                _scrollBitmap.WritePixels(new Int32Rect(0, 0, size, size),
                    _scrollRenderer.Pixels, size * 4, 0);
            }

            var pointer = new Point(width * .5, height * .64);
            var extent = Math.Max(48, ScrollUpStart + travel + 30);
            var scale = Math.Min(1, Math.Min((height - 4) / extent, (width - 24) / 70));
            var tipY = pointer.Y - ScrollUpStart - _scrollMotion.Offset;
            var half = _scrollRenderer.Size * .5;
            dc.PushTransform(new ScaleTransform(scale, scale, pointer.X, pointer.Y));
            try
            {
                dc.PushOpacity(Math.Clamp(_scrollMotion.Opacity, 0, 1));
                dc.DrawImage(_scrollBitmap, new Rect(
                    pointer.X - half, tipY - half + ScrollGlyphRenderer.TipOffset,
                    _scrollRenderer.Size, _scrollRenderer.Size));
                dc.Pop();
                PreviewCursor.Draw(dc, pointer);
            }
            finally
            {
                dc.Pop();
            }
        }

        private void AdvanceScrollTo(double time)
        {
            // ScrollMotionState deliberately clamps an individual step to 40 ms.
            while (_scrollMotion.IsActive && time - _scrollLast > .04)
            {
                _scrollMotion.Advance(.04);
                _scrollLast += .04;
            }
            _scrollMotion.Advance(time - _scrollLast);
            _scrollLast = time;
        }
    }
}
