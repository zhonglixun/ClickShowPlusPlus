using System.Windows;
using System.Windows.Controls;
using ClickShow.Settings;
using ClickShow.UI;
using ClickShow.Utility;

namespace ClickShow
{
    public partial class TrailSettingsView : UserControl
    {
        public TrailSettingsView()
        {
            InitializeComponent();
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
