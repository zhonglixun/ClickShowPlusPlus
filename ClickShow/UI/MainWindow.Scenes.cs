using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ClickShow.Settings;
using ClickShow.Utility;
using Microsoft.Win32;
using Command = ClickShow.Utility.SceneShortcuts.Command;

namespace ClickShow
{
    public partial class MainWindow
    {
        private bool _updatingScenes;

        public bool PresentationMode
        {
            get => _runtime.Presenting;
            set => _runtime.Presenting = value;
        }

        public bool DesktopEffectsEnabled
        {
            get => _runtime.DesktopEnabled;
            set => _runtime.DesktopEnabled = value;
        }

        private void Runtime_SceneChanged(object sender, EventArgs e)
        {
            OnPropertyChanged(nameof(PresentationMode));
            OnPropertyChanged(nameof(DesktopEffectsEnabled));
            RefreshScenes();
        }

        private void RefreshScenes()
        {
            if (_currentSectionKey != "Scenes" || _updatingScenes || SceneAppList == null || Setting == null) return;
            _updatingScenes = true;
            try
            {
                RefreshSceneStatus();
                ResumeMute.IsEnabled = _runtime.Muted;
                bool custom = Setting.PresentationProfile != null;
                PresentationProfileLabel.Text = L(custom ? "presentCustom" : "presentDefault");
                ResetPresentationButton.IsEnabled = custom;
                ToggleChoice.Refresh(Setting.ToggleShortcut, _runtime.ShortcutIssue(Command.Toggle));
                PresentChoice.Refresh(Setting.PresentationShortcut, _runtime.ShortcutIssue(Command.Present));
                bool shortcut = Setting.FocusActivation == FocusActivation.Shortcut;
                FocusChoice.Visibility = shortcut ? Visibility.Visible : Visibility.Collapsed;
                FocusGestureHint.Visibility = shortcut ? Visibility.Collapsed : Visibility.Visible;
                FocusHint.SetResourceReference(TextBlock.TextProperty, Setting.FocusActivation switch
                {
                    FocusActivation.Shortcut => "focusHint",
                    FocusActivation.Shake => "focusShakeHint",
                    _ => "focusCtrlHint"
                });
                FocusChoice.Refresh(Setting.FocusShortcut, _runtime.ShortcutIssue(Command.Focus));
                FocusColorChoice.ItemsSource = AppSetting.FocusColorModes.Select(FocusOption).ToArray();
                FocusColorChoice.SelectedValue = Setting.FocusColorMode;

                RefreshDisplays(MonitorHelper.ConnectedDisplays());
                SceneAppList.ItemsSource = Setting.AppProfiles.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToArray();
            }
            finally { _updatingScenes = false; }
        }

        private void RefreshSceneStatus()
        {
            if (_currentSectionKey != "Scenes") return;
            var status = _runtime.SceneStatus;
            var last = status is "statusEditing" or "statusReady" ? _runtime.Effects?.LastSuppression : null;
            SceneStatusText.Text = last != null ? L("lastSuppression") + " " + L(last)
                : status is "statusEditing" or "statusDisplaysMissing" ? "" : L(status);
            SceneStatusText.Visibility = SceneStatusText.Text == "" ? Visibility.Collapsed : Visibility.Visible;
        }

        private bool ShowDisplayChoices(IReadOnlyDictionary<string, System.Drawing.Rectangle> connected) =>
            connected.Count > 1 || Setting.TargetDisplays.Any(id => !connected.ContainsKey(id));

        private void RefreshDisplays(IReadOnlyDictionary<string, System.Drawing.Rectangle> connected)
        {
            DisplayRow.Visibility = ShowDisplayChoices(connected) ? Visibility.Visible : Visibility.Collapsed;
            if (DisplayRow.Visibility == Visibility.Collapsed) return;

            var selected = Setting.TargetDisplays;
            bool all = selected.Length == 0;
            DisplayAllButton.IsEnabled = !all;
            DisplayHint.Text = L(!all && !selected.Any(connected.ContainsKey) ? "statusDisplaysMissing" : "displayHint");
            int i = 0;
            foreach (var id in connected.Keys.Union(selected, StringComparer.OrdinalIgnoreCase))
            {
                if (i == DisplayChoices.Children.Count)
                {
                    var option = new CheckBox { Style = (Style)FindResource("DisplayOption") };
                    option.Click += DisplayOption_Click;
                    DisplayChoices.Children.Add(option);
                }
                var check = (CheckBox)DisplayChoices.Children[i++];
                const string prefix = @"\\.\DISPLAY";
                var label = id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                    ? string.Format(L("displayName"), id[prefix.Length..]) : id;
                var detail = connected.TryGetValue(id, out var bounds)
                    ? $"{bounds.Width} × {bounds.Height}" : L("displayMissing");
                check.Tag = id;
                check.Content = $"{label}  ·  {detail}";
                AutomationProperties.SetName(check, (string)check.Content);
                AutomationProperties.SetHelpText(check, DisplayHint.Text);
                check.IsChecked = all || selected.Contains(id, StringComparer.OrdinalIgnoreCase);
            }
            if (i < DisplayChoices.Children.Count)
                DisplayChoices.Children.RemoveRange(i, DisplayChoices.Children.Count - i);
        }

