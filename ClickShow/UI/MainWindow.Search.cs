using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using ClickShow.Utility;

namespace ClickShow
{
    public partial class MainWindow
    {
        private sealed class SearchResultView
        {
            public SettingsSearchEntry Entry;
            public FrameworkElement Target;
            public string Title;
            public string Section;
            public Button Button;
        }

        private readonly List<SearchResultView> _searchResults = new List<SearchResultView>();
        private int _searchSelected = -1;
        private bool _suppressSearchEvents;

        private string SearchPageLabel(string page)
        {
            switch (page)
            {
                case "Scenes":
                    return L("navScenes");
                case "Silence":
                    return L("secSilence");
                case "General":
                    return L("secGeneral");
                default:
                    return L("navAppearance");
            }
        }

        private void InitializeSearchBehavior()
        {
            Deactivated += (_, _) =>
            {
                if (SettingsSearchPopup != null)
                {
                    SettingsSearchPopup.IsOpen = false;
                }
            };
            SettingsSearchBox.GotKeyboardFocus += (_, _) => ReopenSearchResults();
            SettingsSearchHost.PreviewMouseLeftButtonDown += (_, _) =>
            {
                if (SettingsSearchClear.IsMouseOver) return;
                if (!SettingsSearchBox.IsMouseOver) SettingsSearchBox.Focus();
                ReopenSearchResults();
            };
            PreviewMouseDown += (_, _) =>
            {
                if (!SettingsSearchHost.IsMouseOver && SettingsSearchPopup.Child?.IsMouseOver != true)
                    DismissSearch();
            };
            SettingsSearchBox.LostKeyboardFocus += (_, _) =>
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
                {
                    if (SettingsSearchPopup?.IsOpen == true
                        && !SettingsSearchBox.IsKeyboardFocusWithin
                        && SettingsSearchPopup.Child?.IsMouseOver != true)
                    {
                        SettingsSearchPopup.IsOpen = false;
                    }
                }));
            };
        }

        private bool TryFocusSearch()
        {
            if (_sideButtonCaptureIndex != 0 || _runtime.CaptureArmed || !SettingsSearchBox.Focus())
                return false;
            SettingsSearchBox.SelectAll();
            ReopenSearchResults();
            return true;
        }

        private void DismissSearch()
        {
            if (SettingsSearchPopup.IsOpen) SettingsSearchPopup.IsOpen = false;
            // Keep keyboard shortcuts routed to the window when the click lands on empty space.
            if (SettingsSearchHost.IsKeyboardFocusWithin) RootLayout.Focus();
        }

        private void ReopenSearchResults()
        {
            if (!SettingsSearchPopup.IsOpen && !string.IsNullOrWhiteSpace(SettingsSearchBox.Text))
            {
                RefreshSearchResults();
            }
        }

        private void SettingsSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_suppressSearchEvents || SettingsSearchBox == null)
            {
                return;
            }
            RefreshSearchResults();
        }

        private void SettingsSearch_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (!SettingsSearchPopup.IsOpen)
            {
                return;
            }
            if (e.Key == Key.Down && _searchResults.Count > 0)
            {
                _searchSelected = (_searchSelected + 1) % _searchResults.Count;
                ApplySearchSelection();
                e.Handled = true;
            }
            else if (e.Key == Key.Up && _searchResults.Count > 0)
            {
                _searchSelected = _searchSelected <= 0 ? _searchResults.Count - 1 : _searchSelected - 1;
                ApplySearchSelection();
                e.Handled = true;
            }
            else if (e.Key == Key.Enter && _searchSelected >= 0 && _searchSelected < _searchResults.Count)
            {
                ActivateSearchResult(_searchResults[_searchSelected]);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                SettingsSearchPopup.IsOpen = false;
                e.Handled = true;
            }
        }

        private void SettingsSearchClear_Click(object sender, RoutedEventArgs e)
        {
            ClearSearchBox();
            SettingsSearchBox?.Focus();
        }

        private void ClearSearchBox()
        {
            if (SettingsSearchBox == null) return;
            _suppressSearchEvents = true;
            try
            {
                SettingsSearchBox.Text = "";
            }
            finally
            {
                _suppressSearchEvents = false;
            }
            RefreshSearchResults();
        }

        private void RefreshSearchResults()
        {
            if (SettingsSearchBox == null || SettingsSearchPopup == null)
            {
                return;
            }
            var query = SettingsSearchBox.Text ?? "";
            var hasText = !string.IsNullOrWhiteSpace(query);
            SettingsSearchClear.Visibility = string.IsNullOrEmpty(query)
                ? Visibility.Collapsed
                : Visibility.Visible;
            _searchResults.Clear();
            SettingsSearchResultsPanel?.Children.Clear();
            _searchSelected = -1;
            if (!hasText)
            {
                SettingsSearchPopup.IsOpen = false;
                return;
            }

            var trimmed = query.Trim();
            var matches = new List<SearchResultView>();
            foreach (var entry in SettingsSearchCatalog.Entries)
            {
                var target = FindName(entry.TargetName) as FrameworkElement;
                if (target == null)
                {
                    continue;
                }
                var title = L(entry.TitleKey);
                var section = SearchPageLabel(entry.Page);
                var parts = new List<string> { title, section, entry.Id };
                parts.AddRange(entry.KeywordKeys.Select(L));
                parts.AddRange(entry.Aliases);
                if (!SettingsSearchCatalog.Matches(trimmed, string.Join(" ", parts)))
                {
                    continue;
                }
                if (target == DisplayRow && !ShowDisplayChoices(MonitorHelper.ConnectedDisplays())) continue;
                if (target == CaptureRow && target.Visibility == Visibility.Collapsed) continue;
                matches.Add(new SearchResultView
                {
                    Entry = entry,
                    Target = target,
                    Title = title,
                    Section = section
                });
            }
            // Prefer entries whose title starts with the query, then keep catalog order.
            _searchResults.AddRange(matches.OrderByDescending(
                result => result.Title.StartsWith(trimmed, StringComparison.OrdinalIgnoreCase)));

            var buttonStyle = TryFindResource("SearchResultButton") as Style;
            for (var i = 0; i < _searchResults.Count; i++)
            {
                var result = _searchResults[i];
                var titleBlock = new TextBlock
                {
                    Text = result.Title,
                    FontSize = 13,
                    TextWrapping = TextWrapping.Wrap
                };
                titleBlock.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
                var sectionBlock = new TextBlock
                {
                    Text = result.Section,
                    FontSize = 11.5,
                    Margin = new Thickness(0, 2, 0, 0)
                };
                sectionBlock.SetResourceReference(TextBlock.ForegroundProperty, "TextTertiary");
                var content = new StackPanel();
                content.Children.Add(titleBlock);
                content.Children.Add(sectionBlock);
                var button = new Button
                {
                    Style = buttonStyle,
                    Content = content,
                    Tag = i,
                    Focusable = false
                };
                AutomationProperties.SetName(button, result.Title + ", " + result.Section);
                var index = i;
                button.Click += (_, _) =>
                {
                    if (index >= 0 && index < _searchResults.Count)
                    {
                        ActivateSearchResult(_searchResults[index]);
                    }
                };
                button.MouseEnter += (_, _) =>
                {
                    _searchSelected = index;
                    ApplySearchSelection();
                };
                result.Button = button;
                SettingsSearchResultsPanel.Children.Add(button);
            }

            SettingsSearchHint.Visibility = _searchResults.Count == 0
                ? Visibility.Visible
                : Visibility.Collapsed;
            SettingsSearchEmpty.Visibility = _searchResults.Count == 0
                ? Visibility.Visible
                : Visibility.Collapsed;
            SettingsSearchPopup.IsOpen = true;
            if (_searchResults.Count > 0)
            {
                _searchSelected = 0;
                ApplySearchSelection();
            }
        }

        private void ApplySearchSelection()
        {
            for (var i = 0; i < _searchResults.Count; i++)
            {
                var result = _searchResults[i];
                if (result.Button == null)
                {
                    continue;
                }
                if (i == _searchSelected)
                {
                    result.Button.SetResourceReference(Control.BackgroundProperty, "ControlHover");
                    result.Button.BringIntoView();
                }
                else
                {
                    result.Button.ClearValue(Control.BackgroundProperty);
                }
            }
        }

        private void ActivateSearchResult(SearchResultView result)
        {
            if (!SettingsSearchPopup.IsOpen || result == null)
            {
                return;
            }
            DismissSearch();
            ClearSearchBox();
            switch (result.Entry.Page)
            {
                case "Scenes":
                    NavScenes.IsChecked = true;
                    break;
                case "Silence":
                    if (NavSilence != null) NavSilence.IsChecked = true;
                    break;
                case "General":
                    if (NavGeneral != null) NavGeneral.IsChecked = true;
                    break;
                default:
                    if (NavAppearance != null) NavAppearance.IsChecked = true;
                    break;
            }
            var target = result.Target;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
            {
                if (_closed || target == null)
                {
                    return;
                }
                target.BringIntoView();
                Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() => HighlightSearchTarget(target)));
            }));
        }

        private void HighlightSearchTarget(FrameworkElement target)
        {
            if (target == null || !target.IsVisible)
            {
                return;
            }
            var layer = AdornerLayer.GetAdornerLayer(target);
            if (layer == null)
            {
                return;
            }
            var brush = TryFindResource("AccentControl") as Brush ?? Brushes.DodgerBlue;
            var adorner = new ClickShow.UI.SearchHighlightAdorner(target, brush);
            layer.Add(adorner);
            var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(1400))
            {
                BeginTime = TimeSpan.FromMilliseconds(550),
                FillBehavior = FillBehavior.HoldEnd
            };
            fade.Completed += (_, _) => layer.Remove(adorner);
            adorner.BeginAnimation(UIElement.OpacityProperty, fade);
        }
    }
}
