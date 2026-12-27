using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using ClickShow.Utility;

namespace ClickShow.UI
{
    /// <summary>
    /// Hover companion for the theme palette: five staggered clicks, each drawn
    /// with the real Glow shader or the classic stroke and the preset's own colours.
    /// </summary>
    public sealed class PresetHoverPreview : FrameworkElement
    {
        private const double StageHeight = 78;
        private readonly DispatcherTimer _timer = new(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };
        private readonly NativeClickPainter[] _painters =
        {
            new(), new(), new(), new(), new()
        };
        private readonly string[] _colors = { "#FF3B82F6", "#FF22C55E", "#FFF97316", "#FF9CA3AF", "#FF8B5CF6" };
        private readonly string[] _labels = { "Left", "Middle", "Right", "X1", "X2" };
        private int[] _argb = { unchecked((int)0xFF3B82F6), unchecked((int)0xFF22C55E), unchecked((int)0xFFF97316), unchecked((int)0xFF9CA3AF), unchecked((int)0xFF8B5CF6) };
        private bool _glow;
        private double _sizeDip = 150;
        private double _durationMs = 400;
        private string _easing = "Linear";
        private float[] _easingSamples;
        private string _easingCode;
        private long _started = Stopwatch.GetTimestamp();
        private bool _hooked;
        private bool _active;

        public PresetHoverPreview()
        {
            Loaded += (_, _) => UpdateHook();
            Unloaded += (_, _) => UpdateHook();
            IsVisibleChanged += (_, _) => UpdateHook();
            _timer.Tick += (_, _) => InvalidateVisual();
        }

        public void Configure(string[] colors, bool glow, double sizeDip, double durationMs, string easing,
            string[] labels = null)
        {
            if (colors != null)
            {
                for (var i = 0; i < 5; i++)
                {
                    _colors[i] = i < colors.Length && !string.IsNullOrWhiteSpace(colors[i])
                        ? colors[i]
                        : "#FF3B82F6";
                    _argb[i] = EffectColorMaterial.ParseArgb(_colors[i]);
                }
            }
            if (labels != null)
            {
                for (var i = 0; i < 5 && i < labels.Length; i++)
                    _labels[i] = labels[i] ?? "";
            }
            _glow = glow;
            _sizeDip = Math.Clamp(sizeDip, 30, 300);
            _durationMs = Math.Clamp(durationMs, 100, 900);
            if (!string.Equals(_easing, easing, StringComparison.Ordinal))
            {
                _easing = easing ?? "Linear";
                _easingSamples = null;
                _easingCode = null;
            }
            _started = Stopwatch.GetTimestamp();
            InvalidateVisual();
        }

        public void SetActive(bool active)
        {
            _active = active;
            if (active)
            {
                _started = Stopwatch.GetTimestamp();
                InvalidateVisual();
            }
            UpdateHook();
        }

        private float[] EasingSamples()
        {
            if (_easingSamples == null || !string.Equals(_easingCode, _easing, StringComparison.Ordinal))
            {
                _easingCode = _easing;
                _easingSamples = NativePreviewMath.EasingSamples(_easing);
            }
            return _easingSamples;
        }

        private void UpdateHook()
        {
            var shouldHook = _active && IsLoaded && IsVisible && SystemParameters.ClientAreaAnimation;
            if (shouldHook == _hooked) return;
            _hooked = shouldHook;
            if (shouldHook) _timer.Start();
            else _timer.Stop();
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            return new Size(
                double.IsInfinity(availableSize.Width) ? 430 : availableSize.Width,
                double.IsInfinity(availableSize.Height) ? 108 : availableSize.Height);
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            var width = ActualWidth;
            var height = ActualHeight;
            if (width < 100 || height < 48) return;
            var cellWidth = width / 5.0;
            var stageTop = 3.0;
            var stageHeight = Math.Min(StageHeight, height - 26);
            if (stageHeight < 24) return;

            var surface = TryFindResource("PreviewSurface") as Brush
                ?? new SolidColorBrush(Color.FromArgb(24, 128, 128, 128));
            var edge = TryFindResource("CardBorder") as Brush
                ?? new SolidColorBrush(Color.FromArgb(40, 128, 128, 128));
            var labelBrush = TryFindResource("TextSecondary") as Brush ?? Brushes.Gray;
            var fontFamily = TryFindResource("TextFont") as FontFamily
                ?? new FontFamily("Segoe UI");
            var dpi = VisualTreeHelper.GetDpi(this);
            // The hover panel is a short visual sample: slow it slightly so the
            // five staggered keys read clearly, while keeping the chosen easing.
            var duration = Math.Clamp(_durationMs * 1.55, 620, 1000) / 1000.0;
            var interval = Math.Min(.20, duration * .27);
            var cycle = interval * 4 + duration + .18;
            var seconds = _hooked
                ? (Stopwatch.GetTimestamp() - _started) / (double)Stopwatch.Frequency
                : .32;
            var t = seconds % cycle;
            var samples = EasingSamples();
            var peak = NativePreviewMath.Peak(samples);
            var maxScale = NativePreviewMath.ClickMaxScale(_glow, peak);
            var sizePx = NativeClickIndicator.EvaluatePixelSize(_sizeDip, 1);
            var buffer = Math.Max(1, NativeClickIndicator.BufferSize(sizePx, 1, maxScale, _glow));
            var fit = Math.Min(1, Math.Min((cellWidth - 10) / buffer, (stageHeight - 8) / buffer));

            for (var i = 0; i < 5; i++)
            {
                var cell = new Rect(i * cellWidth + 2, stageTop, cellWidth - 4, stageHeight);
                dc.DrawRoundedRectangle(surface, new Pen(edge, 1), cell, 8, 8);
                var local = t - i * interval;
                if (local < 0 || local > duration) local = double.NaN;
                if (double.IsNaN(local)) continue;
                var progress = Math.Clamp(local / duration, 0, 1);
                var eased = NativePreviewMath.Evaluate(samples, progress);
                var pose = NativePreviewMath.ClickPose(_glow, progress, eased, out var light);
                var centre = new Point(cell.X + cell.Width * .5, cell.Y + cell.Height * .52);
                dc.PushClip(new RectangleGeometry(cell, 8, 8));
                dc.PushTransform(new ScaleTransform(fit, fit, centre.X, centre.Y));
                try
                {
                    _painters[i].Draw(dc, centre, _glow, _argb[i], _sizeDip, pose, light, maxScale);
                    PreviewCursor.Draw(dc, centre);
                }
                finally
                {
                    dc.Pop();
                    dc.Pop();
                }
            }

            for (var i = 0; i < 5; i++)
            {
                var text = new FormattedText(
                    _labels[i] ?? "", System.Globalization.CultureInfo.CurrentUICulture,
                    FlowDirection.LeftToRight, new Typeface(fontFamily, FontStyles.Normal,
                        FontWeights.Normal, FontStretches.Normal), 11.5, labelBrush, dpi.PixelsPerDip);
                dc.DrawText(text, new Point(
                    i * cellWidth + (cellWidth - text.Width) * .5,
                    stageTop + stageHeight + 3));
            }
        }
    }
}
