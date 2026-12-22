using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace ClickShow
{
    /// <summary>为一行原生单选按钮提供共享选中面，选择和键盘交互仍由 RadioButton 处理。</summary>
    [TemplatePart(Name = "PART_Selection", Type = typeof(Border))]
    public sealed class SegmentedBar : ContentControl
    {
        private readonly TranslateTransform _offset = new();
        private Border _selection;
        private RadioButton _selected;
        private Rect _target;

        public SegmentedBar()
        {
            AddHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(SelectionChanged), true);
            AddHandler(ToggleButton.UncheckedEvent, new RoutedEventHandler(SelectionChanged), true);
            IsVisibleChanged += (_, _) =>
            {
                _selected = null;
                InvalidateArrange();
            };
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _selected = null;
            _selection = GetTemplateChild("PART_Selection") as Border;
            if (_selection != null) _selection.RenderTransform = _offset;
        }

        private void SelectionChanged(object sender, RoutedEventArgs e)
        {
            // 同一帧可能先取消再选中，也可能同时展开编辑区。排版完成后再取最终位置。
            InvalidateArrange();
        }

        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            var size = base.ArrangeOverride(arrangeBounds);
            if (_selection == null || Content is not Panel panel) return size;

            RadioButton next = null;
            foreach (UIElement child in panel.Children)
            {
                if (child is RadioButton { IsChecked: true, IsVisible: true } radio)
                {
                    next = radio;
                    break;
                }
            }

            if (next == null)
            {
                _selected = null;
                _selection.Visibility = Visibility.Hidden;
                return size;
            }

            var bounds = new Rect(next.TranslatePoint(default, this), next.RenderSize);
            if (next == _selected && bounds == _target) return size;

            // 选项等宽。模式切换使整组变宽或变窄时，以原按钮在新布局中的位置为起点。
            var slide = _selected != null && next != _selected && _selected.IsVisible
                && IsLoaded && SystemParameters.ClientAreaAnimation
                && InputManager.Current.MostRecentInputDevice is not KeyboardDevice;
            var from = slide && Math.Abs(_target.Width - bounds.Width) > 1
                ? _selected.TranslatePoint(default, this).X
                : _offset.X;
            _target = bounds;
            _selected = next;
            _selection.Visibility = Visibility.Visible;
            _selection.Width = bounds.Width;
            _selection.Height = bounds.Height;
            _offset.Y = bounds.Y;
            _offset.X = bounds.X;

            // 快速连续切换时从当前显示位置接续。纯布局变化、低动效和键盘操作直接对齐。
            DoubleAnimationUsingKeyFrames animation = null;
            if (slide && Math.Abs(from - bounds.X) > 0.5)
            {
                animation = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
                animation.KeyFrames.Add(new LinearDoubleKeyFrame(from, TimeSpan.Zero));
                animation.KeyFrames.Add(new SplineDoubleKeyFrame(bounds.X, TimeSpan.FromMilliseconds(180),
                    new KeySpline(0.23, 1, 0.32, 1)));
            }
            _offset.BeginAnimation(TranslateTransform.XProperty, animation);
            return size;
        }
    }
}
