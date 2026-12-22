using ClickShow.Settings;
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ClickShow
{
    public partial class ScrollDistancePreview : UserControl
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

        private const double CenterX = 101;
        private const double CenterY = 81;
        private const double PreviewPlaybackRate = 0.55;
        private const int PreviewImpulseIntervalMs = 110;
        private const int PreviewImpulseCount = 5;
        private double _cursorHotspotX;
        private double _cursorHotspotY;
        // The tracks have independent origins but identical timing and travel.
        private readonly ScrollMotionState _motion = new() { PlaybackRate = PreviewPlaybackRate };
        private readonly PreviewGlyph _upEnd = new(), _downEnd = new();
        private readonly PreviewGlyph _upMoving = new(), _downMoving = new();

        private sealed class PreviewGlyph
        {
            private readonly ScrollGlyphRenderer _renderer = new();
            private WriteableBitmap _bitmap;

            public void Update(Image image, ScrollDirection direction, ScrollShape shape, int argb, bool glow)
            {
                const int scale = 3;
                if (!_renderer.Render(shape, direction, argb, scale, glow)) return;
                if (_bitmap == null)
                {
                    _bitmap = new WriteableBitmap(_renderer.Size, _renderer.Size,
                        96 * scale, 96 * scale, PixelFormats.Pbgra32, null);
                    image.Width = image.Height = ScrollGlyphRenderer.SizeDip;
                    image.Source = _bitmap;
                }
                _bitmap.WritePixels(new Int32Rect(0, 0, _renderer.Size, _renderer.Size),
                    _renderer.Pixels, _renderer.Size * 4, 0);
            }
        }
        private long _previewStartTicks;
        private long _previewLastFrameTicks;
        private int _previewImpulses;
        private static readonly DependencyPropertyKey IsPlayingPropertyKey =
            DependencyProperty.RegisterReadOnly(nameof(IsPlaying), typeof(bool), typeof(ScrollDistancePreview),
                new PropertyMetadata(false));

        public static readonly DependencyProperty IsPlayingProperty = IsPlayingPropertyKey.DependencyProperty;
        public bool IsPlaying => (bool)GetValue(IsPlayingProperty);

        private readonly TranslateTransform _upMovingTransform = new TranslateTransform();
        private readonly TranslateTransform _downMovingTransform = new TranslateTransform();

        public static readonly DependencyProperty ArrowBrushProperty =
            DependencyProperty.Register(
                nameof(ArrowBrush),
                typeof(Brush),
                typeof(ScrollDistancePreview),
                new PropertyMetadata(Brushes.DodgerBlue, OnAppearanceChanged));

        public static readonly DependencyProperty GlowProperty =
            DependencyProperty.Register(nameof(Glow), typeof(bool), typeof(ScrollDistancePreview),
                new PropertyMetadata(false, OnAppearanceChanged));

        public bool Glow
        {
            get => (bool)GetValue(GlowProperty);
            set => SetValue(GlowProperty, value);
        }

        public static readonly DependencyProperty ScrollStyleProperty =
            DependencyProperty.Register(nameof(ScrollStyle), typeof(ScrollFeedbackStyle),
                typeof(ScrollDistancePreview), new PropertyMetadata(ScrollFeedbackStyle.Push, OnAppearanceChanged));

        public ScrollFeedbackStyle ScrollStyle
        {
            get => (ScrollFeedbackStyle)GetValue(ScrollStyleProperty);
            set => SetValue(ScrollStyleProperty, value);
        }

        private int ArrowArgb
        {
            get
            {
                var brush = ArrowBrush as SolidColorBrush ?? Brushes.DodgerBlue;
                var c = brush.Color;
                return (int)Math.Round(c.A * brush.Opacity) << 24 | c.R << 16 | c.G << 8 | c.B;
            }
        }

        private static void OnAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var preview = (ScrollDistancePreview)d;
            if (preview.DownMovingGlyph == null) return;
            preview.UpdateEndpoints();
            if (preview.IsPlaying) preview.ShowMotion();
        }

        private void UpdateEndpoints()
        {
            var color = ArrowArgb;
            _upEnd.Update(UpEndGlyph, ScrollDirection.Up,
                ScrollShape.Create(ScrollStyle, UpStartDistance + TravelDistance, .2, 0, .6, .55), color, Glow);
            _downEnd.Update(DownEndGlyph, ScrollDirection.Down,
                ScrollShape.Create(ScrollStyle, DownStartDistance + TravelDistance, .2, 0, .6, .55), color, Glow);
        }

        public static readonly DependencyProperty UpStartDistanceProperty =
            DependencyProperty.Register(
                nameof(UpStartDistance),
                typeof(double),
                typeof(ScrollDistancePreview),
                new PropertyMetadata(24d, OnDistanceChanged));

        public static readonly DependencyProperty DownStartDistanceProperty =
            DependencyProperty.Register(
                nameof(DownStartDistance),
                typeof(double),
                typeof(ScrollDistancePreview),
                new PropertyMetadata(34d, OnDistanceChanged));

        public static readonly DependencyProperty TravelDistanceProperty =
            DependencyProperty.Register(
                nameof(TravelDistance),
                typeof(double),
                typeof(ScrollDistancePreview),
                new PropertyMetadata(18d, OnDistanceChanged));

        public ScrollDistancePreview()
        {
            InitializeComponent();
            UpMovingGlyph.RenderTransform = _upMovingTransform;
            DownMovingGlyph.RenderTransform = _downMovingTransform;
            Loaded += (_, _) =>
            {
                RefreshCursorIcon();
                UpdateGeometry();
            };
            MouseEnter += (_, _) => RefreshCursorIcon();
            IsEnabledChanged += OnAvailabilityChanged;
            IsVisibleChanged += OnAvailabilityChanged;
            DataContextChanged += (_, _) => Stop();
            Unloaded += (_, _) => Stop();
        }

        private void OnAvailabilityChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (!IsEnabled || !IsVisible) Stop();
        }

        public double UpStartDistance
        {
            get => (double)GetValue(UpStartDistanceProperty);
            set => SetValue(UpStartDistanceProperty, value);
        }

        public double DownStartDistance
        {
            get => (double)GetValue(DownStartDistanceProperty);
            set => SetValue(DownStartDistanceProperty, value);
        }

        public double TravelDistance
        {
            get => (double)GetValue(TravelDistanceProperty);
            set => SetValue(TravelDistanceProperty, value);
        }

        public Brush ArrowBrush
        {
            get => (Brush)GetValue(ArrowBrushProperty);
            set => SetValue(ArrowBrushProperty, value);
        }

        public void Play()
        {
            if (IsPlaying || !IsEnabled || !IsVisible || !IsLoaded) return;
            RefreshCursorIcon();

            UpEndGlyph.Opacity = DownEndGlyph.Opacity = .10;
            _motion.Begin(ScrollDirection.Up, (int)Math.Round(TravelDistance));
            _previewImpulses = 0;
            _previewStartTicks = Stopwatch.GetTimestamp();
            _previewLastFrameTicks = _previewStartTicks;
            CompositionTarget.Rendering += OnPreviewRendering;
            SetValue(IsPlayingPropertyKey, true);
        }

        private void OnPreviewRendering(object sender, EventArgs e)
        {
            if (!IsPlaying) return;
            var now = Stopwatch.GetTimestamp();
            var elapsedMs = (now - _previewStartTicks) * 1000.0 / Stopwatch.Frequency;
            while (_previewImpulses < PreviewImpulseCount
                   && elapsedMs >= _previewImpulses * PreviewImpulseIntervalMs)
            {
                _motion.AddImpulse(120);
                _previewImpulses++;
            }

            var dt = (now - _previewLastFrameTicks) / (double)Stopwatch.Frequency;
            _previewLastFrameTicks = now;
            _motion.Advance(dt);
            if (!_motion.IsActive)
            {
                Stop();
                return;
            }

            ShowMotion();
        }

        private void ShowMotion()
        {
            bool move = SystemParameters.ClientAreaAnimation;
            var color = ArrowArgb;
            _upMovingTransform.Y = move ? -_motion.Offset : 0;
            _downMovingTransform.Y = move ? _motion.Offset : 0;
            UpMovingGlyph.Opacity = DownMovingGlyph.Opacity = _motion.Opacity;
            ScrollShape Shape(double start) => move ? _motion.Shape(ScrollStyle, start)
                : ScrollShape.Create(ScrollStyle, start, .2, 0, .6, .55);
            _upMoving.Update(UpMovingGlyph, ScrollDirection.Up, Shape(UpStartDistance), color, Glow);
            _downMoving.Update(DownMovingGlyph, ScrollDirection.Down, Shape(DownStartDistance), color, Glow);
        }

        public void Stop()
        {
            if (!IsPlaying) return;
            CompositionTarget.Rendering -= OnPreviewRendering;
            _motion.End();
            UpEndGlyph.Opacity = DownEndGlyph.Opacity = .36;
            _upMovingTransform.Y = 0;
            _downMovingTransform.Y = 0;
            UpMovingGlyph.Opacity = DownMovingGlyph.Opacity = 0;
            SetValue(IsPlayingPropertyKey, false);
        }

        private static void OnDistanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ScrollDistancePreview preview)
            {
                if (e.Property == TravelDistanceProperty && preview.IsPlaying)
                {
                    preview._motion.SetTravel((int)Math.Round(preview.TravelDistance));
                }
                preview.UpdateGeometry();
            }
        }

        private void UpdateGeometry()
        {
            if (Plot == null)
            {
                return;
            }

            var upStartY = CenterY - UpStartDistance;
            var downStartY = CenterY + DownStartDistance;
            var upEndY = upStartY - Math.Max(1, TravelDistance);
            var downEndY = downStartY + Math.Max(1, TravelDistance);

            // Both the fallback glyph and the captured cursor use their hotspot
            // as the anchor, so the vertical path passes through the actual tip.
            Canvas.SetLeft(CursorGlyph, CenterX);
            Canvas.SetTop(CursorGlyph, CenterY);
            Canvas.SetLeft(CursorImage, CenterX - _cursorHotspotX);
            Canvas.SetTop(CursorImage, CenterY - _cursorHotspotY);
            Canvas.SetLeft(AnchorDot, CenterX - 2);
            Canvas.SetTop(AnchorDot, CenterY - 2);

            UpTrack.X1 = CenterX;
            UpTrack.X2 = CenterX;
            UpTrack.Y1 = upStartY;
            UpTrack.Y2 = upEndY;
            DownTrack.X1 = CenterX;
            DownTrack.X2 = CenterX;
            DownTrack.Y1 = downStartY;
            DownTrack.Y2 = downEndY;

            Canvas.SetLeft(UpStartDot, CenterX - 3);
            Canvas.SetTop(UpStartDot, upStartY - 3);
            Canvas.SetLeft(DownStartDot, CenterX - 3);
            Canvas.SetTop(DownStartDot, downStartY - 3);

            const double half = ScrollGlyphRenderer.SizeDip / 2d;
            const double tip = ScrollGlyphRenderer.TipOffset;
            Canvas.SetLeft(UpEndGlyph, CenterX - half);
            Canvas.SetTop(UpEndGlyph, upEndY - half + tip);
            Canvas.SetLeft(DownEndGlyph, CenterX - half);
            Canvas.SetTop(DownEndGlyph, downEndY - half - tip);
            Canvas.SetLeft(UpMovingGlyph, CenterX - half);
            Canvas.SetTop(UpMovingGlyph, upStartY - half + tip);
            Canvas.SetLeft(DownMovingGlyph, CenterX - half);
            Canvas.SetTop(DownMovingGlyph, downStartY - half - tip);
            UpdateEndpoints();
            if (IsPlaying) ShowMotion();

            UpValueText.Text = $"{UpStartDistance:0} → {UpStartDistance + TravelDistance:0} px";
            DownValueText.Text = $"{DownStartDistance:0} → {DownStartDistance + TravelDistance:0} px";
            Canvas.SetLeft(UpValueText, CenterX + 18);
            Canvas.SetTop(UpValueText, (upStartY + upEndY) / 2 - 7);
            Canvas.SetLeft(DownValueText, CenterX + 18);
            Canvas.SetTop(DownValueText, (downStartY + downEndY) / 2 - 7);
        }

        private void RefreshCursorIcon()
        {
            try
            {
                // Use the user's configured system arrow. Cursor.Current may be
                // a transient busy/app-starting cursor while the window loads.
                var handle = System.Windows.Forms.Cursors.Arrow.Handle;
                var source = Imaging.CreateBitmapSourceFromHIcon(
                    handle,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();

                var hotspotX = 0;
                var hotspotY = 0;
                if (GetIconInfo(handle, out var info))
                {
                    hotspotX = info.HotspotX;
                    hotspotY = info.HotspotY;
                    if (info.MaskBitmap != IntPtr.Zero)
                    {
                        DeleteObject(info.MaskBitmap);
                    }
                    if (info.ColorBitmap != IntPtr.Zero)
                    {
                        DeleteObject(info.ColorBitmap);
                    }
                }

                const double maximumSize = 32;
                var scale = Math.Min(
                    1,
                    Math.Min(maximumSize / source.PixelWidth, maximumSize / source.PixelHeight));
                CursorImage.Width = source.PixelWidth * scale;
                CursorImage.Height = source.PixelHeight * scale;
                _cursorHotspotX = hotspotX * scale;
                _cursorHotspotY = hotspotY * scale;
                CursorImage.Source = source;
                CursorImage.Visibility = Visibility.Visible;
                CursorGlyph.Visibility = Visibility.Collapsed;
                Canvas.SetLeft(CursorImage, CenterX - _cursorHotspotX);
                Canvas.SetTop(CursorImage, CenterY - _cursorHotspotY);
            }
            catch
            {
                CursorImage.Source = null;
                CursorImage.Visibility = Visibility.Collapsed;
                CursorGlyph.Visibility = Visibility.Visible;
            }
        }
    }
}
