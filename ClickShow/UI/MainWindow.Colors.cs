using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ClickShow.Utility;
using MouseButtons = System.Windows.Forms.MouseButtons;

namespace ClickShow
{
    public partial class MainWindow
    {
        private bool _suppressHexSync;

        private void Swatch_Click(object sender, RoutedEventArgs e)
        {
            var profile = Editing;
            if (profile == null || sender is not Button { Tag: string key }) return;
            var color = GetColorByKey(key);
            if (color == null) return;
            var dialog = new ClickShow.UI.ColorPickerDialog(color) { Owner = this };
            if (dialog.ShowDialog() != true || !ReferenceEquals(profile, Editing)
                || !SettingsStore.IsValidColor(dialog.SelectedColorHex)) return;
            SetColorByKey(key, dialog.SelectedColorHex);
            SyncAllHexBoxes();
        }

        private void HexBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_suppressHexSync || Editing == null)
            {
                return;
            }
            var box = (TextBox)sender;
            var text = box.Text.Trim();
            if (IsValidHexColor(text))
            {
                HideHexError();
                SetColorByKey((string)box.Tag, NormalizeHex(text));
            }
        }

        private void HexBox_LostFocus(object sender, RoutedEventArgs e) => FinishHexEdit((TextBox)sender);

        private void HexBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter)
            {
                return;
            }
            e.Handled = true;
            FinishHexEdit((TextBox)sender);
        }

        private void FinishHexEdit(TextBox box)
        {
            if (IsValidHexColor(box.Text.Trim()))
            {
                SyncHexBox(box);
            }
            else
            {
                ShowHexError(box);
            }
        }

        private void SyncHexBox(TextBox box)
        {
            _suppressHexSync = true;
            box.Text = GetColorByKey((string)box.Tag) ?? "#FF808080";
            box.CaretIndex = box.Text.Length;
            _suppressHexSync = false;
        }

        private void SyncAllHexBoxes()
        {
            HideHexError();
            foreach (var box in new[] { HexLeft, HexMiddle, HexRight, HexX1, HexX2, HexDot })
            {
                SyncHexBox(box);
            }
        }

        private void ShowHexError(TextBox box)
        {
            if (HexError != null)
            {
                HexError.Text = L("invalidHex");
                HexError.Visibility = Visibility.Visible;
            }
            box.SetResourceReference(System.Windows.Controls.Control.BorderBrushProperty, "Danger");
            box.ToolTip = L("invalidHex");
        }

        private void HideHexError()
        {
            if (HexError != null)
            {
                HexError.Visibility = Visibility.Collapsed;
            }
            foreach (var box in new[] { HexLeft, HexMiddle, HexRight, HexX1, HexX2, HexDot })
            {
                if (box == null)
                {
                    continue;
                }
                box.ClearValue(System.Windows.Controls.Control.BorderBrushProperty);
                box.ClearValue(FrameworkElement.ToolTipProperty);
            }
        }

        private static bool IsValidHexColor(string text) =>
            text != null && SettingsStore.IsValidColor(text.StartsWith('#') ? text : "#" + text);

        private static string NormalizeHex(string text)
        {
            var hex = text.Trim().TrimStart('#').ToUpperInvariant();
            if (hex.Length == 6)
            {
                hex = "FF" + hex;
            }
            return "#" + hex;
        }

        private string GetColorByKey(string key)
        {
            if (Editing == null) return null;
            if (key == "HoverDotFill") return Editing.HoverDotFill;
            return Enum.TryParse<MouseButtons>(key, out var button)
                && Editing.MouseButtonSettings.TryGetValue(button, out var setting) ? setting.Color : null;
        }

        private void SetColorByKey(string key, string value)
        {
            if (Editing == null) return;
            if (key == "HoverDotFill") Editing.HoverDotFill = value;
            else
            {
                if (!Enum.TryParse<MouseButtons>(key, out var button)
                    || !Editing.MouseButtonSettings.TryGetValue(button, out var bs)) return;
                bs.Color = value;
                // 手动改色后不再匹配预设
                Editing.RipplePreset = "Custom";
                SetPresetSelection();
            }
            UpdatePresetHoverPreviewContent();
        }
    }
}
