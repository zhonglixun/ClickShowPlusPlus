using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ClickShow.Utility;

namespace ClickShow.UI
{
    /// <summary>
    /// 标准调色器：饱和度/明度方块 + 色相条 + 透明度 + HEX/RGB 输入 + 常用色。
    /// </summary>
    public partial class ColorPickerDialog : Window
    {
        private static readonly List<string> RecentColorList = new List<string>();
        private const int MaxRecentColors = 10;

        private bool _sync;
        private double _hue;
        private double _sat = 1;
        private double _val = 1;
        private byte _alpha = 255;

        public string SelectedColorHex { get; private set; }

        public ColorPickerDialog(string hex)
        {
            InitializeComponent();
            var work = SystemParameters.WorkArea;
            MinWidth = Math.Min(460, Math.Max(360, work.Width - 60));
            MinHeight = Math.Min(560, Math.Max(400, work.Height - 60));
            Width = Math.Min(500, Math.Max(MinWidth, work.Width - 60));
            Height = Math.Min(630, Math.Max(MinHeight, work.Height - 60));
            var color = Parse(hex);
            _alpha = color.A;
            ToHsv(color, out _hue, out _sat, out _val);
            DwmHelper.AttachBackdrop(this, RootSurface);
            Loaded += (s, e) => UpdateVisuals();
            SizeChanged += (s, e) => UpdateThumbPositions();
            BuildRecentSwatches();
        }

        private void BuildRecentSwatches()
        {
            if (RecentPanel == null || RecentGrid == null)
            {
                return;
            }
            RecentGrid.Children.Clear();
            if (RecentColorList.Count == 0)
            {
                RecentPanel.Visibility = Visibility.Collapsed;
                return;
            }
            RecentPanel.Visibility = Visibility.Visible;
            foreach (var hex in RecentColorList)
            {
                var swatch = new Button
                {
                    Width = 30,
                    Height = 30,
                    Margin = new Thickness(3),
                    BorderThickness = new Thickness(0),
                    Style = TryFindResource("SwatchButton") as Style,
                    Tag = hex,
                    Background = new SolidColorBrush(Parse(hex))
                };
                swatch.Click += Preset_Click;
                swatch.ToolTip = hex;
                RecentGrid.Children.Add(swatch);
            }
        }

        private static void RememberColor(string hex)
        {
            if (string.IsNullOrWhiteSpace(hex))
            {
                return;
            }
            RecentColorList.RemoveAll(item => string.Equals(item, hex, StringComparison.OrdinalIgnoreCase));
            RecentColorList.Insert(0, hex);
            while (RecentColorList.Count > MaxRecentColors)
            {
                RecentColorList.RemoveAt(RecentColorList.Count - 1);
            }
        }

        private static Color Parse(string hex)
        {
            try
            {
                return (Color)ColorConverter.ConvertFromString(hex);
            }
            catch
            {
                return Colors.DodgerBlue;
            }
        }

        private Color CurrentColor()
        {
            var c = FromHsv(_hue, _sat, _val);
            return Color.FromArgb(_alpha, c.R, c.G, c.B);
        }

        private void UpdateVisuals()
        {
            if (Preview == null)
            {
                return;
            }
            var c = CurrentColor();
            Preview.Background = new SolidColorBrush(c);
            var checker = 237.0;
            var compositeR = (c.R * c.A + checker * (255 - c.A)) / 255.0;
            var compositeG = (c.G * c.A + checker * (255 - c.A)) / 255.0;
            var compositeB = (c.B * c.A + checker * (255 - c.A)) / 255.0;
            var luma = (0.2126 * compositeR + 0.7152 * compositeG + 0.0722 * compositeB) / 255.0;
            PreviewHex.Foreground = luma > 0.58 ? Brushes.Black : Brushes.White;

            var hueColor = FromHsv(_hue, 1, 1);
            HueLayer.Background = new SolidColorBrush(hueColor);
            AlphaLayer.Background = new LinearGradientBrush(
                Color.FromArgb(0, hueColor.R, hueColor.G, hueColor.B),
                Color.FromArgb(255, hueColor.R, hueColor.G, hueColor.B), 0);

            _sync = true;
            var text = string.Format("#{0:X2}{1:X2}{2:X2}{3:X2}", _alpha, c.R, c.G, c.B);
            HexBox.Text = text;
            PreviewHex.Text = text;
            RBox.Text = c.R.ToString();
            GBox.Text = c.G.ToString();
            BBox.Text = c.B.ToString();
            AlphaValue.Text = Math.Round(_alpha / 2.55) + "%";
            _sync = false;
            SelectedColorHex = text;
            UpdatePresetSelection(text);
            UpdateThumbPositions();
        }

