using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using ClickShow.Entities;
using ClickShow.Settings;
using ClickShow.Utility;
using Hardcodet.Wpf.TaskbarNotification;

namespace ClickShow
{
    public partial class MainWindow
    {
        private bool AddProcess(string name, bool whitelist = false)
        {
            var processes = whitelist ? Setting.SilentWhitelist : Setting.SilentProcesses;
            var view = whitelist ? WhitelistList : ProcessList;
            var message = whitelist ? WhitelistMessage : ProcessMessage;
            name = (name ?? "").Trim().ToLowerInvariant();
            if (name.Length == 0)
            {
                ShowProcessMessage(message, L("processEmptyInput"));
                return false;
            }
            if (!name.EndsWith(".exe"))
            {
                name += ".exe";
            }
            if (name.Length > 255 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
                || string.IsNullOrWhiteSpace(Path.GetFileNameWithoutExtension(name)))
            {
                ShowProcessMessage(message, L("processInvalid"));
                return false;
            }
            if (processes.Exists(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)))
            {
                ShowProcessMessage(message, L("processDuplicate"));
                return false;
            }
            processes.Add(name);
            if (!_runtime.SaveSettings())
            {
                processes.Remove(name);
                return false;
            }
            _runtime.ApplySettings();
            view.Add(new ProcessEntry(name, ProcessIconResolver.Resolve(name)));
            if (message != null)
            {
                message.Visibility = Visibility.Collapsed;
            }
            return true;
        }

        private void AddProcess_Click(object sender, RoutedEventArgs e)
        {
            if (AddProcess(AddProcessBox.Text, false))
            {
                AddProcessBox.Text = "";
            }
        }

        private void AddWhitelist_Click(object sender, RoutedEventArgs e)
        {
            if (AddProcess(AddWhitelistBox.Text, true))
            {
                AddWhitelistBox.Text = "";
            }
        }

