using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ClickShow.Settings;
using ClickShow.Utility;

namespace ClickShow.UI
{
    /// <summary>
    /// Four-step, skippable first-run customization flow. Works on a private draft
    /// so closing the window without finishing never mutates the real settings.
    /// Theme and accent are previewed live through App resources and restored on cancel.
    /// </summary>
    public partial class OnboardingWindow : Window
    {
        private readonly AppSetting _original;
        private readonly AppSetting _draft;
        private readonly AppearanceSetting _active;
        private readonly bool _firstRun;
        private readonly List<RadioButton> _accentRadios = new List<RadioButton>();
        private RadioButton _accentCustom;
        private int _step = 1;
        private bool _initializing;
        private bool _accepted;

        public AppSetting ResultSetting { get; private set; }

        public OnboardingWindow(AppSetting source, bool firstRun)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }
            _original = source.Clone();
            _draft = source.Clone();
            // The UI theme is independent from the active effects profile. Keep the
            // same profile throughout the wizard, including a live theme preview.
            _active = _draft.ActiveAppearance;
            _firstRun = firstRun;
            _initializing = true;
            InitializeComponent();
            PreviewCursor.Refresh();

            var work = SystemParameters.WorkArea;
            MinWidth = Math.Min(580, Math.Max(420, work.Width - 40));
            MinHeight = Math.Min(400, Math.Max(320, work.Height - 40));
            Width = Math.Min(840, Math.Max(MinWidth, work.Width - 64));
            MaxHeight = Math.Max(MinHeight, work.Height - 48);
            SizeChanged += (_, _) => UpdateResponsiveLayout();

            BuildAccentSwatches();
            try
            {
                Step1Classic.IsChecked = !_draft.EnableGlow;
                Step1Glow.IsChecked = _draft.EnableGlow;

                Step2ThemeSystem.IsChecked = _draft.UiThemeMode == UiThemeMode.System;
                Step2ThemeLight.IsChecked = _draft.UiThemeMode == UiThemeMode.Light;
                Step2ThemeDark.IsChecked = _draft.UiThemeMode == UiThemeMode.Dark;
                SelectAccent(_draft.AccentColor);

                InitializeStep3Controls();

                Step4HoldSwitch.IsChecked = _active.EnableHoldFeedback;
                Step4ScrollSwitch.IsChecked = _active.EnableScrollFeedback;
                Step4HoverSwitch.IsChecked = _active.EnableHoverDot;
                Step4TrailSwitch.IsChecked = _active.EnableTrail;
            }
            finally
            {
                _initializing = false;
            }

