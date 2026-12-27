using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using ClickShow.UI;
using ClickShow.Utility;

namespace ClickShow
{
    /// <summary>
    /// Compact in-window feedback bar for actions the user just performed in the
    /// settings window (export, import, capture failure). Same visual language as
    /// the desktop notification card, but stays inside the window.
    /// </summary>
    public partial class InlineNotice : UserControl
    {
        private readonly DispatcherTimer _timer;
        private AppNotice _notice;
        private TimeSpan _remaining;
        private bool _dismissing;
        private int _generation;

        public InlineNotice()
        {
            InitializeComponent();
            _timer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromMilliseconds(50)
            };
            _timer.Tick += Timer_Tick;
            Card.MouseEnter += (_, _) => _timer.Stop();
            Card.MouseLeave += (_, _) => StartTimerIfNeeded();
            Loaded += (_, _) => StartTimerIfNeeded();
            Unloaded += (_, _) =>
            {
                _timer.Stop();
                if (_notice != null)
                {
                    _generation++;
                    CompleteDismiss(_generation);
                }
            };
        }

        public bool HasNotice => _notice != null && Visibility == Visibility.Visible;

        public void Show(AppNotice notice)
        {
            if (notice == null || string.IsNullOrWhiteSpace(notice.Body))
            {
                return;
            }

            _generation++;
            _timer.Stop();
            _dismissing = false;
            _notice = notice;
            _remaining = notice.ResolveDuration();
            MessageText.Text = notice.Body;
            NoticeVisuals.Apply(IconTile, IconGlyph, notice.Severity);
            if (notice.HasAction)
            {
                ActionButton.Content = notice.ActionLabel;
                ActionButton.Visibility = Visibility.Visible;
            }
            else
            {
                ActionButton.Visibility = Visibility.Collapsed;
            }

            BeginAnimation(OpacityProperty, null);
            SlideTransform.BeginAnimation(TranslateTransform.YProperty, null);
            Visibility = Visibility.Visible;
            if (SystemParameters.ClientAreaAnimation)
            {
                var duration = TimeSpan.FromMilliseconds(180);
                var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration)
                {
                    EasingFunction = ease
                });
                SlideTransform.BeginAnimation(
                    TranslateTransform.YProperty,
                    new DoubleAnimation(10, 0, duration) { EasingFunction = ease });
            }
            else
            {
                Opacity = 1;
                SlideTransform.Y = 0;
            }

            StartTimerIfNeeded();
        }

        private void StartTimerIfNeeded()
        {
            if (IsLoaded && _notice != null && !_dismissing && !Card.IsMouseOver && _remaining > TimeSpan.Zero)
            {
                _timer.Start();
            }
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (_notice == null || _dismissing)
            {
                return;
            }
            _remaining -= _timer.Interval;
            if (_remaining <= TimeSpan.Zero)
            {
                Dismiss();
            }
        }

        private void ActionButton_Click(object sender, RoutedEventArgs e)
        {
            if (_dismissing || _notice?.HasAction != true)
            {
                return;
            }
            var action = _notice.Action;
            Dismiss();
            try
            {
                action();
            }
            catch (Exception ex)
            {
                AppLog.Warn("Inline notice action failed.", ex);
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Dismiss();
        }

        public void Dismiss()
        {
            if (_notice == null || _dismissing)
            {
                return;
            }
            _dismissing = true;
            _timer.Stop();
            var generation = _generation;
            if (!SystemParameters.ClientAreaAnimation)
            {
                CompleteDismiss(generation);
                return;
            }
            var duration = TimeSpan.FromMilliseconds(120);
            var fade = new DoubleAnimation(Opacity, 0, duration)
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            fade.Completed += (_, _) => CompleteDismiss(generation);
            BeginAnimation(OpacityProperty, fade);
            SlideTransform.BeginAnimation(
                TranslateTransform.YProperty,
                new DoubleAnimation(0, 8, duration));
        }

        private void CompleteDismiss(int generation)
        {
            if (generation != _generation)
            {
                return;
            }
            Visibility = Visibility.Collapsed;
            _notice = null;
            _dismissing = false;
            BeginAnimation(OpacityProperty, null);
            SlideTransform.BeginAnimation(TranslateTransform.YProperty, null);
            Opacity = 1;
            SlideTransform.Y = 0;
        }
    }
}