        private void DisplayAll_Click(object sender, RoutedEventArgs e) => Setting.TargetDisplays = Array.Empty<string>();

        private void DisplayOption_Click(object sender, RoutedEventArgs e)
        {
            var next = DisplayChoices.Children.Cast<CheckBox>().Where(c => c.IsChecked == true)
                .Select(c => (string)c.Tag).ToArray();
            if (next.Length == 0)
            {
                ((CheckBox)sender).IsChecked = true;
                ShowInlineNotice(NoticeSeverity.Info, L("displayRequired"));
                return;
            }
            Setting.TargetDisplays = next;
        }

        private void InitializeShortcuts()
        {
            ToggleChoice.Initialize(Command.Toggle, AppSetting.DefaultToggleShortcut, SetShortcut);
            PresentChoice.Initialize(Command.Present, AppSetting.DefaultPresentationShortcut, SetShortcut);
            FocusChoice.Initialize(Command.Focus, AppSetting.DefaultFocusShortcut, SetShortcut);
            foreach (var editor in new[] { ToggleChoice, PresentChoice, FocusChoice })
                editor.RecordingChanged += _runtime.SetRecordingShortcut;
            PreviewMouseDown += (_, _) =>
            {
                if (ActiveRecorder is { IsMouseOver: false } editor) editor.Cancel();
            };
            Deactivated += (_, _) => ActiveRecorder?.Cancel();
        }

        private ShortcutEditor ActiveRecorder => ToggleChoice.Recording ? ToggleChoice
            : PresentChoice.Recording ? PresentChoice : FocusChoice.Recording ? FocusChoice : null;

        private void SetShortcut(ShortcutEditor editor, string value)
        {
            var command = editor.ActionKey;
            if (value != null)
            {
                if (SceneShortcuts.Duplicate(Setting, command, value))
                {
                    editor.ShowIssue("keyDuplicate", value);
                    return;
                }
                switch (command)
                {
                    case Command.Toggle: Setting.ToggleShortcut = value; break;
                    case Command.Present: Setting.PresentationShortcut = value; break;
                    case Command.Focus: Setting.FocusShortcut = value; break;
                }
            }
            _runtime.RetryShortcut(command);
            RefreshScenes();
        }

        private sealed record FocusColorOption(string Mode, string Display, Brush Swatch);

        private string EffectiveFocusHex(string mode)
        {
            if (mode == "Custom" && Setting.FocusColor == "") mode = Setting.FocusColorMode;
            var appearance = PresentationMode ? Setting.PresentationProfile?.Appearance : null;
            var color = Setting.ResolveFocusColor(appearance ?? Setting.ActiveAppearance, mode);
            return string.IsNullOrEmpty(color) ? ((SolidColorBrush)FindResource("Accent")).Color.ToString() : color;
        }

        private FocusColorOption FocusOption(string mode)
        {
            var label = mode switch
            {
                "Silver" => "focusSilver",
                "XButton1" => "trailModeX1",
                "XButton2" => "trailModeX2",
                _ => "trailMode" + mode
            };
            return new(mode, L(label), EffectColorMaterial.CreateBrush(EffectiveFocusHex(mode), true));
        }

