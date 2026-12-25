using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ClickShow.Utility;

namespace ClickShow.UI
{
    public partial class WhatsNewDialog : Window
    {
        private readonly string _releasePage;

        public WhatsNewDialog(Version version, string releasePage, UpdateHighlightContent content)
        {
            InitializeComponent();
            _releasePage = releasePage;
            var workArea = SystemParameters.WorkArea;
            var maxHeight = Math.Min(640, Math.Max(200, workArea.Height - 48));
            MinHeight = Math.Min(260, maxHeight);
            MaxHeight = maxHeight;
            Width = Math.Min(520, Math.Max(320, workArea.Width - 32));

            VersionBadge.Text = "v" + version.ToString(3);
            Headline.Text = content?.Title ?? "";
            Headline.Visibility = string.IsNullOrWhiteSpace(Headline.Text)
                ? Visibility.Collapsed : Visibility.Visible;
            Summary.Text = content?.Summary ?? "";
            Summary.Visibility = string.IsNullOrWhiteSpace(Summary.Text)
                ? Visibility.Collapsed : Visibility.Visible;
            HighlightsList.ItemsSource = content?.Items?
                .Select(item => new HighlightItem(item))
                .ToList();
            FullNotesButton.Visibility = Uri.TryCreate(releasePage, UriKind.Absolute, out var uri)
                && uri.Scheme == Uri.UriSchemeHttps ? Visibility.Visible : Visibility.Collapsed;

            SourceInitialized += (_, _) => DwmHelper.ApplyRoundedCorners(this);
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();

        private void Dismiss_Click(object sender, RoutedEventArgs e) => Close();

        private void ToggleDemo_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement { DataContext: HighlightItem item } && item.HasDemo)
            {
                item.IsExpanded = !item.IsExpanded;
                if (item.IsExpanded && sender is DependencyObject source)
                {
                    Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
                    {
                        var demo = FindDemo(source);
                        if (demo == null)
                        {
                            return;
                        }
                        demo.UpdateLayout();
                        demo.BringIntoView();
                    }));
                }
            }
        }

        private static WhatsNewDemoView FindDemo(DependencyObject source)
        {
            for (var current = source; current != null; current = VisualTreeHelper.GetParent(current))
            {
                var demo = FindDescendant<WhatsNewDemoView>(current);
                if (demo != null)
                {
                    return demo;
                }
            }
            return null;
        }

        private static T FindDescendant<T>(DependencyObject parent) where T : DependencyObject
        {
            var count = VisualTreeHelper.GetChildrenCount(parent);
            for (var i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T match)
                {
                    return match;
                }
                var descendant = FindDescendant<T>(child);
                if (descendant != null)
                {
                    return descendant;
                }
            }
            return null;
        }

        private void FullNotes_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(_releasePage))
                {
                    Process.Start(new ProcessStartInfo(_releasePage) { UseShellExecute = true });
                }
            }
            catch (Exception ex)
            {
                AppLog.Warn("Failed to open release notes.", ex);
            }
            Close();
        }

        private void Dialog_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Escape)
            {
                return;
            }
            Close();
            e.Handled = true;
        }

        private static string L(string key) =>
            Application.Current?.TryFindResource(key) as string ?? key;

        private sealed class HighlightItem : INotifyPropertyChanged
        {
            private bool _expanded;

            public HighlightItem(UpdateHighlight source)
            {
                Title = source.Title;
                Description = source.Description;
                Demo = source.Demo;
            }

            public string Title { get; }
            public string Description { get; }
            public UpdateDemoKind Demo { get; }
            public bool HasDescription => !string.IsNullOrWhiteSpace(Description);
            public bool HasDemo => Demo != UpdateDemoKind.None;

            public bool IsExpanded
            {
                get => _expanded;
                set
                {
                    if (_expanded == value)
                    {
                        return;
                    }
                    _expanded = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(ToggleText));
                    OnPropertyChanged(nameof(ToggleGlyph));
                }
            }

            public string ToggleText => L(IsExpanded ? "whatsNewHideDemo" : "whatsNewPlayDemo");
            public string ToggleGlyph => IsExpanded ? "▾" : "▸";

            public event PropertyChangedEventHandler PropertyChanged;

            private void OnPropertyChanged([CallerMemberName] string propertyName = null) =>
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
