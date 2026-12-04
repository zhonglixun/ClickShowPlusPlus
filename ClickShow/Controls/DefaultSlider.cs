using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace ClickShow
{
    public sealed class DefaultSlider : Slider
    {
        public static readonly DependencyProperty DefaultValueProperty =
            DependencyProperty.Register(
                nameof(DefaultValue),
                typeof(double),
                typeof(DefaultSlider),
                new PropertyMetadata(0d, OnDefaultValueChanged));

        private FrameworkElement _marker;

        public double DefaultValue
        {
            get => (double)GetValue(DefaultValueProperty);
            set => SetValue(DefaultValueProperty, value);
        }

        public override void OnApplyTemplate()
        {
            if (_marker != null)
            {
                _marker.MouseLeftButtonDown -= Marker_MouseLeftButtonDown;
            }

            base.OnApplyTemplate();
            _marker = GetTemplateChild("DefaultTick") as FrameworkElement;
            if (_marker != null)
            {
                _marker.MouseLeftButtonDown += Marker_MouseLeftButtonDown;
            }
            UpdateMarkerPosition();
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            UpdateMarkerPosition();
        }

        protected override void OnMinimumChanged(double oldMinimum, double newMinimum)
        {
            base.OnMinimumChanged(oldMinimum, newMinimum);
            UpdateMarkerPosition();
        }

        protected override void OnMaximumChanged(double oldMaximum, double newMaximum)
        {
            base.OnMaximumChanged(oldMaximum, newMaximum);
            UpdateMarkerPosition();
        }

        private void Marker_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            Value = DefaultValue;
            e.Handled = true;
        }

        private static void OnDefaultValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            (d as DefaultSlider)?.UpdateMarkerPosition();
        }

        private void UpdateMarkerPosition()
        {
            if (_marker == null || ActualWidth <= 20 || Maximum <= Minimum)
            {
                return;
            }

            var track = GetTemplateChild("PART_Track") as Track;
            if (track == null || track.ActualWidth <= 0 || track.ActualHeight <= 0)
            {
                return;
            }

            var low = 0d;
            var high = track.ActualWidth;
            var y = track.ActualHeight / 2;
            for (var i = 0; i < 24; i++)
            {
                var middle = (low + high) / 2;
                var value = track.ValueFromPoint(new Point(middle, y));
                if (double.IsNaN(value))
                {
                    return;
                }
                if (value < DefaultValue)
                {
                    low = middle;
                }
                else
                {
                    high = middle;
                }
            }

            var markerCenter = track.TranslatePoint(new Point((low + high) / 2, 0), this).X;
            _marker.Margin = new Thickness(markerCenter - _marker.Width / 2, 0, 0, 0);
        }
    }
}
