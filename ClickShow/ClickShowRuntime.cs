using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Windows.Forms;
using ClickShow.Settings;
using ClickShow.Utility;
using Hardcodet.Wpf.TaskbarNotification;
using Microsoft.Win32;
using MouseEventArgs = System.Windows.Forms.MouseEventArgs;
using Point = System.Drawing.Point;

namespace ClickShow
{
    /// <summary>
    /// Headless application runtime. It owns the settings object, global input
    /// hook and desktop effects, and deliberately has no dependency on a
    /// settings window instance.
    /// </summary>
    public sealed class ClickShowRuntime : IDisposable
    {
        public sealed class UpdateProgressInfo
        {
            public int Percent { get; init; }
            public string Text { get; init; }
        }


        private readonly Dispatcher _ui = Dispatcher.CurrentDispatcher;
        private EffectRenderer _effects;
        private MessageThread _input;
        private volatile bool _menuOpen, _captureArmed;
        private bool _dirty;
        private readonly DispatcherTimer _saveDelay = new(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(150)
        };

        public ClickShowRuntime()
        {
            _saveDelay.Tick += (_, _) => SaveSettings();
        }

        private AppSetting _setting;
        private MouseHook.MouseHook _mouseHook;
        private TaskbarIcon _taskbarIcon;
        private ContextMenu _trayMenu;
        private MenuItem _openSettingsMenuItem;
        private MenuItem _pauseMenuItem;
        private MenuItem _hoverDotMenuItem;
        private MenuItem _exitMenuItem;
        private MenuItem _updateMenuItem;
        private Separator _updateMenuSeparator;
        private bool _trayPauseRipples;
        private bool _balloonOpensUpdateSettings;
        private const int MaxNotifyIconTextLength = 127;
        private const string UpdateManifestUrl =
            "https://raw.githubusercontent.com/zhonglixun/ClickShowPlusPlus/main/docs/latest.json";
        private static readonly HttpClient UpdateHttpClient = new HttpClient
        {
            Timeout = TimeSpan.FromMinutes(10)
        };
        private readonly SemaphoreSlim _updateCheckGate = new SemaphoreSlim(1, 1);
        private CancellationTokenSource _updateDownloadCancellation;
        private UpdatePackageInfo _update;
        private readonly RegistryKey _runKey = Registry.CurrentUser.OpenSubKey(
            "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run",
            true);
        private bool _autoStart;
        private bool _disposed;

        public AppSetting Setting => _setting;


        public bool CaptureArmed
        {
            get => _captureArmed;
            set
            {
                _captureArmed = value;
                if (value) _effects?.CancelInput();
            }
        }
        internal EffectRenderer Effects => _effects;

        public bool TrayPauseRipples
        {
            get => _trayPauseRipples;
            set
            {
                if (_trayPauseRipples == value)
                {
                    return;
                }
                _trayPauseRipples = value;
                _effects?.Configure(_setting, value);
                RipplePauseChanged?.Invoke(this, EventArgs.Empty);
                RefreshTrayTooltip();
            }
        }

        public bool HookStarted => _mouseHook?.IsStarted == true;

        public TaskbarIcon TaskbarIcon => _taskbarIcon;

        public Version AvailableUpdateVersion => _update?.Version;
        public bool UpdateCheckCompleted { get; private set; }
        public string AvailableUpdateTag => _update?.Tag;
        public string AvailableReleasePage => _update?.ReleasePage;
        public string AvailableAssetUrl => _update?.HasAsset == true ? _update.AssetUrl : null;

