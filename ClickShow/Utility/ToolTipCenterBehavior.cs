using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

namespace ClickShow.Utility
{
    public static class ToolTipCenterBehavior
    {
        private static bool _registered;

        public static void Register()
        {
            if (_registered)
            {
                return;
            }

            _registered = true;
            EventManager.RegisterClassHandler(
                typeof(ToolTip),
                ToolTip.OpenedEvent,
                new RoutedEventHandler(OnToolTipOpened));
        }

        private static void OnToolTipOpened(object sender, RoutedEventArgs e)
        {
            if (sender is not ToolTip toolTip
                || toolTip.PlacementTarget is not FrameworkElement target)
            {
                return;
            }

            toolTip.Dispatcher.BeginInvoke(
                DispatcherPriority.Loaded,
                new Action(() =>
                {
                    if (!toolTip.IsOpen)
                    {
                        return;
                    }

                    toolTip.Placement = PlacementMode.Bottom;
                    toolTip.HorizontalOffset = 0d;
                    toolTip.VerticalOffset = 6d;
                    toolTip.Dispatcher.BeginInvoke(
                        DispatcherPriority.Background,
                        new Action(() => CenterToolTip(toolTip, target)));
                    toolTip.Dispatcher.BeginInvoke(
                        DispatcherPriority.Background,
                        new Action(() => CenterToolTip(toolTip, target)));
                }));
        }

        private static void CenterToolTip(ToolTip toolTip, FrameworkElement target)
        {
            if (!toolTip.IsOpen || toolTip.ActualWidth <= 0 || target.ActualWidth <= 0)
            {
                return;
            }

            var dpi = VisualTreeHelper.GetDpi(toolTip);
            var targetCenter = target.PointToScreen(new Point(target.ActualWidth / 2d, 0d));
            var tooltipCenter = toolTip.PointToScreen(new Point(toolTip.ActualWidth / 2d, 0d));
            toolTip.HorizontalOffset += (targetCenter.X - tooltipCenter.X) / dpi.DpiScaleX;
        }
    }
}
