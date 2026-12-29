using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using ClickShow.Utility;

namespace ClickShow
{
    public sealed partial class ClickShowRuntime
    {
        public sealed class UpdateProgressInfo
        {
            public int Percent { get; init; }
            public string Text { get; init; }
        }

        public sealed class WhatsNewEventArgs : EventArgs
        {
            public WhatsNewEventArgs(Version version, string releasePage, UpdateHighlights highlights)
            {
                Version = version;
                ReleasePage = releasePage;
                Highlights = highlights;
            }

            public Version Version { get; }
            public string ReleasePage { get; }
            public UpdateHighlights Highlights { get; }
        }

        private const string UpdateManifestUrl =
            "https://raw.githubusercontent.com/zhonglixun/ClickShowPlusPlus/main/docs/latest.json";
        private static readonly HttpClient UpdateHttpClient = new HttpClient
        {
            Timeout = TimeSpan.FromMinutes(10)
        };
        private readonly SemaphoreSlim _updateCheckGate = new SemaphoreSlim(1, 1);
        private CancellationTokenSource _updateDownloadCancellation;
        private UpdatePackageInfo _update;
        private UpdateNoticeState _updateNotice;
        private bool _updateNoticeRegistered;

        public Version AvailableUpdateVersion => _update?.Version;
        public bool UpdateCheckCompleted { get; private set; }
        public string AvailableUpdateTag => _update?.Tag;
        public string AvailableReleasePage => _update?.ReleasePage;
        public string AvailableAssetUrl => _update?.HasAsset == true ? _update.AssetUrl : null;

        public event EventHandler UpdateAvailabilityChanged;

        public event EventHandler<WhatsNewEventArgs> WhatsNewAvailable;

        private static Version CurrentVersion() =>
            System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;

        private void RegisterRunningVersion()
        {
            if (_updateNoticeRegistered)
            {
                return;
            }

            _updateNotice = UpdateNoticeStore.Load();
            UpdateNoticePolicy.RegisterRun(_updateNotice, CurrentVersion());
            _updateNoticeRegistered = true;
            SaveUpdateNoticeState();
        }

        private void SaveUpdateNoticeState()
        {
            try
            {
                UpdateNoticeStore.Save(_updateNotice);
            }
            catch (Exception ex)
            {
                AppLog.Warn(LogEvent.UpdateNoticeWrite, ex);
            }
        }

        private void OfferWhatsNew(UpdatePackageInfo package, Version current)
        {
            if (_disposed || package?.WhatsNew?.HasAny != true
                || !UpdateNoticePolicy.IsSameVersion(package.Version, current))
            {
                return;
            }

            RegisterRunningVersion();
            if (!UpdateNoticePolicy.ShouldShow(_updateNotice, current, package.WhatsNew.HasAny))
            {
                return;
            }

            WhatsNewAvailable?.Invoke(
                this,
                new WhatsNewEventArgs(current, package.ReleasePage, package.WhatsNew));
        }

        public void MarkWhatsNewShown(Version version)
        {
            if (version == null)
            {
                return;
            }
            RegisterRunningVersion();
            UpdateNoticePolicy.MarkShown(_updateNotice, version);
            SaveUpdateNoticeState();
        }

        private async Task CheckUpdateAvailabilityLaterAsync()
        {
            try
            {
                if (_disposed) return;
                await Task.Delay(TimeSpan.FromSeconds(10));
                if (_disposed) return;
                await CheckUpdateAvailabilityAsync();
            }
            catch (Exception ex)
            {
                AppLog.Warn(LogEvent.UpdateBackground, ex);
            }
        }

        public async Task CheckUpdateAvailabilityAsync(
            CancellationToken cancellationToken = default)
        {
            await _updateCheckGate.WaitAsync(cancellationToken);
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(15));
                using var response = await UpdateHttpClient.GetAsync(
                    UpdateManifestUrl,
                    HttpCompletionOption.ResponseContentRead,
                    timeout.Token);
                response.EnsureSuccessStatusCode();
                var json = await response.Content.ReadAsStringAsync(timeout.Token);
                var isLite = UpdateManifest.IsLiteBuild();
                var package = UpdateManifest.Parse(json, isLite);
                var current = CurrentVersion();
                AppLog.Info(new(LogEvent.UpdateCheck) { Latest = package.Version });

                if (_disposed) return;
                _update = package.Version > current ? package : null;
                UpdateCheckCompleted = true;
                RefreshTrayMenuState();
                if (_update != null && Setting != null &&
                    !string.Equals(Setting.LastNotifiedVersion, package.Tag, StringComparison.OrdinalIgnoreCase))
                {
                    RaiseNotice(new AppNotice
                    {
                        Severity = NoticeSeverity.Info,
                        Presented = () =>
                        {
                            // A queued, suppressed or discarded card is not a notification.
                            if (_disposed || _update?.Tag != package.Tag || Setting == null) return;
                            Setting.LastNotifiedVersion = package.Tag;
                            SaveSettings();
                        },
                        Title = L("noticeTitleUpdate"),
                        Body = string.Format(L("noticeUpdateBody"), package.Tag),
                        ActionLabel = L("noticeActionViewUpdate"),
                        Action = () => ShowUpdateSettingsRequested?.Invoke(this, EventArgs.Empty),
                        DedupeKey = "update:" + package.Tag
                    });
                }
                OfferWhatsNew(package, current);
                UpdateAvailabilityChanged?.Invoke(this, EventArgs.Empty);
            }
            finally
            {
                _updateCheckGate.Release();
            }
        }

        public async Task DownloadAndInstallUpdateAsync(
            IProgress<UpdateProgressInfo> progress)
        {
            var package = _update;
            if (package?.HasAsset != true)
                throw new InvalidDataException("No verified update is available.");

            var target = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + "-" + package.AssetName);
            _updateDownloadCancellation?.Cancel();
            _updateDownloadCancellation?.Dispose();
            _updateDownloadCancellation = new CancellationTokenSource(TimeSpan.FromMinutes(10));
            var cancellationToken = _updateDownloadCancellation.Token;
            try
            {
                using var response = await UpdateDownload.OpenAsync(package, cancellationToken);
                var total = package.AssetSize;
                await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
                await using var destination = new FileStream(
                    target,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    81920,
                    FileOptions.Asynchronous | FileOptions.WriteThrough);
                await UpdateDownload.CopyAsync(source, destination, total, (received, percent) =>
                    progress?.Report(new UpdateProgressInfo
                    {
                        Percent = percent,
                        Text = $"{percent}% · {received / 1048576.0:0.0}/{total / 1048576.0:0.0} MB"
                    }), cancellationToken);
                await destination.FlushAsync(cancellationToken);
                destination.Flush(flushToDisk: true);
                destination.Close();

                using var verifiedFile = File.OpenRead(target);
                await UpdateDownload.VerifyAsync(package, verifiedFile, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
                await System.Windows.Application.Current.Dispatcher.InvokeAsync(
                    () => System.Windows.Application.Current.Shutdown());
            }
            catch
            {
                try
                {
                    if (File.Exists(target))
                    {
                        File.Delete(target);
                    }
                }
                catch (Exception cleanupError)
                {
                    AppLog.Warn(LogEvent.UpdateCleanup, cleanupError);
                }
                throw;
            }
        }
    }
}
