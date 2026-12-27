using System;
using System.Windows;
using System.Windows.Media;
using ClickShow.Utility;

namespace ClickShow.UI
{
    /// <summary>
    /// Theme-preview colour strip. Each segment switches between the exact flat
    /// hue and the Glow material ramp as the app's effect style changes.
    /// </summary>
    public sealed class EffectColorStrip : FrameworkElement
    {
        public static readonly DependencyProperty Color1Property = Register(nameof(Color1));
        public static readonly DependencyProperty Color2Property = Register(nameof(Color2));
        public static readonly DependencyProperty Color3Property = Register(nameof(Color3));
        public static readonly DependencyProperty Color4Property = Register(nameof(Color4));
        public static readonly DependencyProperty Color5Property = Register(nameof(Color5));
        public static readonly DependencyProperty GlowProperty = DependencyProperty.Register(
            nameof(Glow), typeof(bool), typeof(EffectColorStrip),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        private static DependencyProperty Register(string name) =>
            DependencyProperty.Register(name, typeof(string), typeof(EffectColorStrip),
                new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsRender));

        public string Color1 { get => (string)GetValue(Color1Property); set => SetValue(Color1Property, value); }
        public string Color2 { get => (string)GetValue(Color2Property); set => SetValue(Color2Property, value); }
        public string Color3 { get => (string)GetValue(Color3Property); set => SetValue(Color3Property, value); }
        public string Color4 { get => (string)GetValue(Color4Property); set => SetValue(Color4Property, value); }
        public string Color5 { get => (string)GetValue(Color5Property); set => SetValue(Color5Property, value); }
        public bool Glow { get => (bool)GetValue(GlowProperty); set => SetValue(GlowProperty, value); }

        protected override Size MeasureOverride(Size availableSize)
        {
            return new Size(
                double.IsInfinity(availableSize.Width) ? 80 : availableSize.Width,
                double.IsInfinity(availableSize.Height) ? 18 : availableSize.Height);
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            var width = ActualWidth;
            var height = ActualHeight;
            if (width < 5 || height < 2) return;

            var colors = new[] { Color1, Color2, Color3, Color4, Color5 };
            var cell = width / 5.0;
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, width, height), 4, 4));
            try
            {
                for (var i = 0; i < colors.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(colors[i])) continue;
                    var brush = EffectColorMaterial.CreateBrush(colors[i], Glow);
                    dc.DrawRectangle(brush, null, new Rect(i * cell - .25, 0, cell + .5, height));
                }
            }
            finally
            {
                dc.Pop();
            }
        }
    }
}
