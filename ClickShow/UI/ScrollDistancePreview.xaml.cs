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
        private const int PreviewImpulseCount = 3;
        private double _cursorHotspotX;
        private double _cursorHotspotY;
        private readonly ScrollMotionState _upPreviewMotion = new ScrollMotionState();
        private readonly ScrollMotionState _downPreviewMotion = new ScrollMotionState();
        private long _previewStartTicks;
        private long _previewLastFrameTicks;
        private int _previewImpulses;
        private bool _previewRendering;
        private readonly TranslateTransform _upMovingTransform = new TranslateTransform();
        private readonly TranslateTransform _downMovingTransform = new TranslateTransform();

        public static readonly DependencyProperty ArrowBrushProperty =
            DependencyProperty.Register(
                nameof(ArrowBrush),
                typeof(Brush),
                typeof(ScrollDistancePreview),
                new PropertyMetadata(Brushes.DodgerBlue));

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
            StopPreviewAnimation();
            RefreshCursorIcon();

            _upPreviewMotion.PlaybackRate = PreviewPlaybackRate;
            _downPreviewMotion.PlaybackRate = PreviewPlaybackRate;
            var travel = (int)Math.Round(TravelDistance);
            _upPreviewMotion.Begin(ScrollDirection.Up, travel);
            _downPreviewMotion.Begin(ScrollDirection.Down, travel);
            _previewImpulses = 0;
            _previewStartTicks = Stopwatch.GetTimestamp();
            _previewLastFrameTicks = _previewStartTicks;
            _previewRendering = true;
            CompositionTarget.Rendering += OnPreviewRendering;
            UpMovingGlyph.Opacity = 0;
            DownMovingGlyph.Opacity = 0;
        }

        private void OnPreviewRendering(object sender, EventArgs e)
        {
            var now = Stopwatch.GetTimestamp();
            var elapsedMs = (now - _previewStartTicks) * 1000.0 / Stopwatch.Frequency;
            while (_previewImpulses < PreviewImpulseCount
                   && elapsedMs >= _previewImpulses * PreviewImpulseIntervalMs)
            {
                _upPreviewMotion.AddImpulse(120);
                _downPreviewMotion.AddImpulse(120);
                _previewImpulses++;
            }

            var dt = (now - _previewLastFrameTicks) / (double)Stopwatch.Frequency;
            _previewLastFrameTicks = now;
            _upPreviewMotion.Advance(dt);
            _downPreviewMotion.Advance(dt);
            _upMovingTransform.Y = -_upPreviewMotion.Offset;
            _downMovingTransform.Y = _downPreviewMotion.Offset;
            UpMovingGlyph.Opacity = _upPreviewMotion.Opacity;
            DownMovingGlyph.Opacity = _downPreviewMotion.Opacity;
            UpMovingGlyph.SetScale(ScaleFor(_upPreviewMotion, TravelDistance));
            DownMovingGlyph.SetScale(ScaleFor(_downPreviewMotion, TravelDistance));

            if (!_upPreviewMotion.IsActive && !_downPreviewMotion.IsActive)
            {
                StopPreviewAnimation();
            }
        }

        private static double ScaleFor(ScrollMotionState motion, double maximum)
        {
            var progress = maximum <= 0
                ? 0
                : Math.Clamp(motion.Offset / maximum, 0, 1);
            return 1 - 0.08 * progress;
        }

        private void StopPreviewAnimation()
        {
            if (_previewRendering)
            {
                _previewRendering = false;
                CompositionTarget.Rendering -= OnPreviewRendering;
            }
            _upPreviewMotion.End();
            _downPreviewMotion.End();
            _upMovingTransform.Y = 0;
            _downMovingTransform.Y = 0;
            if (UpMovingGlyph != null)
            {
                UpMovingGlyph.Opacity = 0;
                UpMovingGlyph.SetScale(1);
            }
            if (DownMovingGlyph != null)
            {
                DownMovingGlyph.Opacity = 0;
                DownMovingGlyph.SetScale(1);
            }
        }

        private static void OnDistanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ScrollDistancePreview preview)
            {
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

            Canvas.SetLeft(UpEndGlyph, CenterX - 14);
            Canvas.SetTop(UpEndGlyph, upEndY - 2);
            Canvas.SetLeft(DownEndGlyph, CenterX - 14);
            Canvas.SetTop(DownEndGlyph, downEndY - 14);
            UpEndGlyph.SetScale(0.92);
            DownEndGlyph.SetScale(0.92);

            Canvas.SetLeft(UpMovingGlyph, CenterX - 14);
            Canvas.SetTop(UpMovingGlyph, upStartY - 2);
            Canvas.SetLeft(DownMovingGlyph, CenterX - 14);
            Canvas.SetTop(DownMovingGlyph, downStartY - 14);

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
