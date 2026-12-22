using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ClickShow.Entities;
using ClickShow.Settings;
using ClickShow.Utility;
using Hardcodet.Wpf.TaskbarNotification;

namespace ClickShow
{
    public partial class MainWindow
    {
        private bool AddProcess(string name)
        {
            name = (name ?? "").Trim().ToLowerInvariant();
            if (name.Length == 0)
            {
                ShowProcessMessage(L("processEmptyInput"));
                return false;
            }
            if (!name.EndsWith(".exe"))
            {
                name += ".exe";
            }
            if (name.Length > 255 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
                || string.IsNullOrWhiteSpace(Path.GetFileNameWithoutExtension(name)))
            {
                ShowProcessMessage(L("processInvalid"));
                return false;
            }
            if (Setting.SilentProcesses.Exists(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)))
            {
                ShowProcessMessage(L("processDuplicate"));
                return false;
            }
            Setting.SilentProcesses.Add(name);
            if (!_runtime.SaveSettings())
            {
                Setting.SilentProcesses.Remove(name);
                return false;
            }
            _runtime.ApplySettings();
            ProcessList.Add(new ProcessEntry(name, ProcessIconResolver.Resolve(name)));
            if (ProcessMessage != null)
            {
                ProcessMessage.Visibility = Visibility.Collapsed;
            }
            return true;
        }

        private void AddProcess_Click(object sender, RoutedEventArgs e)
        {
            if (AddProcess(AddProcessBox.Text))
            {
                AddProcessBox.Text = "";
            }
        }

        private void AddProcessBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && AddProcess(AddProcessBox.Text))
            {
                AddProcessBox.Text = "";
            }
        }

        private void AddProcessBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (ProcessMessage != null)
            {
                ProcessMessage.Visibility = Visibility.Collapsed;
            }
        }

        private void ShowProcessMessage(string message)
        {
            if (ProcessMessage != null)
            {
                ProcessMessage.Text = message;
                ProcessMessage.Visibility = Visibility.Visible;
            }
        }

        private void BrowseProcess_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Filter = L("exeFileFilter")
            };
            if (dlg.ShowDialog(this) == true)
            {
                var name = Path.GetFileName(dlg.FileName);
                ProcessIconResolver.RememberPath(name, dlg.FileName);
                AddProcess(name);
            }
        }

        private void CaptureForeground_Click(object sender, RoutedEventArgs e)
        {
            if (_runtime.CaptureArmed)
            {
                DisarmCapture();
                return;
            }

            _runtime.CaptureArmed = true;
            CaptureHint.Visibility = Visibility.Visible;
            CaptureButton.SetResourceReference(ContentProperty, "captureCancel");
            CaptureButton.SetResourceReference(Control.BackgroundProperty, "AccentSoft");
            CaptureButton.SetResourceReference(Control.BorderBrushProperty, "Accent");
            CaptureButton.SetResourceReference(Control.ForegroundProperty, "Accent");
            CaptureButton.FontWeight = FontWeights.SemiBold;

            _captureOverlay = new CaptureOverlay();
            _captureOverlay.Captured += OnCaptureOverlayCaptured;
            _captureOverlay.Cancelled += DisarmCapture;
            _captureOverlay.Show();
        }

        private void DisarmCapture()
        {
            _runtime.CaptureArmed = false;
            if (_captureOverlay != null)
            {
                _captureOverlay.Close();
                _captureOverlay = null;
            }
            CaptureHint.Visibility = Visibility.Collapsed;
            CaptureButton.SetResourceReference(ContentProperty, "captureStart");
            CaptureButton.ClearValue(Control.BackgroundProperty);
            CaptureButton.ClearValue(Control.BorderBrushProperty);
            CaptureButton.ClearValue(Control.ForegroundProperty);
            CaptureButton.ClearValue(Control.FontWeightProperty);
        }

        private void OnCaptureOverlayCaptured(System.Windows.Point screenPoint)
        {
            if (_captureOverlay != null)
            {
                _captureOverlay.Close();
                _captureOverlay = null;
            }
            DisarmCapture();
            var exe = SilenceChecker.GetProcessExeAtPoint((int)screenPoint.X, (int)screenPoint.Y);
            if (string.IsNullOrEmpty(exe) || exe == OwnProcessExe)
            {
                _runtime.ShowBalloon(L("captureNone"), BalloonIcon.Info);
                return;
            }
            AddProcess(exe);
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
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
                var index = Setting.SilentProcesses.IndexOf(entry.Name);
                if (index < 0) return;
                Setting.SilentProcesses.RemoveAt(index);
                if (!_runtime.SaveSettings())
                {
                    Setting.SilentProcesses.Insert(index, entry.Name);
                    return;
                }
                _runtime.ApplySettings();
                ProcessList.Remove(entry);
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
                    _runtime.ShowBalloon(L("exportDone") + dlg.FileName, BalloonIcon.Info);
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
                var setting = SettingsStore.ImportFrom(dlg.FileName);
                ReplaceSetting(setting);
                _runtime.ShowBalloon(L("importDone"), BalloonIcon.Info);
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
            try { ReplaceSetting(new AppSetting()); }
            catch (Exception ex) { MessageBox.Show(this, L("saveError") + ex.Message); }
        }
    }
}
