using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using ClickShow.Settings;
using ClickShow.UI;
using ClickShow.Utility;

namespace ClickShow
{
    public partial class TrailSettingsView : UserControl
    {
        private AppearanceSetting _hooked;

        public TrailSettingsView()
        {
            InitializeComponent();
            DataContextChanged += (_, _) => RefreshDataContext();
            Loaded += (_, _) => RefreshDataContext();
            Unloaded += (_, _) => HookDataContext(null);
        }

        private void RefreshDataContext()
        {
            if (!IsLoaded)
            {
                return;
            }
            HookDataContext(DataContext as AppearanceSetting);
            RefreshResetLink();
        }

        private void HookDataContext(AppearanceSetting next)
        {
            if (ReferenceEquals(next, _hooked))
            {
                return;
            }
            if (_hooked != null)
            {
                _hooked.PropertyChanged -= OnAppearanceChanged;
            }
            _hooked = next;
            if (_hooked != null)
            {
                _hooked.PropertyChanged += OnAppearanceChanged;
            }
        }

        private void OnAppearanceChanged(object sender, PropertyChangedEventArgs e)
        {
            RefreshResetLink();
        }

        private void RefreshResetLink()
        {
            if (TrailResetLink == null)
            {
                return;
            }
            var appearance = DataContext as AppearanceSetting;
            var defaults = new AppearanceSetting();
            var modified = appearance != null && (
                appearance.EnableTrail != defaults.EnableTrail
                || appearance.EnableTrailMorph != defaults.EnableTrailMorph
                || appearance.EnableTrailShaping != defaults.EnableTrailShaping
                || !string.Equals(appearance.TrailColorMode, defaults.TrailColorMode, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(appearance.TrailColor, defaults.TrailColor, StringComparison.OrdinalIgnoreCase)
                || appearance.TrailSpeed != defaults.TrailSpeed
                || appearance.TrailLength != defaults.TrailLength
                || appearance.TrailFadeMs != defaults.TrailFadeMs);
            TrailResetLink.Visibility = modified ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is not AppearanceSetting appearance)
            {
                return;
            }
            var defaults = new AppearanceSetting();
            appearance.EnableTrail = defaults.EnableTrail;
            appearance.EnableTrailMorph = defaults.EnableTrailMorph;
            appearance.EnableTrailShaping = defaults.EnableTrailShaping;
            appearance.TrailColorMode = defaults.TrailColorMode;
            appearance.TrailColor = defaults.TrailColor;
            appearance.TrailSpeed = defaults.TrailSpeed;
            appearance.TrailLength = defaults.TrailLength;
            appearance.TrailFadeMs = defaults.TrailFadeMs;
        }

        private void PickColor_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is not AppearanceSetting appearance)
            {
                return;
            }

            var dialog = new ColorPickerDialog(appearance.TrailColor) { Owner = Window.GetWindow(this) };
            if (dialog.ShowDialog() != true || !ReferenceEquals(appearance, DataContext)
                || !SettingsStore.IsValidColor(dialog.SelectedColorHex))
            {
                return;
            }

            appearance.TrailColor = dialog.SelectedColorHex;
            appearance.TrailColorMode = "Custom";
        }
    }
}