        public bool AutoStart
        {
            get => _autoStart;
            set
            {
                if (_autoStart == value)
                {
                    return;
                }
                _autoStart = value;
                SaveAutoStart();
                AutoStartChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public event EventHandler<AppSetting> SettingReplaced;

        public event EventHandler SettingsChanged;

        public event EventHandler AutoStartChanged;

        public event EventHandler RipplePauseChanged;

        public event EventHandler ShowSettingsRequested;

        public event EventHandler ShowUpdateSettingsRequested;

        public event EventHandler ExitRequested;

        public event EventHandler UpdateAvailabilityChanged;


        public AppSetting LoadSetting(out string notice)
        {
            var setting = SettingsStore.Load(out notice);
            if (string.IsNullOrEmpty(setting.Language))
            {
                setting.Language = Languages.Resolve(null);
            }

            ReplaceSetting(setting);
            return setting;
        }

        public void ReplaceSetting(AppSetting next)
        {
            if (next == null || ReferenceEquals(_setting, next))
            {
                return;
            }

            SettingsStore.Validate(next);
            _saveDelay.Stop();
            _dirty = false;
            UnhookSettingEvents(_setting);
            _setting = next;
            HookSettingEvents(next);
            SettingReplaced?.Invoke(this, next);
        }

        public bool SaveSettings()
        {
            _saveDelay.Stop();
            if (_setting == null) return true;
            try
            {
                SettingsStore.Save(_setting);
                _dirty = false;
                return true;
            }
            catch (Exception ex)
            {
                _dirty = true;
                AppLog.Error("Failed to save settings.", ex);
                ShowBalloon(L("saveError") + ex.Message, BalloonIcon.Error);
                return false;
            }
        }


        public void Start()
        {
            var started = Stopwatch.StartNew();
            string startupNotice = null;
            if (_setting == null)
            {
                LoadSetting(out startupNotice);
            }
            LoadAutoStartStatus();
            _effects = new EffectRenderer();
            SystemEvents.SessionSwitch += OnSessionSwitch;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            SystemEvents.DisplaySettingsChanging += OnDisplayChanging;
            ApplySettings();
            CreateTaskbarIcon();
            if (!string.IsNullOrEmpty(startupNotice))
            {
                ShowBalloon(startupNotice, BalloonIcon.Warning);
            }

            _input = new MessageThread("ClickShow input");
            _input.Invoke(() =>
            {
                _mouseHook = new MouseHook.MouseHook();
                _mouseHook.MouseDown += MouseHookOnMouseDown;
                _mouseHook.MouseMove += MouseHookOnMouseMove;
                _mouseHook.MouseUp += MouseHookOnMouseUp;
                _mouseHook.MouseWheel += MouseHookOnMouseWheel;
                _mouseHook.MouseHWheel += MouseHookOnMouseHWheel;
                _mouseHook.Start();
            });
            RefreshTrayTooltip();
            if (!_mouseHook.IsStarted)
            {
                ShowBalloon(L("hookFailed"), BalloonIcon.Error);
            }

            AppLog.Info(
                $"Input hook and effect runtime started in {started.ElapsedMilliseconds} ms "
                + $"(hook={HookStarted}, tray={_taskbarIcon != null}).");
        }

        public void ApplySettings()
        {
            if (_setting == null)
            {
                return;
            }

            try
            {
                _effects?.Configure(_setting, TrayPauseRipples);
                RefreshTrayTooltip();
                SettingsChanged?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                AppLog.Error("Failed to apply effect settings.", ex);
                ShowBalloon(ex.Message, BalloonIcon.Error);
            }
        }

        // Shell transitions can interrupt the input stream without a final mouse event.
        private void OnSessionSwitch(object sender, SessionSwitchEventArgs e) => _effects?.CancelInput();
        private void OnDisplayChanging(object sender, EventArgs e) => _effects?.CancelInput();
        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Suspend || e.Mode == PowerModes.Resume) _effects?.CancelInput();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            SystemEvents.DisplaySettingsChanging -= OnDisplayChanging;
            _updateDownloadCancellation?.Cancel();
            _updateDownloadCancellation?.Dispose();
            _updateDownloadCancellation = null;
            if (_dirty) SaveSettings();
            _saveDelay.Stop();
            if (_input != null)
            {
                _input.Invoke(() => _mouseHook?.Stop());
                _input.Dispose();
                _mouseHook = null;
            }
            _effects?.Dispose();
            _effects = null;
            _taskbarIcon?.Dispose();
            _taskbarIcon = null;
            _runKey?.Dispose();
            UnhookSettingEvents(_setting);
        }

        public void ShowBalloon(string message, BalloonIcon icon = BalloonIcon.Info)
        {
            if (_taskbarIcon == null || string.IsNullOrWhiteSpace(message))
            {
                return;
            }
            _taskbarIcon.ShowBalloonTip("ClickShow", message, icon);
        }

        public bool IsTrayMenuOpen => _trayMenu?.IsOpen == true;

