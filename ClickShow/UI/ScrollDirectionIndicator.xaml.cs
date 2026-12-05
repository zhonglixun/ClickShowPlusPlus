using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using ClickShow.Utility;
using DrawingPoint = System.Drawing.Point;

namespace ClickShow
{
    public enum ScrollDirection
    {
        Up,
        Down,
        Left,
        Right
    }

    public partial class ScrollDirectionIndicator : Window
    {
        private const int FeedbackLifetimeMs = 900;

        private readonly ScrollMotionState _motion = new ScrollMotionState();
        private readonly TranslateTransform _motionTransform = new TranslateTransform();
        private long _lastFrameTicks;
        private long _lastImpulseTicks;
        private bool _rendering;
        private bool _stopNotified = true;
        private double _startDistance = 24;
        private DrawingPoint _fallbackAnchor = DrawingPoint.Empty;
        private int _overlayLeft = int.MinValue;
        private int _overlayTop = int.MinValue;
        private int _overlayWidth;
        private int _overlayHeight;
        private double _overlayDpi = 1.0;

        public ScrollDirectionIndicator()
        {
            InitializeComponent();
            Glyph.RenderTransform = _motionTransform;
            SourceInitialized += OnSourceInitialized;
            Closed += (_, _) => StopRendering();
        }

        public Func<DrawingPoint> AnchorProvider { get; set; }

        public double PlaybackRate
        {
            get => _motion.PlaybackRate;
            set => _motion.PlaybackRate = Math.Clamp(value, 0.1, 2.0);
        }

        public void AddImpulse(
            Brush brush,
            ScrollDirection direction,
            int delta,
            int maximumOffset,
            double startDistance,
            DrawingPoint fallbackAnchor)
        {
            _stopNotified = false;
            _lastImpulseTicks = Environment.TickCount64;
            _fallbackAnchor = fallbackAnchor;
            _startDistance = Math.Max(0, startDistance);

            if (!_motion.IsActive || direction != _motion.Direction)
            {
                _motion.Begin(direction, maximumOffset);
                Glyph.Direction = direction;
                _motionTransform.X = 0;
                _motionTransform.Y = 0;
                Glyph.SetScale(1);
            }

            _motion.AddImpulse(delta);
            Root.Opacity = _motion.Opacity;
            Glyph.ArrowBrush = brush;

            if (!IsVisible)
            {
                Root.Opacity = 0;
                Show();
                EnsureOverlay(GetAnchor());
            }

            UpdateVisual(GetAnchor(), advanceMotion: false);
            Root.Opacity = _motion.Opacity;
            StartRendering();
        }

        public void StopAndHide()
        {
            StopRendering();
            _motion.End();
            Root.Opacity = 0;
            _motionTransform.X = _motionTransform.Y = 0;
            Glyph.SetScale(1);
            Hide();
            if (!_stopNotified)
            {
                _stopNotified = true;
                FeedbackStopped?.Invoke(this, EventArgs.Empty);
            }
        }

        public event EventHandler FeedbackStopped;

        private DrawingPoint GetAnchor()
        {
            try
            {
                var anchor = AnchorProvider?.Invoke() ?? _fallbackAnchor;
                return anchor.IsEmpty ? _fallbackAnchor : anchor;
            }
            catch
            {
                return _fallbackAnchor;
            }
        }

        private void StartRendering()
        {
            if (_rendering)
            {
                return;
            }

            _rendering = true;
            _lastFrameTicks = Stopwatch.GetTimestamp();
            CompositionTarget.Rendering += OnRendering;
        }

        private void StopRendering()
        {
            if (!_rendering)
            {
                return;
            }

            _rendering = false;
            CompositionTarget.Rendering -= OnRendering;
        }

        private void OnRendering(object sender, EventArgs e)
        {
            if (Environment.TickCount64 - _lastImpulseTicks > FeedbackLifetimeMs)
            {
                StopAndHide();
                return;
            }

            var now = Stopwatch.GetTimestamp();
            var dt = (now - _lastFrameTicks) / (double)Stopwatch.Frequency;
            _lastFrameTicks = now;
            if (dt <= 0)
            {
                return;
            }

            _motion.Advance(dt);
            var anchor = GetAnchor();
            EnsureOverlay(anchor);
            UpdateVisual(anchor, advanceMotion: true);

            if (!_motion.IsActive)
            {
                StopAndHide();
            }
        }

        private void UpdateVisual(DrawingPoint anchor, bool advanceMotion)
        {
            var localX = (anchor.X - _overlayLeft) / Math.Max(0.1, _overlayDpi);
            var localY = (anchor.Y - _overlayTop) / Math.Max(0.1, _overlayDpi);
            var start = _startDistance;

            double left;
            double top;
            switch (_motion.Direction)
            {
                case ScrollDirection.Up:
                    left = localX - 14;
                    top = localY - start - 2;
                    break;
                case ScrollDirection.Down:
                    left = localX - 14;
                    top = localY + start - 14;
                    break;
                case ScrollDirection.Left:
                    left = localX - start - 8;
                    top = localY - 8;
                    break;
                default:
                    left = localX + start - 20;
                    top = localY - 8;
                    break;
            }

            Canvas.SetLeft(Glyph, left);
            Canvas.SetTop(Glyph, top);

            var progress = _motion.MaximumOffset <= 0
                ? 0
                : Math.Clamp(_motion.Offset / _motion.MaximumOffset, 0, 1);
            Glyph.SetScale(1 - 0.08 * progress);
            _motionTransform.X = 0;
            _motionTransform.Y = 0;

            switch (_motion.Direction)
            {
                case ScrollDirection.Up:
                    _motionTransform.Y = -_motion.Offset;
                    break;
                case ScrollDirection.Down:
                    _motionTransform.Y = _motion.Offset;
                    break;
                case ScrollDirection.Left:
                    _motionTransform.X = -_motion.Offset;
                    break;
                case ScrollDirection.Right:
                    _motionTransform.X = _motion.Offset;
                    break;
            }

            if (advanceMotion)
            {
                Root.Opacity = _motion.Opacity;
            }
        }

        private void EnsureOverlay(DrawingPoint anchor)
        {
            if (!MonitorHelper.TryGetMonitorBoundsForPoint(
                    anchor.X,
                    anchor.Y,
                    out var left,
                    out var top,
                    out var width,
                    out var height))
            {
                return;
            }

            var dpi = MonitorHelper.GetDpiScaleForPoint(anchor.X, anchor.Y);
            if (left == _overlayLeft
                && top == _overlayTop
                && width == _overlayWidth
                && height == _overlayHeight
                && Math.Abs(dpi - _overlayDpi) < 0.001)
            {
                return;
            }

            _overlayLeft = left;
            _overlayTop = top;
            _overlayWidth = width;
            _overlayHeight = height;
            _overlayDpi = dpi;

            // 让 WPF 的布局尺寸也覆盖整块显示器；仅改 HWND 尺寸时，
            // Window.Width/Height 的本地值仍可能把内容裁回 80 DIP。
            Width = Math.Max(1, width / dpi);
            Height = Math.Max(1, height / dpi);

            var handle = new WindowInteropHelper(this).Handle;
            if (handle == IntPtr.Zero)
            {
                return;
            }

            WindowHelper.SetWindowPos(
                handle,
                (IntPtr)WindowHelper.SpecialWindowHandles.HWND_TOPMOST,
                left,
                top,
                width,
                height,
                WindowHelper.SetWindowPosFlags.SWP_NOACTIVATE);
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            WindowHelper.SetWindowExTransparent(new WindowInteropHelper(this).Handle);
        }
    }
}
