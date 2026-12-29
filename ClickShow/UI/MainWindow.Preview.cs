using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using ClickShow.MouseHook;
using MouseButtons = System.Windows.Forms.MouseButtons;
using Point = System.Drawing.Point;

namespace ClickShow
{
    public partial class MainWindow
    {
        private System.Drawing.Rectangle _previewBounds;

        // Preview clicks share the native input, gesture and drawing paths. Publish only
        // the visible physical rectangle, never send WPF objects to the effects thread.
        private void RefreshPreview(bool force = false)
        {
            if (!IsLoaded || _closed || _runtime.Effects == null) return;
            var bounds = System.Drawing.Rectangle.Empty;
            if (Editing != null && IsActive && PreviewArea.IsVisible && WindowState != WindowState.Minimized
                && PresentationSource.FromVisual(PreviewArea) != null)
            {
                bounds = System.Drawing.Rectangle.Intersect(ScreenBounds(PreviewArea), ScreenBounds(AppearancePage));
            }
            if (!force && bounds == _previewBounds) return;
            _previewBounds = bounds;
            if (bounds.Width <= 0 || bounds.Height <= 0)
                _runtime.SetPreview(IntPtr.Zero, default, null);
            else
                _runtime.SetPreview(new WindowInteropHelper(this).Handle, bounds,
                    EffectStyle.Capture(Editing, Setting));
        }

        private void PreviewLayoutUpdated(object sender, EventArgs e) => RefreshPreview();

        private static System.Drawing.Rectangle ScreenBounds(FrameworkElement element)
        {
            var start = element.PointToScreen(new System.Windows.Point());
            var end = element.PointToScreen(new System.Windows.Point(element.ActualWidth, element.ActualHeight));
            return System.Drawing.Rectangle.FromLTRB((int)Math.Ceiling(start.X), (int)Math.Ceiling(start.Y),
                (int)Math.Floor(end.X), (int)Math.Floor(end.Y));
        }

        // Only the hookless fallback uses WPF pointer events. The native renderer
        // still schedules frames, samples the tip and clips them to the preview.
        private EffectRenderer LocalPreviewEffects =>
            !_closed && IsActive && !_runtime.HookStarted && !_runtime.CaptureArmed
                ? _runtime.Effects : null;

        private Point PreviewPoint(System.Windows.Input.MouseEventArgs e)
        {
            var point = PreviewArea.PointToScreen(e.GetPosition(PreviewArea));
            return new Point((int)Math.Round(point.X), (int)Math.Round(point.Y));
        }

        private void PreviewArea_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (LocalPreviewEffects is not { WantsMotionEvents: true } effects) return;
            var point = PreviewPoint(e);
            if (_previewBounds.Contains(point)) effects.Move(point.X, point.Y);
        }

        private void PreviewArea_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (!_runtime.HookStarted) _runtime.Effects?.LeavePreview();
        }

        // WPF has no horizontal wheel event. Observe both axes once, without
        // consuming the message or blocking the settings page's own scrolling.
        private IntPtr PreviewWheelProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg is NativeMethods.WM_MOUSEWHEEL or NativeMethods.WM_MOUSEHWHEEL
                && LocalPreviewEffects is { } effects
                && TryPreviewWheel(wParam, lParam, _previewBounds, out var point, out var delta))
                effects.Scroll(msg == NativeMethods.WM_MOUSEWHEEL, point, delta);
            return IntPtr.Zero;
        }

        internal static bool TryPreviewWheel(IntPtr wParam, IntPtr lParam, System.Drawing.Rectangle bounds,
            out Point point, out int delta)
        {
            // Both wheel messages use physical screen coordinates, including
            // negative values on displays left of or above the primary display.
            var position = lParam.ToInt64();
            point = new Point(unchecked((short)position), unchecked((short)(position >> 16)));
            delta = unchecked((short)(wParam.ToInt64() >> 16));
            return delta != 0 && bounds.Contains(point);
        }

        private void PreviewArea_MouseDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            // A settings-only window can exist before any renderer has started.
            // With a live hook the same press is already on the input thread.
            if (LocalPreviewEffects is not { } effects) return;
            RefreshPreview(true);
            if (PreviewArea.CaptureMouse())
                ForwardPreviewButton(effects, e, true);
        }

        private void PreviewArea_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!PreviewArea.IsMouseCaptured) return;
            try
            {
                if (!_runtime.HookStarted && _runtime.Effects is { } effects)
                    ForwardPreviewButton(effects, e, false);
            }
            finally
            {
                PreviewArea.ReleaseMouseCapture();
            }
        }

        private void ForwardPreviewButton(EffectRenderer effects, MouseButtonEventArgs e, bool down)
        {
            var button = e.ChangedButton switch
            {
                MouseButton.Right => MouseButtons.Right,
                MouseButton.Middle => MouseButtons.Middle,
                MouseButton.XButton1 => MouseButtons.XButton1,
                MouseButton.XButton2 => MouseButtons.XButton2,
                _ => MouseButtons.Left
            };
            effects.Button(_runtime.MapNativeButton(button), PreviewPoint(e), down);
        }
    }
}