        public bool IsPointInsideTrayMenu(Point screenPoint)
        {
            if (_trayMenu == null
                || PresentationSource.FromVisual(_trayMenu) is not HwndSource source)
            {
                return false;
            }
            if (!GetWindowRect(source.Handle, out var rect))
            {
                return false;
            }
            return screenPoint.X >= rect.Left
                && screenPoint.X <= rect.Right
                && screenPoint.Y >= rect.Top
                && screenPoint.Y <= rect.Bottom;
        }

        private void CreateTaskbarIcon()
        {
            _trayMenu = new ContextMenu
            {
                StaysOpen = false
            };

            _updateMenuItem = new MenuItem
            {
                Visibility = Visibility.Collapsed
            };
            _updateMenuItem.Click += (_, _) => ShowUpdateSettingsRequested?.Invoke(this, EventArgs.Empty);
            _updateMenuSeparator = new Separator
            {
                Visibility = Visibility.Collapsed
            };
            _openSettingsMenuItem = new MenuItem
            {
                Header = L("trayOpenSettings")
            };
            _openSettingsMenuItem.Click += (_, _) =>
                ShowSettingsRequested?.Invoke(this, EventArgs.Empty);
            _pauseMenuItem = new MenuItem
            {
                Header = L("showRipples"),
                IsCheckable = true,
                IsChecked = true
            };
            _pauseMenuItem.Click += (_, _) => TrayPauseRipples = !_pauseMenuItem.IsChecked;
            _hoverDotMenuItem = new MenuItem
            {
                Header = L("secHoverDot"),
                IsCheckable = true,
                IsChecked = Setting?.ActiveAppearance.EnableHoverDot == true
            };
            _hoverDotMenuItem.Click += (_, _) =>
            {
                if (Setting != null)
                {
                    Setting.ActiveAppearance.EnableHoverDot = _hoverDotMenuItem.IsChecked;
                }
                RefreshTrayTooltip();
            };
            _exitMenuItem = new MenuItem
            {
                Header = L("trayExit")
            };
            _exitMenuItem.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);

            _trayMenu.Items.Add(_updateMenuItem);
            _trayMenu.Items.Add(_updateMenuSeparator);
            _trayMenu.Items.Add(_openSettingsMenuItem);
            _trayMenu.Items.Add(_pauseMenuItem);
            _trayMenu.Items.Add(_hoverDotMenuItem);
            _trayMenu.Items.Add(new Separator());
            _trayMenu.Items.Add(_exitMenuItem);
            _trayMenu.Opened += (_, _) =>
            {
                _menuOpen = true;
                _effects?.CancelInput();
                RefreshTrayMenuState();
            };
            _trayMenu.Closed += (_, _) => _menuOpen = false;

            _taskbarIcon = new TaskbarIcon
            {
                ContextMenu = _trayMenu,
                MenuActivation = PopupActivationMode.RightClick,
                ToolTipText = "ClickShow++"
            };
            using (var iconStream = System.Windows.Application.GetResourceStream(
                       new Uri(
                           $"pack://application:,,,/{System.Reflection.Assembly.GetEntryAssembly().GetName().Name};component/clickshow.ico")).Stream)
            {
                _taskbarIcon.Icon = new System.Drawing.Icon(iconStream);
            }
            _taskbarIcon.TrayLeftMouseUp += (_, _) =>
                System.Windows.Application.Current.Dispatcher.InvokeAsync(
                    () => ShowSettingsRequested?.Invoke(this, EventArgs.Empty));
            _taskbarIcon.TrayBalloonTipClicked += (_, _) =>
            {
                if (!_balloonOpensUpdateSettings)
                {
                    return;
                }
                _balloonOpensUpdateSettings = false;
                System.Windows.Application.Current.Dispatcher.InvokeAsync(
                    () => ShowUpdateSettingsRequested?.Invoke(this, EventArgs.Empty));
            };
            RefreshTrayTooltip();
            _ = CheckUpdateAvailabilityLaterAsync();
        }

