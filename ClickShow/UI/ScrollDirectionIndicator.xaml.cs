using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using ClickShow.Utility;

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
        private readonly ScrollMotionState _motion = new ScrollMotionState();
        private readonly TranslateTransform _motionTransform = new TranslateTransform();
        private long _lastFrameTicks;
        private bool _rendering;

        public ScrollDirectionIndicator()
        {
            InitializeComponent();
            Glyph.RenderTransform = _motionTransform;
            SourceInitialized += OnSourceInitialized;
            Closed += (_, _) => StopRendering();
        }

        public double PlaybackRate
        {
            get => _motion.PlaybackRate;
            set => _motion.PlaybackRate = Math.Clamp(value, 0.1, 2.0);
        }

        public void AddImpulse(Brush brush, ScrollDirection direction, int delta, int maximumOffset)
        {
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
                Show();
            }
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
            var now = Stopwatch.GetTimestamp();
            var dt = (now - _lastFrameTicks) / (double)Stopwatch.Frequency;
            _lastFrameTicks = now;
            if (dt <= 0)
            {
                return;
            }

            _motion.Advance(dt);
            var progress = _motion.MaximumOffset <= 0
                ? 0
                : Math.Clamp(_motion.Offset / _motion.MaximumOffset, 0, 1);
            var scale = 1 - 0.08 * progress;
            Glyph.SetScale(scale);

            switch (_motion.Direction)
            {
                case ScrollDirection.Up:
                    _motionTransform.X = 0;
                    _motionTransform.Y = -_motion.Offset;
                    break;
                case ScrollDirection.Down:
                    _motionTransform.X = 0;
                    _motionTransform.Y = _motion.Offset;
                    break;
                case ScrollDirection.Left:
                    _motionTransform.X = -_motion.Offset;
                    _motionTransform.Y = 0;
                    break;
                case ScrollDirection.Right:
                    _motionTransform.X = _motion.Offset;
                    _motionTransform.Y = 0;
                    break;
            }
            Root.Opacity = _motion.Opacity;

            if (!_motion.IsActive)
            {
                StopAndHide();
            }
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            WindowHelper.SetWindowExTransparent(new WindowInteropHelper(this).Handle);
        }
    }
}
