using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using ClickShow.Utility;

namespace ClickShow
{
    public partial class MainWindow
    {
        private Version _updateAvailable;
        private bool _isDownloading;
        // idle / found / downloading / downloadFailed / verifyFailed / latest / checkFailed
        private string _updateStatus = "idle";
        private string _updateTag = "";
        private bool _checkingUpdate;

        private void SyncUpdateFromRuntime()
        {
            if (_runtime.AvailableUpdateVersion == null)
            {
                _updateAvailable = null;
                _updateStatus = _runtime.UpdateCheckCompleted ? "latest" : "idle";
                ApplyUpdateTexts();
                return;
            }

            _updateAvailable = _runtime.AvailableUpdateVersion;
            _updateTag = _runtime.AvailableUpdateTag;
            _updateStatus = "found";
            ApplyUpdateTexts();
        }

        private async void CheckUpdate_Click(object sender, RoutedEventArgs e)
        {
            if (_checkingUpdate || _isDownloading)
            {
                return;
            }

            if (_runtime.AvailableUpdateVersion != null)
            {
                if (!string.IsNullOrEmpty(_runtime.AvailableAssetUrl))
                {
                    await DownloadUpdateFromRuntimeAsync();
                    return;
                }

                if (!string.IsNullOrEmpty(_runtime.AvailableReleasePage))
                {
                    Process.Start(new ProcessStartInfo(_runtime.AvailableReleasePage)
                    {
                        UseShellExecute = true
                    });
                    return;
                }
            }

            await CheckUpdateFromRuntimeAsync();
        }

        private async Task CheckUpdateFromRuntimeAsync()
        {
            BeginUpdateBusy();
            try
            {
                await _runtime.CheckUpdateAvailabilityAsync();
                SyncUpdateFromRuntime();
            }
            catch (Exception ex)
            {
                AppLog.Warn(LogEvent.UpdateManual, ex);
                _updateStatus = "checkFailed";
                ApplyUpdateTexts();
            }
            finally
            {
                EndUpdateBusy();
            }
        }

        private async Task DownloadUpdateFromRuntimeAsync()
        {
            if (_isDownloading)
            {
                return;
            }

            _isDownloading = true;
            _updateStatus = "downloading";
            ApplyUpdateTexts();
            UpdateButton.IsEnabled = false;
            UpdateProgressRow.Visibility = Visibility.Visible;
            UpdateProgress.Value = 0;
            UpdateProgressText.Text = "0%";

            var progress = new Progress<ClickShowRuntime.UpdateProgressInfo>(info =>
            {
                UpdateProgress.Value = info.Percent;
                UpdateProgressText.Text = info.Text;
            });
            try
            {
                await _runtime.DownloadAndInstallUpdateAsync(progress);
            }
            catch (Exception ex)
            {
                _updateStatus = ex is InvalidDataException
                    ? "verifyFailed"
                    : "downloadFailed";
                ApplyUpdateTexts();
                UpdateButton.IsEnabled = true;
                UpdateProgressRow.Visibility = Visibility.Collapsed;
                AppLog.Warn(LogEvent.UpdateDownload, ex);
            }
            finally
            {
                _isDownloading = false;
            }
        }

        private void BeginUpdateBusy()
        {
            _checkingUpdate = true;
            UpdateButton.IsEnabled = false;
            UpdateSpinner.Visibility = Visibility.Visible;
            var spinner = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(0.9))
            {
                RepeatBehavior = RepeatBehavior.Forever
            };
            SpinnerRotate.BeginAnimation(RotateTransform.AngleProperty, spinner);
        }

        private void EndUpdateBusy()
        {
            _checkingUpdate = false;
            UpdateButton.IsEnabled = true;
            SpinnerRotate.BeginAnimation(RotateTransform.AngleProperty, null);
            UpdateSpinner.Visibility = Visibility.Collapsed;
        }

        /// <summary>按当前语言重刷更新卡片文字，切换界面语言时立即生效。</summary>
        private void ApplyUpdateTexts()
        {
            var current = Assembly.GetExecutingAssembly().GetName().Version;
            switch (_updateStatus)
            {
                case "found":
                case "downloading":
                case "downloadFailed":
                case "verifyFailed":
                    UpdateTitle.Text = string.Format(L("updateFound"), _updateTag);
                    UpdateSub.Text = _updateStatus == "downloading" ? L("updateDownloading")
                        : _updateStatus == "downloadFailed" ? L("updateFailed")
                        : _updateStatus == "verifyFailed" ? L("updateVerifyFailed")
                        : L("updateAvailable");
                    UpdateButton.Content = L("updateDownload");
                    break;
                case "latest":
                    UpdateTitle.Text = L("updateLatest");
                    UpdateSub.Text = "";
                    UpdateButton.Content = L("updateCheck");
                    break;
                case "checkFailed":
                    UpdateTitle.Text = L("updateCheck");
                    UpdateSub.Text = L("checkFailed");
                    UpdateButton.Content = L("updateCheck");
                    break;
                default:
                    UpdateTitle.Text = "ClickShow++ " + current.ToString(3);
                    UpdateSub.Text = L("updateCheck");
                    UpdateButton.Content = L("updateCheck");
                    break;
            }
            UpdateSub.Visibility = string.IsNullOrWhiteSpace(UpdateSub.Text)
                ? Visibility.Collapsed
                : Visibility.Visible;
            var highlight = _updateStatus == "found" || _updateStatus == "downloading"
                || _updateStatus == "downloadFailed" || _updateStatus == "verifyFailed";
            UpdateButton.Style = (Style)FindResource(highlight ? "PrimaryButton" : "GhostButton");
            if (UpdateNavDot != null)
            {
                UpdateNavDot.Visibility = _updateAvailable == null
                    ? Visibility.Collapsed
                    : Visibility.Visible;
            }
        }

        public void ShowUpdateSettings()
        {
            ShowSettingsWindow();
            if (NavGeneral != null)
            {
                NavGeneral.IsChecked = true;
            }

            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
            {
                UpdateCard?.BringIntoView();
                UpdateButton?.Focus();
            }));
        }
    }
}
