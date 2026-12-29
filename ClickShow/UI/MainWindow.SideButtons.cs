using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using ClickShow.MouseHook;
using ClickShow.Settings;

namespace ClickShow
{
    public partial class MainWindow
    {
        public sealed class SideButtonRuleView
        {
            public SideButtonRuleView(SideButtonRule rule, string display, string removeLabel)
            {
                Rule = rule;
                Display = display;
                RemoveLabel = removeLabel;
            }

            public SideButtonRule Rule { get; }
            public string Display { get; }
            public string RemoveLabel { get; }
        }

        private int _sideButtonCaptureIndex;
        public ObservableCollection<SideButtonRuleView> SideButtonRuleItems { get; } =
            new ObservableCollection<SideButtonRuleView>();

        private void SideButtonRecord_Click(object sender, RoutedEventArgs e)
        {
            if (Setting == null
                || sender is not Button button
                || button.Tag is not string tag
                || !int.TryParse(tag, out var index))
            {
                return;
            }
            index = index == 2 ? 2 : 1;
            if (_sideButtonCaptureIndex == index)
            {
                _sideButtonCaptureIndex = 0;
                _runtime.CancelSideButtonCapture();
                RefreshSideButtonUi();
                return;
            }
            _sideButtonCaptureIndex = index;
            _runtime.BeginSideButtonCapture(index);
            RefreshSideButtonUi();
        }

        private void SideButtonClear_Click(object sender, RoutedEventArgs e)
        {
            if (Setting == null
                || sender is not Button button
                || button.Tag is not string tag
                || !int.TryParse(tag, out var index))
            {
                return;
            }
            index = index == 2 ? 2 : 1;
            if (_sideButtonCaptureIndex == index)
            {
                _sideButtonCaptureIndex = 0;
                _runtime.CancelSideButtonCapture();
            }
            Setting.ClearSideButton(index);
            _runtime.SaveSettings();
            RefreshSideButtonUi();
        }

        private void SideButtonSwap_Click(object sender, RoutedEventArgs e)
        {
            if (Setting == null)
            {
                return;
            }
            Setting.SwapSideButtons();
            _runtime.SaveSettings();
            RefreshSideButtonUi();
        }

        private void Runtime_SideButtonCaptured(object sender, ClickShowRuntime.SideButtonCapturedEventArgs e)
        {
            Dispatcher.InvokeAsync(() =>
            {
                if (_closed || Setting == null)
                {
                    return;
                }
                _sideButtonCaptureIndex = 0;
                Setting.RecordSideButton(e.Index, e.Trigger);
                _runtime.SaveSettings();
                RefreshSideButtonUi();
            });
        }

        private void RefreshSideButtonUi()
        {
            if (Setting == null
                || SideButton1Status == null
                || SideButton2Status == null)
            {
                return;
            }
            RefreshSideButtonRow(1, SideButton1Status, SideButton1Record, SideButton1Clear, Setting.SideButton1Trigger);
            RefreshSideButtonRow(2, SideButton2Status, SideButton2Record, SideButton2Clear, Setting.SideButton2Trigger);
            // Swap inputs, not the calibration targets. The diagram and each colour's
            // glyph stay fixed (lower = X1, upper = X2), even when whole rows move.
            var swapped = Setting.SideButtonsSwapped;
            var first = swapped ? X2ColorRow : X1ColorRow;
            var second = swapped ? X1ColorRow : X2ColorRow;
            if (first?.Parent is StackPanel panel && second?.Parent == panel)
            {
                var index = panel.Children.IndexOf(second);
                if (panel.Children.IndexOf(first) > index)
                {
                    panel.Children.Remove(first);
                    panel.Children.Insert(index, first);
                }
            }
            RefreshSideButtonRulesUi();
            RefreshSideButtonUnknownUi();
        }

        private void RefreshSideButtonRow(
            int index,
            TextBlock status,
            Button record,
            Button clear,
            string trigger)
        {
            var recording = _sideButtonCaptureIndex == index;
            var recordText = L(recording ? "cancelButton" : "sideButtonRecord");
            record.Content = recordText;
            AutomationProperties.SetName(record, recordText);
            var swapped = Setting.SideButtonsSwapped;
            clear.IsEnabled = !recording && (!string.IsNullOrWhiteSpace(trigger) || swapped);
            AutomationProperties.SetName(clear, L("sideButtonClear"));
            status.Text = recording
                ? L("sideButtonRecording")
                : !string.IsNullOrWhiteSpace(trigger)
                    ? L("sideButtonStatusRecorded") + " " + SideButtonTrigger.FormatDisplay(trigger)
                    : L(swapped ? "sideButtonStatusAutoSwapped" : "sideButtonStatusAuto");
        }

        private void RefreshSideButtonRulesUi()
        {
            SideButtonRuleItems.Clear();
            var rules = Setting?.SideButtonRules;
            if (rules != null)
            {
                foreach (var rule in rules)
                {
                    if (rule == null) continue;
                    var side = rule.Side == 1 ? L("sideButtonX1") : L("sideButtonX2");
                    var display = $"{rule.Process}  ·  {side}  ·  {SideButtonTrigger.FormatDisplay(rule.Trigger)}";
                    SideButtonRuleItems.Add(new SideButtonRuleView(rule, display, L("sideButtonRuleRemove")));
                }
            }
            if (SideButtonRulesEmpty != null)
            {
                SideButtonRulesEmpty.Visibility = SideButtonRuleItems.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
            if (SideButtonRulesList != null)
            {
                SideButtonRulesList.Visibility = SideButtonRuleItems.Count == 0
                    ? Visibility.Collapsed
                    : Visibility.Visible;
            }
        }

        private void RefreshSideButtonUnknownUi()
        {
            if (SideButtonUnknownPanel == null || SideButtonUnknownText == null || SideButtonUnknownHint == null)
            {
                return;
            }
            var pending = _runtime.PendingUnknownChord;
            if (pending == null)
            {
                SideButtonUnknownPanel.Visibility = Visibility.Collapsed;
                return;
            }
            SideButtonUnknownPanel.Visibility = Visibility.Visible;
            SideButtonUnknownText.Text = string.Format(
                L("sideButtonUnknownDetected"),
                SideButtonTrigger.FormatDisplay(pending.Trigger),
                pending.Process);
            SideButtonUnknownHint.Text = L("sideButtonUnknownHint");
        }

        private void Runtime_UnknownSideButtonChordChanged(object sender, EventArgs e)
        {
            Dispatcher.InvokeAsync(() =>
            {
                if (!_closed) RefreshSideButtonUi();
            });
        }

        private void SideButtonUnknownBind_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button
                || button.Tag is not string tag
                || !int.TryParse(tag, out var side)
                || side is not (1 or 2))
            {
                return;
            }
            _runtime.BindPendingUnknownChord(side);
            RefreshSideButtonUi();
        }

        private void SideButtonUnknownIgnore_Click(object sender, RoutedEventArgs e)
        {
            _runtime.IgnorePendingUnknownChord();
            RefreshSideButtonUi();
        }

        private void SideButtonRuleRemove_Click(object sender, RoutedEventArgs e)
        {
            if (Setting == null || sender is not Button button || button.Tag is not SideButtonRuleView view)
            {
                return;
            }
            var rules = Setting.SideButtonRules
                .Where(rule => rule != null && !ReferenceEquals(rule, view.Rule))
                .ToList();
            Setting.SideButtonRules = rules;
            _runtime.SaveSettings();
            RefreshSideButtonUi();
        }
    }
}
