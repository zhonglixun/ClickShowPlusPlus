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
        private bool? _generalCompact;
        public bool StackTabIcons { get; private set; }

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
            InitializePresetHoverPreview();

            AppearanceContent.SizeChanged += LayoutContent_SizeChanged;
            AppearanceScroll.ScrollChanged += LayoutScroll_Changed;
            GeneralContent.SizeChanged += GeneralContent_SizeChanged;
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
            LayoutPageTitle.FontSize = width >= 520 ? 26 : 22;
            LayoutPageTitle.LineHeight = width >= 520 ? 34 : 28;
            LayoutPresetGrid.Columns = width >= 680 ? 9 : 3;
            // Keep one order and one baseline for the sliding tab indicator.
            // In a narrow viewport the glyph sits above its label instead.
            if (StackTabIcons != (width < 540))
            {
                StackTabIcons = width < 540;
                OnPropertyChanged(nameof(StackTabIcons));
            }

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

        private void GeneralContent_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (!e.WidthChanged || e.NewSize.Width <= 0) return;
            var compact = e.NewSize.Width < 600;
            if (_generalCompact == compact) return;
            _generalCompact = compact;
            ApplyGeneralCompactLayout(compact);
        }

        /// <summary>
        /// 窄窗口下把横向并排的标签和控件改为上下排布，
        /// 让“通用”页在最小响应尺寸下也不需要横向滚动。
        /// </summary>
        private void ApplyGeneralCompactLayout(bool compact)
        {
            Grid.SetRow(LanguageCombo, compact ? 1 : 0);
            Grid.SetColumn(LanguageCombo, compact ? 0 : 1);
            Grid.SetColumnSpan(LanguageCombo, compact ? 2 : 1);
            LanguageCombo.Margin = compact ? new Thickness(0, 8, 0, 0) : new Thickness(0);
            LanguageCombo.HorizontalAlignment = compact ? HorizontalAlignment.Left : HorizontalAlignment.Stretch;

            Grid.SetRow(UiThemeBar, compact ? 1 : 0);
            Grid.SetColumn(UiThemeBar, compact ? 0 : 1);
            Grid.SetColumnSpan(UiThemeBar, compact ? 2 : 1);
            UiThemeBar.Margin = compact ? new Thickness(0, 8, 0, 0) : new Thickness(12, 0, 0, 0);

            Grid.SetRow(AccentSwatches, compact ? 1 : 0);
            Grid.SetColumn(AccentSwatches, compact ? 0 : 1);
            Grid.SetColumnSpan(AccentSwatches, compact ? 2 : 1);
            AccentSwatches.Margin = compact ? new Thickness(0, 8, 0, 0) : new Thickness(0);
            AccentSwatches.HorizontalAlignment = compact
                ? HorizontalAlignment.Stretch
                : HorizontalAlignment.Right;

            Grid.SetRow(SideButtonSwap, compact ? 1 : 0);
            Grid.SetColumn(SideButtonSwap, compact ? 1 : 2);
            Grid.SetColumnSpan(SideButtonSwap, compact ? 2 : 1);
            SideButtonSwap.Margin = compact ? new Thickness(14, 8, 0, 0) : new Thickness(14, 1, 0, 0);
            SideButtonSwap.HorizontalAlignment = HorizontalAlignment.Left;
            SideButtonSwap.VerticalAlignment = VerticalAlignment.Top;

            ApplySideButtonRowLayout(SideButton1Actions, compact);
            ApplySideButtonRowLayout(SideButton2Actions, compact);
        }

        private static void ApplySideButtonRowLayout(FrameworkElement actions, bool compact)
        {
            Grid.SetRow(actions, compact ? 1 : 0);
            Grid.SetColumn(actions, compact ? 0 : 1);
            Grid.SetColumnSpan(actions, compact ? 2 : 1);
            actions.Margin = compact
                ? new Thickness(0, 8, 0, 0)
                : new Thickness(14, 0, 0, 0);
            actions.HorizontalAlignment = HorizontalAlignment.Left;
            actions.VerticalAlignment = VerticalAlignment.Center;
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
            HidePresetHoverPreview();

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