        private void FocusColorChoice_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_updatingScenes || FocusColorChoice.SelectedItem is not FocusColorOption option) return;
            if (option.Mode == "Custom" && Setting.FocusColor == "")
            {
                FocusColor_Click(sender, e);
                RefreshScenes(); // Restore the previous source if the picker was cancelled.
                return;
            }
            Setting.FocusColorMode = option.Mode;
        }

        private void FocusColor_Click(object sender, RoutedEventArgs e)
        {
            var setting = Setting;
            var dialog = new UI.ColorPickerDialog(EffectiveFocusHex(setting.FocusColorMode)) { Owner = this };
            if (dialog.ShowDialog() == true && ReferenceEquals(Setting, setting)
                && SettingsStore.IsValidColor(dialog.SelectedColorHex))
            {
                setting.FocusColor = dialog.SelectedColorHex;
                setting.FocusColorMode = "Custom";
            }
        }

        private void FocusTry_Click(object sender, RoutedEventArgs e)
        {
            string status = _runtime.SceneStatus;
            if (status is "statusMuted" or "statusOff" or "statusDisplay" or "statusDisplaysMissing" or "statusFull" or "statusApp" or "statusHook")
                ShowInlineNotice(NoticeSeverity.Info, L(status));
            else _runtime.Effects?.Focus();
        }

        private void TimedMute_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: "10" }) _runtime.MuteFor(10);
            else if (sender is Button { Tag: "30" }) _runtime.MuteFor(30);
            else _runtime.ResumeEffects();
        }

        private sealed record MuteTarget(string Label, int Id, long Started);

        private void MuteProcessChoice_Opened(object sender, EventArgs e)
        {
            using var current = Process.GetCurrentProcess();
            int session = current.SessionId;
            var targets = new List<MuteTarget>();
            foreach (var process in Process.GetProcesses())
            {
                using (process)
                {
                    try
                    {
                        if (process.Id == Environment.ProcessId || process.SessionId != session
                            || process.MainWindowHandle == IntPtr.Zero) continue;
                        targets.Add(new($"{process.ProcessName}.exe · {process.Id}", process.Id,
                            process.StartTime.ToUniversalTime().Ticks));
                    }
                    catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
                    {
                        // A process may close or deny access during enumeration.
                    }
                }
            }
            var previous = MuteProcessChoice.SelectedItem;
            MuteProcessChoice.ItemsSource = targets.OrderBy(p => p.Label).ToArray();
            MuteProcessChoice.SelectedItem = previous;
        }

        private void MuteUntilExit_Click(object sender, RoutedEventArgs e)
        {
            if (MuteProcessChoice.SelectedItem is not MuteTarget target)
                ShowInlineNotice(NoticeSeverity.Info, L("mutePick"));
            else if (!_runtime.MuteUntilExit(target.Id, target.Started))
                ShowInlineNotice(NoticeSeverity.Warning, L("muteExitFailed"));
        }

        private void SavePresentation_Click(object sender, RoutedEventArgs e) =>
            SavePresentation(VisualProfile.Capture(Editing, Setting.EnableGlow));

        private void ResetPresentation_Click(object sender, RoutedEventArgs e) => SavePresentation(null);

        private void SavePresentation(VisualProfile profile)
        {
            var previous = Setting.PresentationProfile;
            Setting.PresentationProfile = profile;
            if (!_runtime.SaveSettings()) Setting.PresentationProfile = previous;
            else ShowInlineNotice(NoticeSeverity.Success, L(profile == null ? "presentDefault" : "sceneSaved"),
                L("undoButton"), () => Setting.PresentationProfile = previous);
        }

        private void AppSceneName_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            SaveAppScene_Click(sender, e);
        }

        private void SaveAppScene_Click(object sender, RoutedEventArgs e)
        {
            string exe = AppSceneName.Text.Trim();
            if (!exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) exe += ".exe";
            if (exe.Length > 255 || exe.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
                || string.IsNullOrWhiteSpace(Path.GetFileNameWithoutExtension(exe))
                || exe.Equals(OwnProcessExe, StringComparison.OrdinalIgnoreCase))
            {
                ShowInlineNotice(NoticeSeverity.Warning, L("sceneAppEmpty"));
                return;
            }
            if (ChangeAppScene(exe, VisualProfile.Capture(Editing, Setting.EnableGlow))) AppSceneName.Clear();
        }

        private void RemoveAppScene_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement { DataContext: string exe }) ChangeAppScene(exe, null);
        }

        private bool ChangeAppScene(string exe, VisualProfile profile)
        {
            var previous = Setting.AppProfiles;
            var next = new Dictionary<string, VisualProfile>(previous, StringComparer.OrdinalIgnoreCase);
            if (profile != null) next[exe] = profile;
            else next.Remove(exe);
            Setting.AppProfiles = next;
            if (!_runtime.SaveSettings())
            {
                Setting.AppProfiles = previous;
                return false;
            }
            ShowInlineNotice(NoticeSeverity.Success, profile != null ? L("sceneAppSaved") : L("sceneRemove") + " · " + exe,
                L("undoButton"), () => Setting.AppProfiles = previous);
            return true;
        }

        private void ExportVisual_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Title = L("visualExport"), Filter = L("configFileFilter"),
                FileName = "ClickShow-look.json", DefaultExt = ".json"
            };
            if (dialog.ShowDialog(this) != true) return;
            try
            {
                File.WriteAllText(dialog.FileName, VisualProfile.Capture(Editing, Setting.EnableGlow).Export());
                ShowInlineNotice(NoticeSeverity.Success, L("exportDone") + dialog.FileName);
            }
            catch (Exception ex) { ShowInlineNotice(NoticeSeverity.Error, L("exportFail") + ex.Message); }
        }

        private void ImportVisual_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Title = L("visualImport"), Filter = L("configImportFilter") };
            if (dialog.ShowDialog(this) != true) return;
            try
            {
                using var file = File.OpenRead(dialog.FileName);
                if (file.Length > 65536) throw new InvalidDataException();
                using var reader = new StreamReader(file);
                var profile = VisualProfile.Import(reader.ReadToEnd());
                bool dark = _editingKey == "Dark";
                var previous = Setting.Clone();
                var next = Setting.Clone();
                if (dark) next.Dark = profile.Appearance;
                else next.Light = profile.Appearance;
                next.EnableGlow = profile.EnableGlow;
                ReplaceSetting(next);
                (dark ? EditDarkRadio : EditLightRadio).IsChecked = true;
                ShowInlineNotice(NoticeSeverity.Success, L("visualDone"), L("undoButton"),
                    () => RestoreSnapshot(previous), TimeSpan.FromSeconds(10));
            }
            catch (Exception ex) { ShowInlineNotice(NoticeSeverity.Error, L("importFail") + ex.Message); }
        }
    }
}