        private void RefreshTrayMenuState()
        {
            if (_taskbarIcon == null || _pauseMenuItem == null)
            {
                return;
            }
            _openSettingsMenuItem.Header = L("trayOpenSettings");
            _pauseMenuItem.Header = L("showRipples");
            _hoverDotMenuItem.Header = L("secHoverDot");
            _exitMenuItem.Header = L("trayExit");
            _pauseMenuItem.IsEnabled = HookStarted;
            _pauseMenuItem.IsChecked = !TrayPauseRipples;
            _hoverDotMenuItem.IsEnabled = HookStarted;
            _hoverDotMenuItem.IsChecked = Setting?.ActiveAppearance.EnableHoverDot == true;
            _updateMenuItem.Visibility = AvailableUpdateVersion == null
                ? Visibility.Collapsed
                : Visibility.Visible;
            _updateMenuSeparator.Visibility = _updateMenuItem.Visibility;
            if (AvailableUpdateVersion != null)
            {
                _updateMenuItem.Header = string.Format(
                    L("updateFound"),
                    AvailableUpdateTag);
            }
        }

        public void RefreshTrayTooltip()
        {
            if (_taskbarIcon == null)
            {
                return;
            }

            var appearance = Setting?.ActiveAppearance;
            var hookReady = HookStarted;
            var rippleOn = hookReady
                && !TrayPauseRipples
                && appearance?.EnableClickCircle == true;
            var hoverDotOn = hookReady && appearance?.EnableHoverDot == true;
            var newline = Environment.NewLine;
            var text = "ClickShow++"
                + newline + L("secRipple") + ": " + L(rippleOn ? "trayStateOn" : "trayStateOff")
                + newline + L("secHoverDot") + ": " + L(hoverDotOn ? "trayStateOn" : "trayStateOff");
            if (text.Length > MaxNotifyIconTextLength)
            {
                var length = MaxNotifyIconTextLength - 1;
                if (length > 0 && char.IsHighSurrogate(text[length - 1]))
                {
                    length--;
                }
                text = text.Substring(0, length).TrimEnd() + "…";
            }
            _taskbarIcon.ToolTipText = text;
        }