            UpdatePreviews();
            UpdateResponsiveLayout();
            ShowStep(1);
            DwmHelper.AttachBackdrop(this, RootSurface);
            Closed += OnClosedRestorePreview;
        }

        private string L(string key) => TryFindResource(key) as string ?? key;

        private void UpdateResponsiveLayout()
        {
            if (Step2Preview != null)
            {
                Step2Preview.Visibility = ActualWidth >= 680 ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void BuildAccentSwatches()
        {
            var swatchStyle = TryFindResource("AccentSwatch") as Style;
            var customStyle = TryFindResource("AccentCustomSwatch") as Style;
            foreach (var preset in AccentPalette.All)
            {
                var radio = new RadioButton
                {
                    GroupName = "OnboardingAccent",
                    Tag = preset.Key,
                    Style = swatchStyle,
                    Margin = new Thickness(0, 0, 4, 6)
                };
                radio.SetResourceReference(Control.BackgroundProperty, "Swatch." + preset.Key);
                radio.SetResourceReference(FrameworkElement.ToolTipProperty, preset.LabelKey);
                AutomationProperties.SetName(radio, TryFindResource(preset.LabelKey) as string ?? preset.Key);
                radio.Checked += AccentChoice_Checked;
                _accentRadios.Add(radio);
                OnboardingAccentHost.Children.Add(radio);
            }
            _accentCustom = new RadioButton
            {
                GroupName = "OnboardingAccent",
                Tag = AccentPalette.CustomKey,
                Style = customStyle,
                Margin = new Thickness(10, 0, 0, 6)
            };
            _accentCustom.SetResourceReference(FrameworkElement.ToolTipProperty, "accentCustom");
            AutomationProperties.SetName(_accentCustom, L("accentCustom"));
            _accentCustom.Click += AccentCustom_Click;
            _accentRadios.Add(_accentCustom);
            OnboardingAccentHost.Children.Add(_accentCustom);
        }

        private void SelectAccent(string code)
        {
            var normalized = string.Equals(code, AccentPalette.CustomKey, StringComparison.OrdinalIgnoreCase)
                ? AccentPalette.CustomKey
                : AccentPalette.Find(code).Key;
            foreach (var radio in _accentRadios)
            {
                radio.IsChecked = string.Equals((string)radio.Tag, normalized, StringComparison.OrdinalIgnoreCase);
            }
        }

        private void StyleChoice_Checked(object sender, RoutedEventArgs e)
        {
            if (_initializing)
            {
                return;
            }
            _draft.EnableGlow = string.Equals((sender as RadioButton)?.Tag as string, "Glow", StringComparison.OrdinalIgnoreCase);
            UpdatePreviews();
            Step1ClassicPreview.Replay();
            Step1GlowPreview.Replay();
        }

        private void ThemeChoice_Checked(object sender, RoutedEventArgs e)
        {
            if (_initializing)
            {
                return;
            }
            if (!Enum.TryParse((sender as RadioButton)?.Tag as string, out UiThemeMode mode))
            {
                return;
            }
            _draft.UiThemeMode = mode;
            ApplyPreviewThemeAndAccent();
            UpdatePreviews();
        }

        private void AccentChoice_Checked(object sender, RoutedEventArgs e)
        {
            if (_initializing || sender is not RadioButton radio || radio.Tag is not string code)
            {
                return;
            }
            _draft.AccentColor = code;
            ApplyPreviewAccent();
            UpdatePreviews();
        }

        private void AccentCustom_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new ColorPickerDialog(_draft.CustomAccentColor)
            {
                Owner = this
            };
            if (dialog.ShowDialog() != true)
            {
                _initializing = true;
                try
                {
                    SelectAccent(_draft.AccentColor);
                }
                finally
                {
                    _initializing = false;
                }
                return;
            }
            _draft.CustomAccentColor = dialog.SelectedColorHex;
            _draft.AccentColor = AccentPalette.CustomKey;
            _initializing = true;
            try
            {
                SelectAccent(AccentPalette.CustomKey);
            }
            finally
            {
                _initializing = false;
            }
            ApplyPreviewAccent();
            UpdatePreviews();
        }

        private void InitializeStep3Controls()
        {
            var active = _active;
            (active.IndicatorSize < 127.5 ? Step3SizeCompact
                : active.IndicatorSize < 172.5 ? Step3SizeBalanced
                : Step3SizeBold).IsChecked = true;
            (active.RippleDurationMs < 350 ? Step3DurationQuick
                : active.RippleDurationMs < 475 ? Step3DurationNatural
                : Step3DurationCalm).IsChecked = true;
            SelectStep3Easing(active.RippleEasing);
        }

        private void SelectStep3Easing(string code)
        {
            var map = new Dictionary<string, RadioButton>
            {
                { "Linear", Step3EasingLinear },
                { "CubicOut", Step3EasingCubic },
                { "ExponentialOut", Step3EasingExpo },
                { "BackOut", Step3EasingBack },
                { "ElasticOut", Step3EasingElastic }
            };
            if (map.TryGetValue(code ?? "CubicOut", out var radio))
            {
                radio.IsChecked = true;
            }
            else
            {
                Step3EasingCubic.IsChecked = true;
            }
        }

        private void Step3Preset_Click(object sender, RoutedEventArgs e)
        {
            if (_initializing || sender is not RadioButton { Tag: string choice })
            {
                return;
            }
            ApplyRippleChoice(_draft.Light, choice);
            ApplyRippleChoice(_draft.Dark, choice);
            UpdatePreviews();
            Step3Preview.Replay();
        }

        // The nearest preset is only an initial hint. Apply only the group the
        // user picked, never round unrelated values in either profile.
        internal static void ApplyRippleChoice(AppearanceSetting appearance, string choice)
        {
            switch (choice)
            {
                case "Compact": appearance.IndicatorSize = 105; break;
                case "Balanced": appearance.IndicatorSize = 150; break;
                case "Bold": appearance.IndicatorSize = 195; break;
                case "Quick": appearance.RippleDurationMs = 300; break;
                case "Natural": appearance.RippleDurationMs = 400; break;
                case "Calm": appearance.RippleDurationMs = 550; break;
                default:
                    if (Array.IndexOf(RippleEasingFactory.Supported, choice) >= 0)
                        appearance.RippleEasing = choice;
                    break;
            }
        }

        private void ExtraSwitch_Changed(object sender, RoutedEventArgs e)
        {
            if (_initializing || sender is not CheckBox toggle)
            {
                return;
            }
            var enabled = toggle.IsChecked == true;
            foreach (var appearance in new[] { _draft.Light, _draft.Dark })
            {
                if (toggle == Step4HoldSwitch) appearance.EnableHoldFeedback = enabled;
                else if (toggle == Step4ScrollSwitch) appearance.EnableScrollFeedback = enabled;
                else if (toggle == Step4HoverSwitch) appearance.EnableHoverDot = enabled;
                else if (toggle == Step4TrailSwitch) appearance.EnableTrail = enabled;
            }
            UpdatePreviews();
        }

        private void UpdatePreviews()
        {
            if (_draft == null || Step1ClassicPreview == null)
            {
                return;
            }
            var active = _active;
            var color = active.MouseButtonSettings.TryGetValue(System.Windows.Forms.MouseButtons.Left, out var left)
                ? left.Color
                : "#FF3B82F6";
            Step1ClassicPreview.ColorHex = color;
            Step1GlowPreview.ColorHex = color;
            Step1ClassicPreview.Glow = false;
            Step1GlowPreview.Glow = true;
            Step1ClassicPreview.SizeDip = 140;
            Step1GlowPreview.SizeDip = 140;
            Step1ClassicPreview.DurationMs = 520;
            Step1GlowPreview.DurationMs = 520;
            Step1ClassicPreview.Easing = "CubicOut";
            Step1GlowPreview.Easing = "CubicOut";
            Step3Preview.ColorHex = color;
            Step3Preview.SizeDip = active.IndicatorSize;
            Step3Preview.DurationMs = active.RippleDurationMs;
            Step3Preview.Easing = active.RippleEasing;
            Step3Preview.Glow = _draft.EnableGlow;

            Step4HoldPreview.ColorHex = color;
            Step4HoldPreview.SizeDip = active.IndicatorSize;
            Step4HoldPreview.Breathing = active.EnableHoldBreathing;
            Step4HoldPreview.Glow = _draft.EnableGlow;

            Step4ScrollPreview.ScrollStyle = active.ScrollStyle;
            Step4ScrollPreview.ScrollColorHex = ResolveScrollColor(active);
            Step4ScrollPreview.ScrollUpStart = active.ScrollUpStartDistance;
            Step4ScrollPreview.ScrollTravel = active.ScrollTravelDistance;
            Step4ScrollPreview.Glow = _draft.EnableGlow;

            Step4HoverPreview.HoverFill = active.HoverDotFill;
            Step4HoverPreview.HoverSize = active.HoverDotSize;
            Step4HoverPreview.HoverShape = active.HoverDotShape;
            Step4HoverPreview.HoverEffect = active.HoverDotEffect;
            Step4HoverPreview.AppGlow = _draft.EnableGlow;

            Step4TrailPreview.TrailColorHex = ResolveTrailColor(active);
            Step4TrailPreview.TrailAutomatic = string.Equals(
                active.TrailColorMode, "Auto", StringComparison.OrdinalIgnoreCase);
            Step4TrailPreview.TrailLength = active.TrailLength;
            Step4TrailPreview.TrailSpeed = active.TrailSpeed;
            Step4TrailPreview.TrailFadeMs = active.TrailFadeMs;
            Step4TrailPreview.TrailMorph = active.EnableTrailMorph;
            Step4TrailPreview.TrailShaping = active.EnableTrailShaping;
            Step4TrailPreview.Glow = _draft.EnableGlow;
        }

        private string ResolveScrollColor(AppearanceSetting active)
        {
            if (Enum.TryParse<System.Windows.Forms.MouseButtons>(
                    active.ScrollFeedbackColorMode, true, out var key)
                && active.MouseButtonSettings.TryGetValue(key, out var button))
            {
                return button.Color;
            }
            return active.ScrollFeedbackColor;
        }

        private string ResolveTrailColor(AppearanceSetting active)
        {
            if (string.Equals(active.TrailColorMode, "Custom", StringComparison.OrdinalIgnoreCase))
            {
                return active.TrailColor;
            }
            if (string.Equals(active.TrailColorMode, "Accent", StringComparison.OrdinalIgnoreCase))
            {
                if (TryFindResource("Accent") is SolidColorBrush accent)
                {
                    var c = accent.Color;
                    return $"#FF{c.R:X2}{c.G:X2}{c.B:X2}";
                }
                return "#FF3B82F6";
            }
            if (Enum.TryParse<System.Windows.Forms.MouseButtons>(
                    active.TrailColorMode, true, out var key)
                && active.MouseButtonSettings.TryGetValue(key, out var button))
            {
                return button.Color;
            }
            return "#FFFFFFFF";
        }

        private void ApplyPreviewThemeAndAccent()
        {
            App.ApplyUiThemeMode(_draft.UiThemeMode);
            ApplyPreviewAccent();
        }

        private void ApplyPreviewAccent()
        {
            App.ApplyAccentPreset(_draft.AccentColor, App.IsCurrentThemeLight, _draft.CustomAccentColor);
        }

        private void OnClosedRestorePreview(object sender, EventArgs e)
        {
            if (_accepted)
            {
                return;
            }
            App.ApplyUiThemeMode(_original.UiThemeMode);
            App.ApplyAccentPreset(_original.AccentColor, App.IsCurrentThemeLight, _original.CustomAccentColor);
        }

        private void ShowStep(int step)
        {
            _step = Math.Clamp(step, 1, 4);
            Step1Panel.Visibility = _step == 1 ? Visibility.Visible : Visibility.Collapsed;
            Step2Panel.Visibility = _step == 2 ? Visibility.Visible : Visibility.Collapsed;
            Step3Panel.Visibility = _step == 3 ? Visibility.Visible : Visibility.Collapsed;
            Step4Panel.Visibility = _step == 4 ? Visibility.Visible : Visibility.Collapsed;
            switch (_step)
            {
                case 1:
                    Step1ClassicPreview.Replay();
                    Step1GlowPreview.Replay();
                    break;
                case 3:
                    Step3Preview.Replay();
                    break;
                case 4:
                    Step4HoldPreview.Replay();
                    Step4ScrollPreview.Replay();
                    Step4HoverPreview.Replay();
                    Step4TrailPreview.Replay();
                    break;
            }
            StepIndicator.Text = string.Format(L("onboardingStepIndicator"), _step, 4);
            BackButton.Visibility = _step > 1 ? Visibility.Visible : Visibility.Collapsed;
            NextButton.Content = _step == 4 ? L("onboardingFinish") : L("onboardingNext");
            SkipButton.Content = _firstRun ? L("onboardingSkipRecommendation") : L("cancelButton");
        }

        private void Next_Click(object sender, RoutedEventArgs e)
        {
            if (_step < 4)
            {
                ShowStep(_step + 1);
                return;
            }
            Finish();
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            if (_step > 1)
            {
                ShowStep(_step - 1);
            }
        }

        private void Skip_Click(object sender, RoutedEventArgs e)
        {
            // First run keeps the recommended settings; replay keeps the user's
            // previous settings. In either case, drop the unfinished draft.
            Close();
        }

        private void Finish()
        {
            _draft.OnboardingCompleted = true;
            ResultSetting = _draft;
            _accepted = true;
            DialogResult = true;
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Close();
            }
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed && e.ClickCount == 1)
            {
                try
                {
                    DragMove();
                }
                catch (InvalidOperationException)
                {
                }
            }
        }
    }
}
