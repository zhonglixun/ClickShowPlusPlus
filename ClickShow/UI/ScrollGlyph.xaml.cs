using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ClickShow
{
    public partial class ScrollGlyph : UserControl
    {
        public static readonly DependencyProperty ArrowBrushProperty =
            DependencyProperty.Register(
                nameof(ArrowBrush),
                typeof(Brush),
                typeof(ScrollGlyph),
                new PropertyMetadata(Brushes.DodgerBlue, OnArrowBrushChanged));

        public static readonly DependencyProperty DirectionProperty =
            DependencyProperty.Register(
                nameof(Direction),
                typeof(ScrollDirection),
                typeof(ScrollGlyph),
                new PropertyMetadata(ScrollDirection.Up, OnDirectionChanged));

        public ScrollGlyph()
        {
            InitializeComponent();
            Chevron.Stroke = ArrowBrush;
            GlyphRotation.Angle = Direction switch
            {
                ScrollDirection.Right => 90,
                ScrollDirection.Down => 180,
                ScrollDirection.Left => 270,
                _ => 0
            };
        }

        public Brush ArrowBrush
        {
            get => (Brush)GetValue(ArrowBrushProperty);
            set => SetValue(ArrowBrushProperty, value);
        }

        public ScrollDirection Direction
        {
            get => (ScrollDirection)GetValue(DirectionProperty);
            set => SetValue(DirectionProperty, value);
        }

        public void SetScale(double scale)
        {
            GlyphScale.ScaleX = GlyphScale.ScaleY = scale;
        }

        private static void OnArrowBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ScrollGlyph glyph)
            {
                glyph.Chevron.Stroke = glyph.ArrowBrush;
            }
        }

        private static void OnDirectionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ScrollGlyph glyph)
            {
                glyph.GlyphRotation.Angle = glyph.Direction switch
                {
                    ScrollDirection.Right => 90,
                    ScrollDirection.Down => 180,
                    ScrollDirection.Left => 270,
                    _ => 0
                };
            }
        }
    }
}