        private void UpdatePresetSelection(string text)
        {
            if (PresetGrid == null)
            {
                return;
            }
            foreach (var button in PresetGrid.Children.OfType<Button>())
            {
                var selected = string.Equals(button.Tag as string, text, StringComparison.OrdinalIgnoreCase);
                button.BorderThickness = selected ? new Thickness(2) : new Thickness(0);
                if (selected)
                {
                    button.SetResourceReference(Control.BorderBrushProperty, "AccentControl");
                }
                else
                {
                    button.ClearValue(Control.BorderBrushProperty);
                }
            }
        }

        private void UpdateThumbPositions()
        {
            if (SvThumb == null || SvArea.ActualWidth <= 0)
            {
                return;
            }
            Canvas.SetLeft(SvThumb, Math.Max(0, Math.Min(SvArea.ActualWidth - 16, _sat * SvArea.ActualWidth - 8)));
            Canvas.SetTop(SvThumb, Math.Max(0, Math.Min(SvArea.ActualHeight - 16, (1 - _val) * SvArea.ActualHeight - 8)));
            Canvas.SetTop(HueThumb, Math.Max(0, Math.Min(HueArea.ActualHeight - 6, _hue / 360.0 * HueArea.ActualHeight - 3)));
            Canvas.SetLeft(HueThumb, 0);
            Canvas.SetLeft(AlphaThumb, Math.Max(0, Math.Min(AlphaArea.ActualWidth - 12, _alpha / 255.0 * AlphaArea.ActualWidth - 6)));
        }

        private void Sv_MouseDown(object sender, MouseButtonEventArgs e)
        {
            ((Border)sender).Focus();
            SvArea.CaptureMouse();
            UpdateFromSvPoint(e.GetPosition(SvArea));
        }

        private void Sv_MouseUp(object sender, MouseButtonEventArgs e)
        {
            SvArea.ReleaseMouseCapture();
        }

