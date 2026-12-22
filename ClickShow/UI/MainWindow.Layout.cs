using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using ClickShow.Utility;

namespace ClickShow
{
    public partial class MainWindow
    {
        private (RadioButton Link, FrameworkElement Section)[] _layoutSections;
        private FrameworkElement _layoutJumpTarget;

        // Called once after InitializeComponent. No persisted window or profile settings.
        private void InitializeLayout()
        {
            _layoutSections = new[]
            {
                (LayoutProfilesLink, (FrameworkElement)LayoutProfileCard),
                (LayoutRipplesLink, (FrameworkElement)LayoutRippleCard),
                (LayoutScrollLink, (FrameworkElement)LayoutScrollCard),
                (LayoutDotLink, (FrameworkElement)LayoutDotCard),
                (LayoutTrailLink, (FrameworkElement)LayoutTrailSection)
            };

            AppearanceContent.SizeChanged += LayoutContent_SizeChanged;
            AppearanceScroll.ScrollChanged += LayoutScroll_Changed;
            RefreshLayoutProfile();
            ThemeWatcher.ThemeChanged += LayoutThemeChanged;
            Closed += (_, _) => ThemeWatcher.ThemeChanged -= LayoutThemeChanged;
        }

        private void LayoutThemeChanged()
        {
            Dispatcher.InvokeAsync(RefreshLayoutProfile);
        }

        private void RefreshLayoutProfile()
        {
            // Editing can intentionally differ from the profile Windows currently uses.
            LayoutActiveProfile.SetResourceReference(TextBlock.TextProperty,
                ThemeWatcher.IsLightTheme ? "layoutActiveLight" : "layoutActiveDark");
        }

        private void LayoutContent_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (!e.WidthChanged || e.NewSize.Width <= 0) return;

            var width = e.NewSize.Width;
            LayoutPreviewHint.Visibility = width >= 660 ? Visibility.Visible : Visibility.Collapsed;
            LayoutEffectLabel.Visibility = width >= 560 ? Visibility.Visible : Visibility.Collapsed;
            LayoutPresetGrid.Columns = width >= 680 ? 9 : 3;

            // On high-DPI work areas, keep each selector and the 220 DIP scroll plot intact.
            var compact = width < 620;
            LayoutEditColumn.Width = new GridLength(compact ? 0 : 2, GridUnitType.Star);
            Grid.SetColumn(LayoutEditor, compact ? 0 : 1);
            Grid.SetRow(LayoutEditor, compact ? 1 : 0);
            LayoutEditor.Margin = compact ? new Thickness(0, 12, 0, 0) : new Thickness(16, 0, 0, 0);
            Grid.SetColumn(ScrollDistancePreviewControl, compact ? 0 : 1);
            Grid.SetRow(ScrollDistancePreviewControl, compact ? 1 : 0);
            LayoutScrollOptions.Margin = compact ? new Thickness(0, 0, 0, 12) : new Thickness(0, 0, 16, 0);
        }

        private double LayoutOffset(FrameworkElement section)
        {
            var y = section.TranslatePoint(new Point(), AppearanceContent).Y;
            return Math.Clamp(y, 0, AppearanceScroll.ScrollableHeight);
        }

        private void LayoutJump_Click(object sender, RoutedEventArgs e)
        {
            foreach (var (link, section) in _layoutSections)
            {
                if (sender != link) continue;
                _layoutJumpTarget = section;
                AppearanceScroll.ScrollToVerticalOffset(LayoutOffset(section));
                return;
            }
        }

        private void LayoutScroll_Changed(object sender, ScrollChangedEventArgs e)
        {
            if (e.OriginalSource != AppearanceScroll || !AppearanceScroll.IsVisible) return;

            // Leave space for the final section to align with the others on a direct jump.
            if (e.ViewportHeightChange != 0)
            {
                var inset = AppearanceContent.Margin;
                LayoutTrailSection.MinHeight = Math.Max(0, e.ViewportHeight - inset.Top - inset.Bottom);
            }

            // Several short cards can share a single bottom offset. Keep the explicit
            // selection there until the user scrolls away, including after a resize.
            if (_layoutJumpTarget != null && Math.Abs(LayoutOffset(_layoutJumpTarget) - e.VerticalOffset) <= 1)
                return;

            _layoutJumpTarget = null;
            for (int i = _layoutSections.Length - 1; i >= 0; i--)
            {
                var (link, section) = _layoutSections[i];
                if (i > 0 && (e.VerticalOffset <= 1 || LayoutOffset(section) > e.VerticalOffset + 1)) continue;
                link.IsChecked = true;
                break;
            }
        }

        private void LayoutEffect_MouseEnter(object sender, MouseEventArgs e)
        {
            if (!SystemParameters.ClientAreaAnimation) return;
            var glow = sender == GlowEffect;
            var sample = glow ? LayoutGlowSample : LayoutClassicSample;
            var scale = new ScaleTransform();
            var transforms = new TransformGroup();
            transforms.Children.Add(scale);
            if (glow)
            {
                var turn = new RotateTransform();
                transforms.Children.Add(turn);
                turn.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(
                    -65, 0, TimeSpan.FromMilliseconds(310))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                    FillBehavior = FillBehavior.Stop
                });
            }

            sample.RenderTransform = transforms;
            var pulse = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
            pulse.KeyFrames.Add(new LinearDoubleKeyFrame(0.55, TimeSpan.Zero));
            pulse.KeyFrames.Add(new EasingDoubleKeyFrame(1.12, TimeSpan.FromMilliseconds(205),
                new CubicEase { EasingMode = EasingMode.EaseOut }));
            pulse.KeyFrames.Add(new LinearDoubleKeyFrame(1, TimeSpan.FromMilliseconds(300)));
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, pulse);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, pulse);
        }
    }
}