        private static string L(string key)
        {
            return System.Windows.Application.Current?.TryFindResource(key) as string ?? key;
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
                AppLog.Warn("Background update check failed.", ex);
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
                var current = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                AppLog.Info(
                    $"Update check completed: current={current}, latest={package.Version}, "
                    + $"lite={isLite}, asset={package.AssetName ?? "none"}.");

                if (_disposed) return;
                _update = package.Version > current ? package : null;
                UpdateCheckCompleted = true;
                RefreshTrayMenuState();
                if (_update != null && Setting != null &&
                    !string.Equals(Setting.LastNotifiedVersion, package.Tag, StringComparison.OrdinalIgnoreCase))
                {
                    Setting.LastNotifiedVersion = package.Tag;
                    SaveSettings();
                    _balloonOpensUpdateSettings = true;
                    ShowBalloon(string.Format(L("updateFound"), package.Tag) + " · " + L("trayOpenSettings"));
                }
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
                var buffer = new byte[81920];
                long received = 0;
                var lastPercent = -1;
                int count;
                while ((count = await source.ReadAsync(
                           buffer,
                           0,
                           buffer.Length,
                           cancellationToken)) > 0)
                {
                    if (count > total - received)
                        throw new InvalidDataException("Unexpected update size.");
                    await destination.WriteAsync(buffer, 0, count, cancellationToken);
                    received += count;
                    var percent = total > 0
                        ? (int)Math.Min(100, received * 100 / total)
                        : 0;
                    if (percent != lastPercent)
                    {
                        lastPercent = percent;
                        progress?.Report(new UpdateProgressInfo
                        {
                            Percent = percent,
                            Text = $"{percent}% · {received / 1048576.0:0.0}/"
                                + $"{total / 1048576.0:0.0} MB"
                        });
                    }
                }
                if (received != total) throw new InvalidDataException("Incomplete update.");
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
                    AppLog.Warn("Failed to remove an incomplete update download.", cleanupError);
                }
                throw;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out NativeRect rect);

        private void LoadAutoStartStatus()
        {
            try
            {
                var existing = _runKey?.GetValue("ClickShow") as string;
                if (string.IsNullOrEmpty(existing))
                {
                    _autoStart = false;
                }
                else
                {
                    var target = ExtractAutoStartExecutable(existing);
                    var current = Process.GetCurrentProcess().MainModule?.FileName;
                    if (string.IsNullOrEmpty(target) || !File.Exists(target))
                    {
                        if (!string.IsNullOrEmpty(current))
                        {
                            _runKey.SetValue("ClickShow", QuoteAutoStartCommand(current));
                        }
                    }
                    else if (!existing.Contains("--silent", StringComparison.OrdinalIgnoreCase)
                             && !string.IsNullOrEmpty(current))
                    {
                        _runKey.SetValue("ClickShow", QuoteAutoStartCommand(current));
                    }
                    _autoStart = true;
                }
                AutoStartChanged?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                AppLog.Error("Failed to load auto-start status.", ex);
            }
        }

        private void SaveAutoStart()
        {
            try
            {
                if (_autoStart)
                {
                    var current = Process.GetCurrentProcess().MainModule?.FileName ?? "ClickShow";
                    _runKey?.SetValue("ClickShow", QuoteAutoStartCommand(current));
                }
                else
                {
                    _runKey?.DeleteValue("ClickShow", false);
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("Failed to update auto-start.", ex);
                _autoStart = !_autoStart;
                ShowBalloon(L("autoStartSaveError"), BalloonIcon.Error);
            }
        }

        private static string ExtractAutoStartExecutable(string command)
        {
            if (string.IsNullOrWhiteSpace(command))
            {
                return null;
            }

            command = command.Trim();
            if (command[0] == '"')
            {
                var closing = command.IndexOf('"', 1);
                return closing > 0 ? command.Substring(1, closing - 1) : null;
            }

            var silentIndex = command.IndexOf(" --silent", StringComparison.OrdinalIgnoreCase);
            return silentIndex > 0 ? command.Substring(0, silentIndex).Trim() : command;
        }

        private static string QuoteAutoStartCommand(string executable)
        {
            return "\"" + executable + "\" --silent";
        }

        private void HookSettingEvents(AppSetting setting)
        {
            if (setting == null)
            {
                return;
            }

            setting.PropertyChanged += OnSettingsPropertyChanged;
            foreach (var appearance in new[] { setting.Light, setting.Dark })
            {
                appearance.PropertyChanged += OnSettingsPropertyChanged;
                foreach (var buttonSetting in appearance.MouseButtonSettings.Values)
                {
                    buttonSetting.PropertyChanged += OnSettingsPropertyChanged;
                }
            }
        }

        private void UnhookSettingEvents(AppSetting setting)
        {
            if (setting == null)
            {
                return;
            }

            setting.PropertyChanged -= OnSettingsPropertyChanged;
            foreach (var appearance in new[] { setting.Light, setting.Dark })
            {
                appearance.PropertyChanged -= OnSettingsPropertyChanged;
                foreach (var buttonSetting in appearance.MouseButtonSettings.Values)
                {
                    buttonSetting.PropertyChanged -= OnSettingsPropertyChanged;
                }
            }
        }


        private void OnSettingsPropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            _dirty = true;
            _saveDelay.Stop();
            _saveDelay.Start();
            if (_applyPending) return;
            _applyPending = true;
            _ui.InvokeAsync(() =>
            {
                _applyPending = false;
                if (!_disposed) ApplySettings();
            }, DispatcherPriority.DataBind);
        }

        private bool _applyPending;

        private void MouseHookOnMouseDown(object sender, MouseEventArgs e)
        {
            if (_menuOpen)
            {
                var point = e.Location;
                _ui.InvokeAsync(() =>
                {
                    if (_menuOpen && !IsPointInsideTrayMenu(point)) _trayMenu.IsOpen = false;
                });
                return;
            }
            if (!CaptureArmed) _effects.Button(e.Button, e.Location, true);
        }

        private void MouseHookOnMouseMove(int x, int y)
        {
            if (!_menuOpen && !CaptureArmed) _effects.Move(x, y);
        }

        private void MouseHookOnMouseUp(object sender, MouseEventArgs e)
        {
            if (!_menuOpen && !CaptureArmed) _effects.Button(e.Button, e.Location, false);
        }

        private void MouseHookOnMouseWheel(object sender, MouseEventArgs e) => Scroll(e, true);
        private void MouseHookOnMouseHWheel(object sender, MouseEventArgs e) => Scroll(e, false);

        private void Scroll(MouseEventArgs e, bool vertical)
        {
            if (e.Delta == 0 || _menuOpen || CaptureArmed) return;
            var direction = vertical
                ? (e.Delta > 0 ? ScrollDirection.Up : ScrollDirection.Down)
                : (e.Delta > 0 ? ScrollDirection.Right : ScrollDirection.Left);
            _effects.Scroll(direction, e.Location, e.Delta);
        }
    }
}
