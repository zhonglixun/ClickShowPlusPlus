using System.Windows;
using System.Windows.Media;

namespace ClickShow.UI
{
    internal static class PreviewSurface
    {
        public static void Draw(DrawingContext dc, double width, double height, FrameworkElement owner)
        {
            var rect = new Rect(0, 0, width, height);
            var surface = owner.TryFindResource("PreviewSurface") as Brush
                ?? new SolidColorBrush(Color.FromArgb(18, 128, 128, 128));
            var border = owner.TryFindResource("CardBorder") as Brush
                ?? new SolidColorBrush(Color.FromArgb(32, 128, 128, 128));
            dc.DrawRoundedRectangle(surface, new Pen(border, 1), rect, 8, 8);
        }
    }
}
