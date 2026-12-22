using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using ClickShow.Settings;
using ClickShow.Utility;

namespace ClickShow
{
    public partial class ColorSourceDot : UserControl
    {
        private static readonly StringToBrushConverter ToBrush = new();

        public static readonly DependencyProperty ModeProperty = DependencyProperty.Register(
            nameof(Mode), typeof(string), typeof(ColorSourceDot),
            new PropertyMetadata(null, (d, _) => ((ColorSourceDot)d).UpdateSource()));

        public string Mode
        {
            get => (string)GetValue(ModeProperty);
            set => SetValue(ModeProperty, value);
        }

        public bool IsTrail { get; set; }

        public ColorSourceDot()
        {
            InitializeComponent();
            Loaded += (_, _) => UpdateSource();
        }

        private void UpdateSource()
        {
            if (!IsLoaded) return;
            bool auto = Mode == "Auto";
            Automatic.Visibility = auto ? Visibility.Visible : Visibility.Collapsed;
            Sample.Visibility = auto ? Visibility.Collapsed : Visibility.Visible;
            Swatch.ClearValue(Shape.FillProperty);
            if (auto || Mode == null) return;
            if (Mode == "Accent")
            {
                Swatch.SetResourceReference(Shape.FillProperty, "Accent");
                return;
            }

            // 弹出列表与选中栏不在同一棵可视树中，均绑定到所属下拉框的当前配置。
            var owner = FindOwner();
            if (owner == null) return;
            var path = Mode == "Custom"
                ? (IsTrail ? nameof(AppearanceSetting.TrailColor) : nameof(AppearanceSetting.ScrollFeedbackColor))
                : $"MouseButtonSettings[{Mode}].Color";
            Swatch.SetBinding(Shape.FillProperty, new Binding("DataContext." + path)
            {
                Source = owner, Converter = ToBrush, Mode = BindingMode.OneWay
            });
        }

        private ComboBox FindOwner()
        {
            for (var parent = VisualTreeHelper.GetParent(this); parent != null;
                 parent = VisualTreeHelper.GetParent(parent))
            {
                if (parent is ComboBox combo) return combo;
                if (parent is ComboBoxItem item)
                    return ItemsControl.ItemsControlFromItemContainer(item) as ComboBox;
            }
            return null;
        }
    }
}