        private void AddProcessBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && AddProcess(AddProcessBox.Text, false))
            {
                AddProcessBox.Text = "";
            }
        }

        private void AddWhitelistBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && AddProcess(AddWhitelistBox.Text, true))
            {
                AddWhitelistBox.Text = "";
            }
        }

        private void AddProcessBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (ProcessMessage != null)
            {
                ProcessMessage.Visibility = Visibility.Collapsed;
            }
        }

        private void AddWhitelistBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (WhitelistMessage != null)
            {
                WhitelistMessage.Visibility = Visibility.Collapsed;
            }
        }

        private static void ShowProcessMessage(TextBlock target, string message)
        {
            if (target != null)
            {
                target.Text = message;
                target.Visibility = Visibility.Visible;
            }
        }

        private void BrowseProcess_Click(object sender, RoutedEventArgs e)
        {
            BrowseProcess(false);
        }

        private void BrowseWhitelist_Click(object sender, RoutedEventArgs e)
        {
            BrowseProcess(true);
        }

        private void BrowseProcess(bool whitelist)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Filter = L("exeFileFilter")
            };
            if (dlg.ShowDialog(this) == true)
            {
                var name = Path.GetFileName(dlg.FileName);
                ProcessIconResolver.RememberPath(name, dlg.FileName);
                AddProcess(name, whitelist);
            }
        }

        private void CaptureForeground_Click(object sender, RoutedEventArgs e)
        {
            BeginCapture(false);
        }

        private void CaptureWhitelist_Click(object sender, RoutedEventArgs e)
        {
            BeginCapture(true);
        }

        private void BeginCapture(bool whitelist)
        {
            if (_runtime.CaptureArmed)
            {
                DisarmCapture();
                return;
            }

            _captureWhitelist = whitelist;
            _runtime.CaptureArmed = true;
            var hint = whitelist ? WhitelistCaptureHint : CaptureHint;
            var button = whitelist ? WhitelistCaptureButton : CaptureButton;
            if (hint != null) hint.Visibility = Visibility.Visible;
            SetCaptureButtonState(button, true);

            _captureOverlay = new CaptureOverlay();
            _captureOverlay.Captured += OnCaptureOverlayCaptured;
            _captureOverlay.Cancelled += DisarmCapture;
            _captureOverlay.Show();
        }

        private static void SetCaptureButtonState(Button button, bool capturing)
        {
            if (button == null)
            {
                return;
            }
            if (capturing)
            {
                button.SetResourceReference(ContentProperty, "captureCancel");
                button.SetResourceReference(Control.BackgroundProperty, "AccentSoft");
                button.SetResourceReference(Control.BorderBrushProperty, "AccentControl");
                button.SetResourceReference(Control.ForegroundProperty, "AccentInk");
                button.FontWeight = FontWeights.SemiBold;
            }
            else
            {
                button.SetResourceReference(ContentProperty, "captureStart");
                button.ClearValue(Control.BackgroundProperty);
                button.ClearValue(Control.BorderBrushProperty);
                button.ClearValue(Control.ForegroundProperty);
                button.ClearValue(Control.FontWeightProperty);
            }
        }

        private void DisarmCapture()
        {
            _runtime.CaptureArmed = false;
            if (_captureOverlay != null)
            {
                _captureOverlay.Close();
                _captureOverlay = null;
            }
            if (CaptureHint != null) CaptureHint.Visibility = Visibility.Collapsed;
            if (WhitelistCaptureHint != null) WhitelistCaptureHint.Visibility = Visibility.Collapsed;
            SetCaptureButtonState(CaptureButton, false);
            SetCaptureButtonState(WhitelistCaptureButton, false);
            _captureWhitelist = false;
        }

        private void OnCaptureOverlayCaptured(System.Windows.Point screenPoint)
        {
            var whitelist = _captureWhitelist;
            if (_captureOverlay != null)
            {
                _captureOverlay.Close();
                _captureOverlay = null;
            }
            DisarmCapture();
            var exe = SilenceChecker.GetProcessExeAtPoint((int)screenPoint.X, (int)screenPoint.Y);
            if (string.IsNullOrEmpty(exe) || exe == OwnProcessExe)
            {
                ShowInlineNotice(NoticeSeverity.Info, L("captureNone"));
                return;
            }
            AddProcess(exe, whitelist);
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (ActiveRecorder != null) return;
            // Use the key before the IME turns it into localized punctuation.
            var key = e.Key == Key.ImeProcessed ? e.ImeProcessedKey : e.Key;
            var modifiers = Keyboard.Modifiers;
            if ((key == Key.F && modifiers == ModifierKeys.Control)
                || (key is Key.OemQuestion or Key.Divide && modifiers == ModifierKeys.None
                    && Keyboard.FocusedElement is not (TextBoxBase or PasswordBox or ComboBox)))
            {
                e.Handled = TryFocusSearch();
                return;
            }
            if (e.Key == Key.Escape && _runtime.CaptureArmed)
            {
                DisarmCapture();
                e.Handled = true;
            }
        }

        private void ChipRemove_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is ProcessEntry entry)
            {
                var whitelist = sender is FrameworkElement element
                    && string.Equals(element.Tag as string, "Whitelist", StringComparison.OrdinalIgnoreCase);
                var processes = whitelist ? Setting.SilentWhitelist : Setting.SilentProcesses;
                var view = whitelist ? WhitelistList : ProcessList;
                var index = processes.IndexOf(entry.Name);
                if (index < 0) return;
                processes.RemoveAt(index);
                if (!_runtime.SaveSettings())
                {
                    processes.Insert(index, entry.Name);
                    return;
                }
                _runtime.ApplySettings();
                view.Remove(entry);
            }
        }

        private void Export_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Filter = L("configFileFilter"),
                DefaultExt = ".json",
                AddExtension = true,
                FileName = "ClickShow-settings-" + DateTime.Now
                    .ToString("s")
                    .Replace("T", "-")
                    .Replace(":", "-") + ".json"
            };
            if (dlg.ShowDialog(this) == true)
            {
                try
                {
                    SettingsStore.Validate(Setting);
                    File.WriteAllText(dlg.FileName, MyJsonConverter.Serialize(Setting));
                    ShowInlineNotice(NoticeSeverity.Success, L("exportDone") + dlg.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(L("exportFail") + ex.Message);
                }
            }
        }

        private void Import_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Filter = L("configImportFilter") };
            if (dlg.ShowDialog(this) != true)
            {
                return;
            }
            try
            {
                var previous = Setting.Clone();
                var setting = SettingsStore.ImportFrom(dlg.FileName);
                ReplaceSetting(setting);
                ShowInlineNotice(
                    NoticeSeverity.Success,
                    L("importDone"),
                    L("undoButton"),
                    () => RestoreSnapshot(previous),
                    TimeSpan.FromSeconds(10));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, L(ex is IOException or UnauthorizedAccessException ? "saveError" : "importFail") + Environment.NewLine + ex.Message);
            }
        }

        private void ResetDefault_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(
                    L("resetConfirm"),
                    "ClickShow",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }
            try
            {
                var previous = Setting.Clone();
                ReplaceSetting(new AppSetting());
                ShowInlineNotice(
                    NoticeSeverity.Success,
                    L("resetDone"),
                    L("undoButton"),
                    () => RestoreSnapshot(previous),
                    TimeSpan.FromSeconds(10));
            }
            catch (Exception ex) { MessageBox.Show(this, L("saveError") + ex.Message); }
        }
    }
}
