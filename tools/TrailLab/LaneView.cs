using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TrailLab;

internal sealed class LaneView : Grid
{
    private readonly TextBlock _stats = new() { Foreground = Brushes.LightSteelBlue, TextWrapping = TextWrapping.Wrap };
    private readonly Preview _preview;
    private readonly Replay _replay;
    private readonly Variant _variant;

    internal LaneView(Replay replay, Variant variant)
    {
        _replay = replay;
        _variant = variant;
        Margin = new Thickness(3);
        Background = new SolidColorBrush(Color.FromRgb(16, 29, 48));
        var title = new TextBlock
        {
            Text = variant.Title, FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.PaleTurquoise,
            Margin = new Thickness(12, 8, 12, 0), TextWrapping = TextWrapping.Wrap
        };
        _stats.Margin = new Thickness(12, 4, 12, 6);
        _stats.FontSize = 13;
        // 缩窄窗口导致文字换行时，四组仍需保持相同的图像比例。
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto, SharedSizeGroup = "Title" });
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto, SharedSizeGroup = "Metrics" });
        RowDefinitions.Add(new RowDefinition());
        SetRow(_stats, 1);
        Children.Add(title);
        Children.Add(_stats);
        _preview = new Preview(replay, variant) { ClipToBounds = true };
        SetRow(_preview, 2);
        Children.Add(_preview);
    }

    internal void ShowFrame(bool follow, bool stats)
    {
        if (stats) _stats.Text = _variant.Stats(_replay.Frame + 1);
        _preview.Follow = follow;
        _preview.InvalidateVisual();
    }

    private sealed class Preview(Replay replay, Variant variant) : FrameworkElement
    {
        private static readonly Pen Marker = new(Brushes.LightSteelBlue, 1);
        private WriteableBitmap _bitmap;
        internal bool Follow;

        protected override void OnRender(DrawingContext dc)
        {
            if (ActualWidth <= 0 || ActualHeight <= 0) return;
            var area = replay.Area;
            var tip = replay.Tip;
            double scale = Follow ? 2 / replay.Dpi : Math.Min(ActualWidth / area.Width, ActualHeight / area.Height);
            double x = ActualWidth / 2 - scale * (Follow ? tip.X : area.Width / 2d);
            double y = ActualHeight / 2 - scale * (Follow ? tip.Y : area.Height / 2d);
            if (!variant.Drawing)
            {
                double cx = x + tip.X * scale, cy = y + tip.Y * scale;
                dc.DrawLine(Marker, new Point(cx - 4, cy), new Point(cx + 4, cy));
                dc.DrawLine(Marker, new Point(cx, cy - 4), new Point(cx, cy + 4));
                return;
            }

            // 同产品预览：复用带余量的 Pbgra32 纹理，仅显示本帧的有效矩形。
            var surface = variant.Surface;
            var b = surface.Bounds;
            if (_bitmap == null || b.Width > _bitmap.PixelWidth || b.Height > _bitmap.PixelHeight)
                _bitmap = new WriteableBitmap(
                    Math.Max(_bitmap?.PixelWidth ?? 0, (b.Width + 63) & ~63),
                    Math.Max(_bitmap?.PixelHeight ?? 0, (b.Height + 31) & ~31),
                    96, 96, PixelFormats.Pbgra32, null);
            _bitmap.WritePixels(new Int32Rect(0, 0, b.Width, b.Height), surface.Pixels, b.Width * 4, 0);
            x += b.X * scale;
            y += b.Y * scale;
            dc.PushClip(new RectangleGeometry(new Rect(x, y, b.Width * scale, b.Height * scale)));
            dc.DrawImage(_bitmap, new Rect(x, y, _bitmap.PixelWidth * scale, _bitmap.PixelHeight * scale));
            dc.Pop();
        }
    }
}