        private void Sv_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && SvArea.IsMouseCaptured)
            {
                UpdateFromSvPoint(e.GetPosition(SvArea));
            }
        }

        private void UpdateFromSvPoint(Point p)
        {
            _sat = Math.Max(0, Math.Min(1, p.X / Math.Max(1, SvArea.ActualWidth)));
            _val = Math.Max(0, Math.Min(1, 1 - p.Y / Math.Max(1, SvArea.ActualHeight)));
            UpdateVisuals();
        }

        private void Hue_MouseDown(object sender, MouseButtonEventArgs e)
        {
            ((Border)sender).Focus();
            HueArea.CaptureMouse();
            UpdateHue(e.GetPosition(HueArea));
        }

        private void Hue_MouseUp(object sender, MouseButtonEventArgs e)
        {
            HueArea.ReleaseMouseCapture();
        }

        private void Hue_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && HueArea.IsMouseCaptured)
            {
                UpdateHue(e.GetPosition(HueArea));
            }
        }

        private void UpdateHue(Point p)
        {
            _hue = Math.Max(0, Math.Min(1, p.Y / Math.Max(1, HueArea.ActualHeight))) * 360;
            UpdateVisuals();
        }

        private void Alpha_MouseDown(object sender, MouseButtonEventArgs e)
        {
            ((Border)sender).Focus();
            AlphaArea.CaptureMouse();
            UpdateAlpha(e.GetPosition(AlphaArea));
        }

        private void Alpha_MouseUp(object sender, MouseButtonEventArgs e)
        {
            AlphaArea.ReleaseMouseCapture();
        }

        private void Alpha_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && AlphaArea.IsMouseCaptured)
            {
                UpdateAlpha(e.GetPosition(AlphaArea));
            }
        }

        private void UpdateAlpha(Point p)
        {
            _alpha = (byte)Math.Round(Math.Max(0, Math.Min(1, p.X / Math.Max(1, AlphaArea.ActualWidth))) * 255);
            UpdateVisuals();
        }

        private void Sv_KeyDown(object sender, KeyEventArgs e)
        {
            var step = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? 0.05 : 0.01;
            switch (e.Key)
            {
                case Key.Left:
                    _sat = Math.Max(0, _sat - step);
                    break;
                case Key.Right:
                    _sat = Math.Min(1, _sat + step);
                    break;
                case Key.Up:
                    _val = Math.Min(1, _val + step);
                    break;
                case Key.Down:
                    _val = Math.Max(0, _val - step);
                    break;
                default:
                    return;
            }
            e.Handled = true;
            UpdateVisuals();
        }

        private void Hue_KeyDown(object sender, KeyEventArgs e)
        {
            var step = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? 10.0 : 1.0;
            switch (e.Key)
            {
                case Key.Up:
                    _hue = (_hue - step + 360) % 360;
                    break;
                case Key.Down:
                    _hue = (_hue + step) % 360;
                    break;
                default:
                    return;
            }
            e.Handled = true;
            UpdateVisuals();
        }

        private void Alpha_KeyDown(object sender, KeyEventArgs e)
        {
            var step = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? 10 : 1;
            switch (e.Key)
            {
                case Key.Left:
                case Key.Down:
                    _alpha = (byte)Math.Max(0, _alpha - step);
                    break;
                case Key.Right:
                case Key.Up:
                    _alpha = (byte)Math.Min(255, _alpha + step);
                    break;
                default:
                    return;
            }
            e.Handled = true;
            UpdateVisuals();
        }

        private void PickerArea_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (sender is Border area)
            {
                area.SetResourceReference(Border.BorderBrushProperty, "AccentControl");
                area.BorderThickness = new Thickness(2);
            }
        }

        private void PickerArea_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (sender is Border area)
            {
                area.SetResourceReference(Border.BorderBrushProperty, "CardBorderStrong");
                area.BorderThickness = new Thickness(1);
            }
        }

        private void HexBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_sync)
            {
                return;
            }
            var text = HexBox.Text.Trim();
            if (text.StartsWith("#"))
            {
                text = text.Substring(1);
            }
            if ((text.Length != 6 && text.Length != 8) || !IsHex(text))
            {
                return;
            }
            var a = text.Length == 8 ? Convert.ToByte(text.Substring(0, 2), 16) : (byte)255;
            var r = Convert.ToByte(text.Substring(text.Length - 6, 2), 16);
            var g = Convert.ToByte(text.Substring(text.Length - 4, 2), 16);
            var b = Convert.ToByte(text.Substring(text.Length - 2, 2), 16);
            _alpha = a;
            ToHsv(Color.FromRgb(r, g, b), out _hue, out _sat, out _val);
            UpdateVisuals();
        }

        private static bool IsHex(string s)
        {
            foreach (var ch in s)
            {
                if (!Uri.IsHexDigit(ch))
                {
                    return false;
                }
            }
            return true;
        }

        private void Rgb_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_sync)
            {
                return;
            }
            if (!byte.TryParse(RBox.Text.Trim(), out var r) ||
                !byte.TryParse(GBox.Text.Trim(), out var g) ||
                !byte.TryParse(BBox.Text.Trim(), out var b))
            {
                return;
            }
            ToHsv(Color.FromRgb(r, g, b), out _hue, out _sat, out _val);
            UpdateVisuals();
        }

        private void Preset_Click(object sender, RoutedEventArgs e)
        {
            if (!((sender as Button)?.Tag is string hex))
            {
                return;
            }
            var c = Parse(hex);
            _alpha = c.A;
            ToHsv(c, out _hue, out _sat, out _val);
            UpdateVisuals();
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            SelectedColorHex = HexBox.Text;
            RememberColor(SelectedColorHex);
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private static void ToHsv(Color c, out double h, out double s, out double v)
        {
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
            var max = Math.Max(r, Math.Max(g, b));
            var min = Math.Min(r, Math.Min(g, b));
            var delta = max - min;
            h = 0;
            if (delta > 0)
            {
                if (max == r) h = 60 * (((g - b) / delta) % 6);
                else if (max == g) h = 60 * (((b - r) / delta) + 2);
                else h = 60 * (((r - g) / delta) + 4);
            }
            if (h < 0)
            {
                h += 360;
            }
            s = max <= 0 ? 0 : delta / max;
            v = max;
        }

        private static Color FromHsv(double h, double s, double v)
        {
            var c = v * s;
            var x = c * (1 - Math.Abs((h / 60) % 2 - 1));
            var m = v - c;
            double r = 0, g = 0, b = 0;
            if (h < 60) { r = c; g = x; }
            else if (h < 120) { r = x; g = c; }
            else if (h < 180) { g = c; b = x; }
            else if (h < 240) { g = x; b = c; }
            else if (h < 300) { r = x; b = c; }
            else { r = c; b = x; }
            return Color.FromRgb((byte)Math.Round((r + m) * 255), (byte)Math.Round((g + m) * 255), (byte)Math.Round((b + m) * 255));
        }
    }
}

