using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ClickShow.Utility;

namespace ClickShow
{
    public partial class MainWindow
    {
        private RadioButton _hoveredPresetCard;

        private void InitializePresetHoverPreview()
        {
            if (LayoutPresetGrid == null || PresetHoverLayer == null)
            {
                return;
            }
            foreach (UIElement child in LayoutPresetGrid.Children)
            {
                if (child is RadioButton card)
                {
                    card.MouseEnter += PresetCard_MouseEnter;
                    card.MouseLeave += PresetCard_MouseLeave;
                }
            }
        }

        private void PresetCard_MouseEnter(object sender, MouseEventArgs e)
        {
            if (sender is RadioButton card && card.IsEnabled && AppearancePage.IsVisible)
            {
                ShowPresetHoverPreview(card);
            }
        }

        private void PresetCard_MouseLeave(object sender, MouseEventArgs e)
        {
            if (ReferenceEquals(sender, _hoveredPresetCard))
            {
                HidePresetHoverPreview();
            }
        }

        private void ShowPresetHoverPreview(RadioButton card)
        {
            if (Setting == null || Editing == null || PresetHoverPreviewControl == null)
            {
                return;
            }
            _hoveredPresetCard = card;
            UpdatePresetHoverPreviewContent();
            PresetHoverLayer.Visibility = Visibility.Visible;
            PresetHoverCard.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var size = PresetHoverCard.DesiredSize;
            var origin = card.TranslatePoint(new Point(0, 0), RootLayout);
            var x = origin.X + card.ActualWidth * .5 - size.Width * .5;
            var y = origin.Y + card.ActualHeight + 8;
            if (y + size.Height > RootLayout.ActualHeight - 12)
            {
                y = origin.Y - size.Height - 8;
            }
            var cardOrigin = LayoutPresetCard.TranslatePoint(new Point(0, 0), RootLayout);
            var minX = cardOrigin.X + 12;
            var maxX = cardOrigin.X + LayoutPresetCard.ActualWidth - size.Width - 12;
            if (maxX < minX)
            {
                minX = 16;
                maxX = Math.Max(minX, RootLayout.ActualWidth - size.Width - 16);
            }
            x = Math.Clamp(x, minX, maxX);
            y = Math.Clamp(y, 12, Math.Max(12, RootLayout.ActualHeight - size.Height - 12));
            Canvas.SetLeft(PresetHoverCard, x);
            Canvas.SetTop(PresetHoverCard, y);
            PresetHoverPreviewControl.SetActive(true);
        }

        private void HidePresetHoverPreview()
        {
            _hoveredPresetCard = null;
            if (PresetHoverLayer != null)
            {
                PresetHoverLayer.Visibility = Visibility.Collapsed;
            }
            PresetHoverPreviewControl?.SetActive(false);
        }

        private void UpdatePresetHoverPreviewContent()
        {
            if (_hoveredPresetCard == null || Setting == null || Editing == null
                || PresetHoverPreviewControl == null)
            {
                return;
            }
            var code = (_hoveredPresetCard.Tag as string) ?? "Classic";
            var colors = ResolvePresetColors(code);
            PresetHoverPreviewControl.Configure(
                colors,
                Setting.EnableGlow,
                Editing.IndicatorSize,
                Editing.RippleDurationMs,
                Editing.RippleEasing,
                new[] { L("tileLeft"), L("tileMiddle"), L("tileRight"), "X1", "X2" });
        }

        private string[] ResolvePresetColors(string code)
        {
            if (!string.Equals(code, "Custom", StringComparison.OrdinalIgnoreCase)
                && RippleThemePresets.TryGetColors(code, out var preset))
            {
                return preset;
            }

            var keys = new[]
            {
                System.Windows.Forms.MouseButtons.Left,
                System.Windows.Forms.MouseButtons.Middle,
                System.Windows.Forms.MouseButtons.Right,
                System.Windows.Forms.MouseButtons.XButton1,
                System.Windows.Forms.MouseButtons.XButton2
            };
            return keys.Select(key => Editing.MouseButtonSettings.TryGetValue(key, out var setting)
                ? setting.Color
                : "#FF3B82F6").ToArray();
        }
    }
}
