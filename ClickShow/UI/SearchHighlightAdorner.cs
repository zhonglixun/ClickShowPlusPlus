using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace ClickShow.UI
{
    /// <summary>Short-lived accent outline over a settings destination chosen from search.</summary>
    public sealed class SearchHighlightAdorner : Adorner
    {
        private readonly Brush _brush;

        public SearchHighlightAdorner(UIElement adornedElement, Brush brush)
            : base(adornedElement)
        {
            _brush = brush;
            IsHitTestVisible = false;
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            var width = AdornedElement.RenderSize.Width;
            var height = AdornedElement.RenderSize.Height;
            if (width <= 2 || height <= 2)
            {
                return;
            }
            var pen = new Pen(_brush, 2);
            pen.Freeze();
            drawingContext.DrawRoundedRectangle(
                null,
                pen,
                new Rect(1, 1, width - 2, height - 2),
                9,
                9);
        }
    }
}
