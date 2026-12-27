using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using ClickShow.Utility;

namespace ClickShow.UI
{
    /// <summary>
    /// Owns desktop notification cards: eligibility (setting, Windows do-not-disturb
    /// and fullscreen), short-window de-duplication, stacking and queueing.
    /// </summary>
    public sealed class NotificationCenter : IDisposable
    {
        private const int MaxVisible = 3;
        private const int MaxQueued = 6;
        private const double EdgeMargin = 12;
        private const double StackGap = 8;
        private const double ShadowPadding = 14; // Must match NotificationWindow's outer margin.

        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(
            IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

        private readonly Func<bool> _isEnabled;
        private readonly NoticePolicy _policy;
        private readonly List<NotificationWindow> _visible = new List<NotificationWindow>();
        private readonly Queue<AppNotice> _queue = new Queue<AppNotice>();
        private readonly Dispatcher _dispatcher;
        private int _anchorX;
        private int _anchorY;
        private bool _hasAnchor;
        private bool _disposed;

        public NotificationCenter(Func<bool> isEnabled, NoticePolicy policy = null)
        {
            _dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
            _isEnabled = isEnabled;
            _policy = policy ?? new NoticePolicy();
        }

        public int VisibleCount => _visible.Count;

        public void Show(AppNotice notice)
        {
            if (notice == null || string.IsNullOrWhiteSpace(notice.Body))
            {
                return;
            }
            if (!_dispatcher.CheckAccess())
            {
                _dispatcher.BeginInvoke(new Action(() => Show(notice)));
                return;
            }
            if (_disposed || !CanPresent())
            {
                return;
            }
            if (IsActiveDuplicate(notice.DedupeKey))
            {
                return;
            }
            if (!_policy.TryAccept(notice.DedupeKey))
            {
                return;
            }
            if (_visible.Count >= MaxVisible)
            {
                if (_queue.Count >= MaxQueued)
                {
                    _queue.Dequeue();
                }
                _queue.Enqueue(notice);
                return;
            }
            Present(notice);
        }

        private bool IsActiveDuplicate(string dedupeKey)
        {
            if (string.IsNullOrWhiteSpace(dedupeKey))
            {
                return false;
            }
            foreach (var window in _visible)
            {
                if (string.Equals(window.DedupeKey, dedupeKey, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            foreach (var queued in _queue)
            {
                if (string.Equals(queued.DedupeKey, dedupeKey, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private bool CanPresent()
        {
            if (_disposed)
            {
                return false;
            }
            try
            {
                if (_isEnabled != null && !_isEnabled())
                {
                    return false;
                }
            }
            catch
            {
            }
            try
            {
                if (!SystemNotificationState.AreDesktopNotificationsAllowed())
                {
                    return false;
                }
            }
            catch
            {
            }
            try
            {
                if (SilenceChecker.IsForegroundFullscreen())
                {
                    return false;
                }
            }
            catch
            {
            }
            return true;
        }

        private void Present(AppNotice notice)
        {
            var cursor = System.Windows.Forms.Cursor.Position;
            _anchorX = cursor.X;
            _anchorY = cursor.Y;
            _hasAnchor = true;
            NotificationWindow window;
            try
            {
                window = new NotificationWindow(notice);
            }
            catch (Exception ex)
            {
                AppLog.Warn("Failed to create notification window.", ex);
                return;
            }
            window.Closed += (_, _) => OnWindowClosed(window);
            _visible.Add(window);
            try
            {
                window.Show();
                window.UpdateLayout();
                PositionStack();
            }
            catch (Exception ex)
            {
                AppLog.Warn("Failed to show notification window.", ex);
                _visible.Remove(window);
                try
                {
                    window.Close();
                }
                catch
                {
                }
                return;
            }
            if (window.IsVisible && notice.Presented != null)
            {
                try { notice.Presented(); }
                catch (Exception ex) { AppLog.Warn("Notification acknowledgement failed.", ex); }
            }
        }

        private void OnWindowClosed(NotificationWindow window)
        {
            _visible.Remove(window);
            if (_disposed)
            {
                return;
            }
            PositionStack();
            while (_queue.Count > 0 && _visible.Count < MaxVisible)
            {
                var next = _queue.Dequeue();
                if (!CanPresent())
                {
                    _queue.Clear();
                    return;
                }
                Present(next);
            }
        }

        /// <summary>
        /// Stacks cards at the bottom-right of the work area on the monitor under
        /// the pointer, newest at the bottom. Uses physical pixels so mixed-DPI
        /// monitors place consistently.
        /// </summary>
        private void PositionStack()
        {
            if (_visible.Count == 0)
            {
                return;
            }

            if (!_hasAnchor)
            {
                var cursor = System.Windows.Forms.Cursor.Position;
                _anchorX = cursor.X;
                _anchorY = cursor.Y;
                _hasAnchor = true;
            }
            double scale = MonitorHelper.GetDpiScaleForPoint(_anchorX, _anchorY);
            int left, top, width, height;
            if (!MonitorHelper.TryGetMonitorBoundsForPoint(_anchorX, _anchorY, out left, out top, out width, out height))
            {
                var work = SystemParameters.WorkArea;
                left = 0;
                top = 0;
                width = (int)Math.Round(SystemParameters.PrimaryScreenWidth);
                height = (int)Math.Round(SystemParameters.PrimaryScreenHeight);
                scale = 1.0;
            }
            if (scale <= 0)
            {
                scale = 1.0;
            }

            double workRight = left + width;
            double workBottom = top + height;
            double edge = EdgeMargin * scale;
            double gap = StackGap * scale;
            double pad = ShadowPadding * scale;
            double cardRight = workRight - edge;
            double cardBottom = workBottom - edge;

            for (int i = _visible.Count - 1; i >= 0; i--)
            {
                var window = _visible[i];
                var hwnd = new WindowInteropHelper(window).Handle;
                if (hwnd == IntPtr.Zero)
                {
                    continue;
                }
                window.UpdateLayout();
                double dipWidth = window.ActualWidth > 0 ? window.ActualWidth : 408;
                double dipHeight = window.ActualHeight > 0 ? window.ActualHeight : 120;
                double pixelWidth = dipWidth * scale;
                double pixelHeight = dipHeight * scale;
                double cardHeight = Math.Max(1, pixelHeight - pad * 2);

                double windowLeft = cardRight - pixelWidth + pad;
                double windowTop = cardBottom - cardHeight - pad;
                SetWindowPos(
                    hwnd,
                    IntPtr.Zero,
                    (int)Math.Round(windowLeft),
                    (int)Math.Round(windowTop),
                    0,
                    0,
                    SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);

                // Next card sits above this one's card top edge, with a small gap.
                cardBottom = windowTop + pad - gap;
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            _queue.Clear();
            var copy = _visible.ToArray();
            _visible.Clear();
            foreach (var window in copy)
            {
                try
                {
                    window.ForceClose();
                }
                catch
                {
                }
            }
        }
    }
}
