using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using ClickShow.Utility;

namespace ClickShow.UI
{
    /// <summary>
    /// A single Fluent desktop notice card. It never activates or steals focus,
    /// pauses its countdown while hovered, and destroys itself when dismissed.
    /// </summary>
    public partial class NotificationWindow : Window
    {
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int value);

        private readonly AppNotice _notice;
        private readonly TranslateTransform _slide = new TranslateTransform();
        private readonly DispatcherTimer _timer;
        private TimeSpan _remaining;
        private bool _hovering;
        private bool _closing;
        private bool _actionInvoked;

        public string DedupeKey => _notice.DedupeKey;

        public NotificationWindow(AppNotice notice)
        {
            _notice = notice ?? throw new ArgumentNullException(nameof(notice));
            InitializeComponent();
            Root.RenderTransform = _slide;

            TitleText.Text = notice.Title ?? "";
            if (string.IsNullOrWhiteSpace(TitleText.Text))
            {
                TitleText.Visibility = Visibility.Collapsed;
            }
            BodyText.Text = notice.Body ?? "";
            NoticeVisuals.Apply(IconTile, IconGlyph, notice.Severity);

            if (notice.HasAction)
            {
                ActionButton.Content = notice.ActionLabel;
                ActionButton.Visibility = Visibility.Visible;
                BodyText.Cursor = Cursors.Hand;
                BodyText.MouseLeftButtonUp += BodyText_MouseLeftButtonUp;
            }

            Card.MouseEnter += (_, _) => _hovering = true;
            Card.MouseLeave += (_, _) => _hovering = false;
            SourceInitialized += OnSourceInitialized;
            Loaded += OnLoaded;

            _remaining = notice.ResolveDuration();
            _timer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromMilliseconds(50)
            };
            _timer.Tick += Timer_Tick;
            Closed += (_, _) => _timer.Stop();
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            var handle = new WindowInteropHelper(this).Handle;
            if (handle == IntPtr.Zero)
            {
                return;
            }
            // Tool window: no Alt+Tab entry. No-activate: clicking never pulls focus.
            var style = GetWindowLong(handle, GWL_EXSTYLE);
            SetWindowLong(handle, GWL_EXSTYLE, style | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (SystemParameters.ClientAreaAnimation)
            {
                var duration = TimeSpan.FromMilliseconds(230);
                var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration)
                {
                    EasingFunction = ease
                });
                _slide.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(26, 0, duration)
                {
                    EasingFunction = ease
                });
            }
            else
            {
                Opacity = 1;
            }

            if (_remaining > TimeSpan.Zero)
            {
                _timer.Start();
            }
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (_closing || _hovering)
            {
                return;
            }
            _remaining -= _timer.Interval;
            if (_remaining <= TimeSpan.Zero)
            {
                Dismiss();
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            Dismiss();
        }

        private void ActionButton_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            InvokeAction();
        }

        private void BodyText_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            InvokeAction();
        }

        private void InvokeAction()
        {
            if (_actionInvoked)
            {
                return;
            }
            _actionInvoked = true;
            var action = _notice.Action;
            Dismiss();
            if (action == null)
            {
                return;
            }
            try
            {
                action();
            }
            catch (Exception ex)
            {
                AppLog.Warn("Notification action failed.", ex);
            }
        }

        /// <summary>Animated dismissal used by timeout, close button and actions.</summary>
        public void Dismiss()
        {
            if (_closing)
            {
                return;
            }
            _closing = true;
            _timer.Stop();
            if (!IsVisible)
            {
                Close();
                return;
            }
            if (!SystemParameters.ClientAreaAnimation || !IsLoaded)
            {
                Close();
                return;
            }

            var duration = TimeSpan.FromMilliseconds(140);
            var ease = new CubicEase { EasingMode = EasingMode.EaseIn };
            var fade = new DoubleAnimation(Opacity, 0, duration)
            {
                EasingFunction = ease
            };
            fade.Completed += (_, _) =>
            {
                if (IsVisible)
                {
                    Close();
                }
            };
            BeginAnimation(OpacityProperty, fade);
            _slide.BeginAnimation(
                TranslateTransform.XProperty,
                new DoubleAnimation(0, 20, duration) { EasingFunction = ease });
        }

        /// <summary>Immediate close for application shutdown, bypassing animations.</summary>
        public void ForceClose()
        {
            _closing = true;
            _timer.Stop();
            BeginAnimation(OpacityProperty, null);
            _slide.BeginAnimation(TranslateTransform.XProperty, null);
            Close();
        }
    }
}
