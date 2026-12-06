using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Forms;
using ClickShow.Settings;
using ClickShow.Utility;
using Hardcodet.Wpf.TaskbarNotification;
using Microsoft.Win32;
using MouseEventArgs = System.Windows.Forms.MouseEventArgs;
using MouseButtonState = ClickShow.Entities.MouseButtonState;
using Point = System.Drawing.Point;
using Brush = System.Windows.Media.Brush;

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

        private const long UpShowDistance = 200;
        private const long UpTicksDelta = 500;
        private const int HoldFeedbackDelayMs = 300;
        private const int HoldFeedbackMoveDistance = 16;
        private const int HoldFeedbackMinVisibleMs = 100;

        private readonly IList<NativeClickIndicator> _clickIndicators =
            new List<NativeClickIndicator>();
        private readonly IDictionary<MouseButtons, NativeClickIndicator> _holdIndicators =
            new Dictionary<MouseButtons, NativeClickIndicator>();
        private readonly IDictionary<MouseButtons, int> _holdIndicatorSizes =
            new Dictionary<MouseButtons, int>();
        private readonly IDictionary<MouseButtons, IntPtr> _holdMonitorHandles =
            new Dictionary<MouseButtons, IntPtr>();
        private readonly IDictionary<MouseButtons, int> _holdFrameRates =
            new Dictionary<MouseButtons, int>();
        private readonly IDictionary<MouseButtons, MouseButtonState> _buttonStates =
            new Dictionary<MouseButtons, MouseButtonState>()
            {
                {MouseButtons.Left, new MouseButtonState()},
                {MouseButtons.Middle, new MouseButtonState()},
                {MouseButtons.Right, new MouseButtonState()},
                {MouseButtons.XButton1, new MouseButtonState()},
                {MouseButtons.XButton2, new MouseButtonState()},
            };
        private readonly IDictionary<MouseButtons, Brush> _buttonBrushes =
            new Dictionary<MouseButtons, Brush>()
            {
                {MouseButtons.None, Brushes.Black},
                {MouseButtons.Left, Brushes.DodgerBlue},
                {MouseButtons.Middle, Brushes.Green},
                {MouseButtons.Right, Brushes.OrangeRed},
                {MouseButtons.XButton1, Brushes.Gray},
                {MouseButtons.XButton2, Brushes.BlueViolet},
            };

        private AppSetting _setting;
        private MouseHook.MouseHook _mouseHook;
        private DispatcherTimer _holdWatchdog;
        private HoverDotOverlay _hoverDot;
        private ScrollFeedbackOverlay _scrollFeedback;
        private DebounceDispatcher _settingDebounceDispatcher;
        private int _hoverPending;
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
        private Version _availableUpdate;
        private string _availableUpdateTag;
        private string _releasePageUrl;
        private string _availableAssetUrl;
        private string _availableAssetName;
        private string _availableAssetDigest;
        private long _availableAssetSize;
        private readonly RegistryKey _runKey = Registry.CurrentUser.OpenSubKey(
            "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run",
            true);
        private bool _autoStart;
        private bool _disposed;

        public AppSetting Setting => _setting;

        public bool CaptureArmed { get; set; }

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
                RipplePauseChanged?.Invoke(this, EventArgs.Empty);
                RefreshTrayTooltip();
            }
        }

        public bool HookStarted => _mouseHook?.IsStarted == true;

        public TaskbarIcon TaskbarIcon => _taskbarIcon;

        public Version AvailableUpdateVersion => _availableUpdate;

        public bool UpdateCheckCompleted { get; private set; }

        public string AvailableUpdateTag => _availableUpdateTag;

        public string AvailableReleasePage => _releasePageUrl;

        public string AvailableAssetUrl => _availableAssetUrl;

        public string AvailableAssetName => _availableAssetName;

        public string AvailableAssetDigest => _availableAssetDigest;

        public long AvailableAssetSize => _availableAssetSize;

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

        public Func<bool> TrayMenuOpenProvider { get; set; }

        public Func<Point, bool> TrayMenuContainsPointProvider { get; set; }

        public Func<Point, bool> EffectSuppressionProvider { get; set; }

        public event EventHandler<AppSetting> SettingReplaced;

        public event EventHandler SettingsChanged;

        public event EventHandler AutoStartChanged;

        public event EventHandler RipplePauseChanged;

        public event EventHandler ShowSettingsRequested;

        public event EventHandler ShowUpdateSettingsRequested;

        public event EventHandler ExitRequested;

        public event EventHandler UpdateAvailabilityChanged;

        public event EventHandler<string> NoticeRequested;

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

            UnhookSettingEvents(_setting);
            _setting = next;
            HookSettingEvents(next);
            SettingReplaced?.Invoke(this, next);
        }

        public void SaveSettings()
        {
            try
            {
                if (_setting != null)
                {
                    SettingsStore.Save(_setting);
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("Failed to save settings.", ex);
                NoticeRequested?.Invoke(this, ex.Message);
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
            ApplySettings();
            CreateTaskbarIcon();
            if (!string.IsNullOrEmpty(startupNotice))
            {
                ShowBalloon(startupNotice, BalloonIcon.Warning);
            }
            _mouseHook = new MouseHook.MouseHook();
            _mouseHook.MouseDown += MouseHookOnMouseDown;
            _mouseHook.MouseMove += MouseHookOnMouseMove;
            _mouseHook.MouseUp += MouseHookOnMouseUp;
            _mouseHook.MouseWheel += MouseHookOnMouseWheel;
            _mouseHook.MouseHWheel += MouseHookOnMouseHWheel;
            _mouseHook.Start();
            if (!_mouseHook.IsStarted)
            {
                ShowBalloon(L("hookFailed"), BalloonIcon.Error);
            }

            _holdWatchdog = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromMilliseconds(100)
            };
            _holdWatchdog.Tick += HoldWatchdog_Tick;
            _holdWatchdog.Start();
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
                var appearance = _setting.ActiveAppearance;
                foreach (var pair in appearance.MouseButtonSettings)
                {
                    _buttonBrushes[pair.Key] = pair.Value.Color.ToBrush();
                }

                if (!appearance.EnableClickCircle || !appearance.EnableHoldFeedback)
                {
                    foreach (var state in _buttonStates.Values)
                    {
                        state.HoldRequested = false;
                        state.HoldVisible = false;
                        state.HoldVisibleSinceTicks = 0;
                        state.HoldTriggeredByMove = false;
                        CancelHoldDelay(state);
                    }
                    CancelAllHoldFeedback();
                }
                if (!appearance.EnableScrollFeedback)
                {
                    CloseScrollFeedback();
                }
                UpdateHoverDot();
                RefreshTrayTooltip();
                SettingsChanged?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                AppLog.Error("Failed to apply effect settings.", ex);
                NoticeRequested?.Invoke(this, ex.Message);
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _updateDownloadCancellation?.Cancel();
            _updateDownloadCancellation?.Dispose();
            _updateDownloadCancellation = null;
            _holdWatchdog?.Stop();
            if (_mouseHook != null)
            {
                _mouseHook.MouseMove -= MouseHookOnMouseMove;
                _mouseHook.MouseDown -= MouseHookOnMouseDown;
                _mouseHook.MouseUp -= MouseHookOnMouseUp;
                _mouseHook.MouseWheel -= MouseHookOnMouseWheel;
                _mouseHook.MouseHWheel -= MouseHookOnMouseHWheel;
                _mouseHook.Stop();
            }

            foreach (var indicator in _clickIndicators)
            {
                indicator.Close();
            }
            CloseScrollFeedback();
            CancelAllHoldFeedback();
            foreach (var state in _buttonStates.Values)
            {
                CancelHoldDelay(state);
            }
            _hoverDot?.Dispose();
            _hoverDot = null;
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
            TrayMenuOpenProvider = () => _trayMenu?.IsOpen == true;
            TrayMenuContainsPointProvider = IsPointInsideTrayMenu;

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
            _trayMenu.Opened += (_, _) => RefreshTrayMenuState();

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
            _pauseMenuItem.IsEnabled = HookStarted;
            _pauseMenuItem.IsChecked = !TrayPauseRipples;
            _hoverDotMenuItem.IsEnabled = HookStarted;
            _hoverDotMenuItem.IsChecked = Setting?.ActiveAppearance.EnableHoverDot == true;
            _updateMenuItem.Visibility = _availableUpdate == null
                ? Visibility.Collapsed
                : Visibility.Visible;
            _updateMenuSeparator.Visibility = _updateMenuItem.Visibility;
            if (_availableUpdate != null)
            {
                _updateMenuItem.Header = string.Format(
                    L("updateFound"),
                    _availableUpdateTag);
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
                await Task.Delay(TimeSpan.FromSeconds(10));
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
                var isLite = new FileInfo(Process.GetCurrentProcess().MainModule.FileName).Length
                    < 10L * 1024 * 1024;
                var package = UpdateManifest.Parse(json, isLite);
                var current = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                AppLog.Info(
                    $"Update check completed: current={current}, latest={package.Version}, "
                    + $"lite={isLite}, asset={package.AssetName ?? "none"}.");

                _releasePageUrl = package.ReleasePage;
                _availableAssetUrl = package.AssetUrl;
                _availableAssetName = package.AssetName;
                _availableAssetDigest = package.AssetSha256;
                _availableAssetSize = package.AssetSize;
                UpdateCheckCompleted = true;

                if (package.Version <= current)
                {
                    _availableUpdate = null;
                    _availableUpdateTag = null;
                    await System.Windows.Application.Current.Dispatcher.InvokeAsync(
                        () =>
                        {
                            RefreshTrayMenuState();
                            UpdateAvailabilityChanged?.Invoke(this, EventArgs.Empty);
                        });
                    return;
                }

                _availableUpdate = package.Version;
                _availableUpdateTag = package.Tag;
                await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    RefreshTrayMenuState();
                    if (Setting == null
                        || string.Equals(
                            Setting.LastNotifiedVersion,
                            _availableUpdateTag,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        UpdateAvailabilityChanged?.Invoke(this, EventArgs.Empty);
                        return;
                    }

                    Setting.LastNotifiedVersion = _availableUpdateTag;
                    SaveSettings();
                    _balloonOpensUpdateSettings = true;
                    ShowBalloon(
                        string.Format(L("updateFound"), _availableUpdateTag)
                        + " · " + L("trayOpenSettings"),
                        BalloonIcon.Info);
                    UpdateAvailabilityChanged?.Invoke(this, EventArgs.Empty);
                });
            }
            finally
            {
                _updateCheckGate.Release();
            }
        }

        public async Task DownloadAndInstallUpdateAsync(
            IProgress<UpdateProgressInfo> progress)
        {
            if (string.IsNullOrEmpty(_availableAssetUrl)
                || string.IsNullOrEmpty(_availableAssetName))
            {
                throw new InvalidOperationException("No update asset is available.");
            }

            var target = Path.Combine(
                Path.GetTempPath(),
                Guid.NewGuid().ToString("N") + "-" + Path.GetFileName(_availableAssetName));
            _updateDownloadCancellation?.Cancel();
            _updateDownloadCancellation?.Dispose();
            _updateDownloadCancellation = new CancellationTokenSource(TimeSpan.FromMinutes(10));
            var cancellationToken = _updateDownloadCancellation.Token;
            try
            {
                using var response = await UpdateHttpClient.GetAsync(
                    _availableAssetUrl,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken);
                response.EnsureSuccessStatusCode();
                var total = response.Content.Headers.ContentLength ?? _availableAssetSize;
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
                await destination.FlushAsync(cancellationToken);
                destination.Flush(flushToDisk: true);
                destination.Close();

                if (!string.IsNullOrEmpty(_availableAssetDigest))
                {
                    var expected = UpdateManifest.NormalizeDigest(_availableAssetDigest);
                    using var sha = System.Security.Cryptography.SHA256.Create();
                    await using var check = File.OpenRead(target);
                    var actual = Convert.ToHexString(
                        await sha.ComputeHashAsync(check, cancellationToken));
                    if (!actual.Equals(expected, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidDataException("checksum mismatch");
                    }
                }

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
            finally
            {
                // The installer owns the file after launch. Do not delete it
                // while the setup process may still be starting.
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
                NoticeRequested?.Invoke(this, ex.Message);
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
            if (_settingDebounceDispatcher == null)
            {
                _settingDebounceDispatcher = new DebounceDispatcher();
            }

            _settingDebounceDispatcher.Debounce(100, _ =>
            {
                SaveSettings();
                ApplySettings();
            });
        }

        private void UpdateHoverDot()
        {
            var appearance = _setting.ActiveAppearance;
            if (appearance.EnableHoverDot)
            {
                _hoverDot ??= new HoverDotOverlay();
                _hoverDot.SetAppearance(appearance.HoverDotFill, appearance.HoverDotSize);
            }
            else
            {
                _hoverDot?.Dispose();
                _hoverDot = null;
            }
        }

        private NativeClickIndicator GetClickIndicatorWindow(int size, double dpiScale)
        {
            var indicator = _clickIndicators.FirstOrDefault(x =>
                x.IsIdle && x.Width == size);
            if (indicator != null)
            {
                indicator.Prepare();
                indicator.SetDpiScale(dpiScale);
                KillDeadWindow();
                return indicator;
            }

            indicator = new NativeClickIndicator();
            indicator.SetSize(size);
            indicator.SetDpiScale(dpiScale);
            _clickIndicators.Add(indicator);
            KillDeadWindow();
            return indicator;
        }

        private static int ClampFrameRate(int frameRate)
        {
            return Math.Max(30, Math.Min(120, frameRate));
        }

        private static int ResolveFrameRate(int configuredFrameRate, int x, int y)
        {
            if (configuredFrameRate > 0)
            {
                return ClampFrameRate(configuredFrameRate);
            }

            var refreshRate = MonitorHelper.GetRefreshRateForPoint(x, y);
            return refreshRate > 0 ? ClampFrameRate(refreshRate) : 120;
        }

        private void ShowIndicator(MouseButtons button, Point point, bool isDown)
        {
            try
            {
                var appearance = _setting.ActiveAppearance;
                var dpi = MonitorHelper.GetDpiScaleForPoint(point.X, point.Y);
                var size = NativeClickIndicator.EvaluatePixelSize(
                    appearance.IndicatorSize,
                    dpi);
                var indicator = GetClickIndicatorWindow(size, dpi);
                indicator.Play(
                    BrushToArgb(_buttonBrushes[button]),
                    isDown,
                    appearance.RippleDurationMs / 1000.0,
                    RippleEasingFactory.Sample(RippleEasingFactory.Create(appearance.RippleEasing)),
                    ResolveFrameRate(_setting.FrameRate, point.X, point.Y));
                indicator.MoveTo(
                    point.X - size / 2,
                    point.Y - size / 2);
            }
            catch (Exception ex)
            {
                AppLog.Error("Failed to show click indicator.", ex);
            }
        }

        private async Task ScheduleHoldFeedbackAsync(MouseButtons button, CancellationToken token)
        {
            try
            {
                await Task.Delay(HoldFeedbackDelayMs, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (!token.IsCancellationRequested)
            {
                RequestHoldFeedback(button);
            }
        }

        private void RequestHoldFeedback(MouseButtons button)
        {
            var state = _buttonStates[button];
            if (!state.IsDown
                || state.Suppressed
                || state.SuppressHoldForTextSelection
                || state.HoldRequested
                || state.HoldVisible)
            {
                return;
            }

            var appearance = _setting.ActiveAppearance;
            if (!appearance.EnableClickCircle
                || !appearance.EnableHoldFeedback
                || !appearance.MouseButtonSettings.TryGetValue(button, out var buttonSetting)
                || !buttonSetting.IsEnabled)
            {
                return;
            }

            if (ShouldSuppressHoldForTextSelection(state))
            {
                return;
            }

            state.HoldRequested = true;
            CancelHoldDelay(state);
            RunOnDispatcher(() => BeginHoldFeedback(button));
        }

        private void BeginHoldFeedback(MouseButtons button)
        {
            var state = _buttonStates[button];
            state.HoldRequested = false;
            if (!state.IsDown || state.HoldVisible)
            {
                return;
            }

            var appearance = _setting.ActiveAppearance;
            if (!appearance.EnableClickCircle
                || !appearance.EnableHoldFeedback
                || !appearance.MouseButtonSettings.TryGetValue(button, out var buttonSetting)
                || !buttonSetting.IsEnabled)
            {
                return;
            }

            try
            {
                if (_holdIndicators.TryGetValue(button, out var existing))
                {
                    existing.Close();
                    _holdIndicators.Remove(button);
                    _holdIndicatorSizes.Remove(button);
                    _holdMonitorHandles.Remove(button);
                    _holdFrameRates.Remove(button);
                }

                var point = state.LastPosition;
                var dpi = MonitorHelper.GetDpiScaleForPoint(point.X, point.Y);
                var monitor = MonitorHelper.GetMonitorHandleForPoint(point.X, point.Y);
                var frameRate = ResolveFrameRate(_setting.FrameRate, point.X, point.Y);
                var size = NativeClickIndicator.EvaluatePixelSize(
                    appearance.IndicatorSize,
                    dpi);
                var indicator = new NativeClickIndicator();
                indicator.SetSize(size);
                indicator.SetDpiScale(dpi);
                indicator.BeginHold(
                    BrushToArgb(_buttonBrushes[button]),
                    frameRate,
                    appearance.EnableHoldBreathing);
                _holdIndicators[button] = indicator;
                _holdMonitorHandles[button] = monitor;
                _holdFrameRates[button] = frameRate;
                state.HoldVisible = true;
                state.HoldVisibleSinceTicks = Environment.TickCount;

                _holdIndicatorSizes[button] = size;
                indicator.MoveTo(
                    point.X - size / 2,
                    point.Y - size / 2);
            }
            catch (Exception ex)
            {
                AppLog.Error("Failed to start hold indicator.", ex);
            }
        }

        private void MoveHoldFeedback(MouseButtons button, Point point)
        {
            if (!_holdIndicators.TryGetValue(button, out var indicator))
            {
                return;
            }

            try
            {
                var appearance = _setting.ActiveAppearance;
                var monitor = MonitorHelper.GetMonitorHandleForPoint(point.X, point.Y);
                var monitorChanged = !_holdMonitorHandles.TryGetValue(button, out var lastMonitor)
                    || lastMonitor != monitor;

                if (monitorChanged)
                {
                    var dpi = MonitorHelper.GetDpiScaleForPoint(point.X, point.Y);
                    var size = NativeClickIndicator.EvaluatePixelSize(
                        appearance.IndicatorSize,
                        dpi);
                    var frameRate = ResolveFrameRate(_setting.FrameRate, point.X, point.Y);
                    _holdIndicatorSizes[button] = size;
                    _holdMonitorHandles[button] = monitor;
                    _holdFrameRates[button] = frameRate;
                    indicator.SetSize(size);
                    indicator.SetDpiScale(dpi);
                    indicator.SetFrameRate(frameRate);
                    indicator.MoveTo(
                        point.X - size / 2,
                        point.Y - size / 2);
                    indicator.RefreshHold();
                }
                else if (_holdIndicatorSizes.TryGetValue(button, out var size))
                {
                    indicator.MoveTo(point.X - size / 2, point.Y - size / 2);
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("Failed to move hold indicator.", ex);
            }
        }

        private void FinishHoldFeedback(MouseButtons button, Point point)
        {
            if (!_holdIndicators.TryGetValue(button, out var indicator))
            {
                return;
            }

            _holdIndicators.Remove(button);
            _holdIndicatorSizes.TryGetValue(button, out var size);
            _holdIndicatorSizes.Remove(button);
            _holdMonitorHandles.Remove(button);
            _holdFrameRates.Remove(button);

            try
            {
                var appearance = _setting.ActiveAppearance;
                if (size > 0)
                {
                    indicator.MoveTo(point.X - size / 2, point.Y - size / 2);
                }
                indicator.FinishHold(
                    appearance.RippleDurationMs * 0.75 / 1000.0,
                    RippleEasingFactory.Sample(RippleEasingFactory.Create(appearance.RippleEasing)),
                    indicator.Close);
            }
            catch
            {
                indicator.Close();
            }
        }

        private void CancelHoldFeedback(MouseButtons button)
        {
            if (_holdIndicators.TryGetValue(button, out var indicator))
            {
                _holdIndicators.Remove(button);
                _holdIndicatorSizes.Remove(button);
                _holdMonitorHandles.Remove(button);
                _holdFrameRates.Remove(button);
                indicator.Close();
            }
        }

        private void CancelAllHoldFeedback()
        {
            foreach (var indicator in _holdIndicators.Values.ToList())
            {
                indicator.Close();
            }
            _holdIndicators.Clear();
            _holdIndicatorSizes.Clear();
            _holdMonitorHandles.Clear();
            _holdFrameRates.Clear();
        }

        private void HoldWatchdog_Tick(object sender, EventArgs e)
        {
            if (_holdIndicators.Count == 0)
            {
                return;
            }

            foreach (var pair in _holdIndicators.ToList())
            {
                var state = _buttonStates[pair.Key];
                if (state.IsDown && CursorHelper.IsMouseButtonDown(pair.Key))
                {
                    continue;
                }

                state.IsDown = false;
                state.HoldRequested = false;
                state.HoldVisible = false;
                state.HoldVisibleSinceTicks = 0;
                state.HoldTriggeredByMove = false;
                CancelHoldDelay(state);
                FinishHoldFeedback(pair.Key, state.LastPosition);
            }
        }

        private static void CancelHoldDelay(MouseButtonState state)
        {
            var cancellation = state.HoldDelayCancellation;
            state.HoldDelayCancellation = null;
            if (cancellation == null)
            {
                return;
            }

            try
            {
                cancellation.Cancel();
                cancellation.Dispose();
            }
            catch
            {
            }
        }

        private void KillDeadWindow()
        {
            var deadIndicators = _clickIndicators
                .Where(x => x.IsIdle && (Environment.TickCount - x.LastLiveTime) / 1000 > 5)
                .ToList();
            foreach (var indicator in deadIndicators)
            {
                indicator.Close();
                _clickIndicators.Remove(indicator);
            }
        }

        private void MouseHookOnMouseDown(object sender, MouseEventArgs e)
        {
            if (TrayMenuOpenProvider?.Invoke() == true)
            {
                if (TrayMenuContainsPointProvider?.Invoke(e.Location) != true)
                {
                    if (_trayMenu != null)
                    {
                        _trayMenu.IsOpen = false;
                    }
                }
                return;
            }

            if (EffectSuppressionProvider?.Invoke(e.Location) == true)
            {
                ResetSuppressedButtonState(e.Button);
                return;
            }

            if (CaptureArmed)
            {
                return;
            }

            var point = e.Location;
            var button = e.Button;
            var suppressed = TrayPauseRipples || SilenceChecker.ShouldSuppress(_setting);
            var state = _buttonStates[button];

            CancelHoldDelay(state);
            RunOnDispatcher(() => CancelHoldFeedback(button));
            state.HoldRequested = false;
            state.HoldVisible = false;
            state.HoldVisibleSinceTicks = 0;
            state.HoldTriggeredByMove = false;
            state.SuppressHoldForTextSelection = false;
            state.IsDown = true;
            state.LastPosition = point;
            state.DownPosition = point;
            state.DownTimeTicks = Environment.TickCount;
            state.Suppressed = suppressed;
            if (suppressed)
            {
                return;
            }

            var appearance = _setting.ActiveAppearance;
            if (!appearance.EnableClickCircle || !appearance.MouseButtonSettings[button].IsEnabled)
            {
                return;
            }

            if (appearance.EnableHoldFeedback)
            {
                state.HoldDelayCancellation = new CancellationTokenSource();
                _ = ScheduleHoldFeedbackAsync(button, state.HoldDelayCancellation.Token);
            }
            else
            {
                RunOnDispatcher(() => ShowIndicator(button, point, true));
            }
        }

        private void MouseHookOnMouseUp(object sender, MouseEventArgs e)
        {
            if (TrayMenuOpenProvider?.Invoke() == true || CaptureArmed)
            {
                return;
            }

            if (EffectSuppressionProvider?.Invoke(e.Location) == true)
            {
                ResetSuppressedButtonState(e.Button);
                return;
            }

            var downState = _buttonStates[e.Button];
            var suppressed = downState.Suppressed
                || TrayPauseRipples
                || SilenceChecker.ShouldSuppress(_setting);
            var holdWasVisible = downState.HoldVisible;
            var holdVisibleForMs = holdWasVisible
                ? Environment.TickCount - downState.HoldVisibleSinceTicks
                : int.MaxValue;
            var holdTriggeredByMove = downState.HoldTriggeredByMove;
            var textSelectionSuppressed = downState.SuppressHoldForTextSelection;
            downState.IsDown = false;
            downState.HoldRequested = false;
            downState.HoldVisible = false;
            downState.HoldVisibleSinceTicks = 0;
            downState.HoldTriggeredByMove = false;
            downState.SuppressHoldForTextSelection = false;
            CancelHoldDelay(downState);
            downState.Suppressed = false;
            if (suppressed)
            {
                if (holdWasVisible)
                {
                    RunOnDispatcher(() => CancelHoldFeedback(e.Button));
                }
                return;
            }

            var appearance = _setting.ActiveAppearance;
            if (!appearance.EnableClickCircle || !appearance.MouseButtonSettings[e.Button].IsEnabled)
            {
                if (holdWasVisible)
                {
                    RunOnDispatcher(() => CancelHoldFeedback(e.Button));
                }
                return;
            }

            var point = e.Location;
            var movedX = point.X - downState.DownPosition.X;
            var movedY = point.Y - downState.DownPosition.Y;
            var movedSquared = movedX * movedX + movedY * movedY;
            var movedBeyondHoldThreshold =
                movedSquared >= HoldFeedbackMoveDistance * HoldFeedbackMoveDistance;
            if (holdWasVisible)
            {
                if (holdVisibleForMs < HoldFeedbackMinVisibleMs
                    && !movedBeyondHoldThreshold
                    && !holdTriggeredByMove)
                {
                    RunOnDispatcher(() =>
                    {
                        CancelHoldFeedback(e.Button);
                        ShowIndicator(e.Button, point, true);
                    });
                    return;
                }

                RunOnDispatcher(() => FinishHoldFeedback(e.Button, point));
                return;
            }

            if (appearance.EnableHoldFeedback)
            {
                var isShortPress =
                    Environment.TickCount <= downState.DownTimeTicks + HoldFeedbackDelayMs
                    && !movedBeyondHoldThreshold;
                var isTextClick = textSelectionSuppressed && !movedBeyondHoldThreshold;
                if (isShortPress || isTextClick)
                {
                    RunOnDispatcher(() => ShowIndicator(e.Button, point, true));
                }
                return;
            }

            if (movedSquared > UpShowDistance * UpShowDistance
                || Environment.TickCount > downState.DownTimeTicks + UpTicksDelta)
            {
                RunOnDispatcher(() => ShowIndicator(e.Button, point, false));
            }
        }

        private void ResetSuppressedButtonState(MouseButtons button)
        {
            var state = _buttonStates[button];
            state.IsDown = false;
            state.HoldRequested = false;
            state.HoldVisible = false;
            state.HoldVisibleSinceTicks = 0;
            state.HoldTriggeredByMove = false;
            state.SuppressHoldForTextSelection = false;
            state.Suppressed = false;
            CancelHoldDelay(state);
            RunOnDispatcher(() => CancelHoldFeedback(button));
        }

        private void MouseHookOnMouseWheel(object sender, MouseEventArgs e)
        {
            HandleScrollFeedback(e, true);
        }

        private void MouseHookOnMouseHWheel(object sender, MouseEventArgs e)
        {
            HandleScrollFeedback(e, false);
        }

        private void HandleScrollFeedback(MouseEventArgs e, bool vertical)
        {
            if (e.Delta == 0 || TrayMenuOpenProvider?.Invoke() == true || CaptureArmed)
            {
                return;
            }

            var appearance = _setting?.ActiveAppearance;
            if (appearance == null
                || !appearance.EnableScrollFeedback
                || TrayPauseRipples
                || SilenceChecker.ShouldSuppress(_setting))
            {
                return;
            }

            var direction = vertical
                ? (e.Delta > 0 ? ScrollDirection.Up : ScrollDirection.Down)
                : (e.Delta > 0 ? ScrollDirection.Right : ScrollDirection.Left);
            ShowScrollFeedback(e.Location, direction, e.Delta);
        }

        private void ShowScrollFeedback(Point point, ScrollDirection direction, int delta)
        {
            try
            {
                if (!MonitorHelper.IsPointInWorkArea(point.X, point.Y)
                    || WindowHelper.IsTaskbarPoint(point.X, point.Y))
                {
                    return;
                }

                var appearance = _setting?.ActiveAppearance;
                if (appearance == null
                    || !appearance.EnableScrollFeedback
                    || TrayPauseRipples
                    || SilenceChecker.ShouldSuppress(_setting))
                {
                    return;
                }

                _scrollFeedback ??= new ScrollFeedbackOverlay();
                var startDistance = direction switch
                {
                    ScrollDirection.Up => appearance.ScrollUpStartDistance,
                    ScrollDirection.Down => appearance.ScrollDownStartDistance,
                    _ => 28
                };
                var argbColor = ResolveScrollFeedbackArgb(appearance);
                var maximumOffset = direction switch
                {
                    ScrollDirection.Up => appearance.ScrollTravelDistance,
                    ScrollDirection.Down => appearance.ScrollTravelDistance,
                    ScrollDirection.Left => 14,
                    ScrollDirection.Right => 18,
                    _ => 18
                };
                _scrollFeedback.AddImpulse(
                    argbColor,
                    direction,
                    delta,
                    maximumOffset,
                    startDistance,
                    _setting.FrameRate);
            }
            catch (Exception ex)
            {
                AppLog.Error("Failed to show scroll feedback.", ex);
            }
        }

        private void CloseScrollFeedback()
        {
            _scrollFeedback?.Dispose();
            _scrollFeedback = null;
        }

        private void MouseHookOnMouseMove(object sender, MouseEventArgs e)
        {
            _hoverDot?.MoveTo(e.Location.X, e.Location.Y);

            var appearance = _setting?.ActiveAppearance;
            var hasVisibleHold = false;
            foreach (var pair in _buttonStates)
            {
                var state = pair.Value;
                if (!state.IsDown)
                {
                    continue;
                }

                state.LastPosition = e.Location;
                if (state.HoldVisible)
                {
                    if (appearance?.SuppressHoldOnTextSelection == true
                        && CursorHelper.IsTextCursor())
                    {
                        state.HoldVisible = false;
                        state.HoldVisibleSinceTicks = 0;
                        state.HoldTriggeredByMove = false;
                        state.HoldRequested = false;
                        state.SuppressHoldForTextSelection = true;
                        CancelHoldDelay(state);
                        RunOnDispatcher(() => CancelHoldFeedback(pair.Key));
                        continue;
                    }
                    hasVisibleHold = true;
                    continue;
                }
                if (state.HoldRequested || state.SuppressHoldForTextSelection)
                {
                    continue;
                }

                var dx = e.Location.X - state.DownPosition.X;
                var dy = e.Location.Y - state.DownPosition.Y;
                if (dx * dx + dy * dy >= HoldFeedbackMoveDistance * HoldFeedbackMoveDistance)
                {
                    state.HoldTriggeredByMove = true;
                    RequestHoldFeedback(pair.Key);
                }
            }

            if (hasVisibleHold
                && Interlocked.Exchange(ref _hoverPending, 1) == 0)
            {
                RunOnDispatcher(ApplyHoldPositions);
            }
        }

        private bool ShouldSuppressHoldForTextSelection(MouseButtonState state)
        {
            if (_setting?.ActiveAppearance?.SuppressHoldOnTextSelection != true
                || !CursorHelper.IsTextCursor())
            {
                return false;
            }

            state.SuppressHoldForTextSelection = true;
            return true;
        }

        private void ApplyHoldPositions()
        {
            Interlocked.Exchange(ref _hoverPending, 0);
            foreach (var pair in _buttonStates)
            {
                if (pair.Value.IsDown && pair.Value.HoldVisible)
                {
                    MoveHoldFeedback(pair.Key, pair.Value.LastPosition);
                }
            }
        }

        private static void RunOnDispatcher(Action action)
        {
            var dispatcher = System.Windows.Application.Current?.Dispatcher
                ?? Dispatcher.CurrentDispatcher;
            if (dispatcher.CheckAccess())
            {
                action();
            }
            else
            {
                dispatcher.InvokeAsync(action);
            }
        }

        private static int ResolveScrollFeedbackArgb(AppearanceSetting appearance)
        {
            if (appearance == null)
            {
                return unchecked((int)0xFF1E90FF);
            }

            if (string.Equals(
                    appearance.ScrollFeedbackColorMode,
                    "Custom",
                    StringComparison.OrdinalIgnoreCase)
                && TryCreateBrush(appearance.ScrollFeedbackColor) is SolidColorBrush customBrush)
            {
                return System.Drawing.Color.FromArgb(
                    customBrush.Color.A,
                    customBrush.Color.R,
                    customBrush.Color.G,
                    customBrush.Color.B).ToArgb();
            }

            if (Enum.TryParse<MouseButtons>(
                    appearance.ScrollFeedbackColorMode,
                    true,
                    out var button)
                && appearance.MouseButtonSettings.TryGetValue(button, out var setting)
                && TryCreateBrush(setting.Color) is SolidColorBrush buttonBrush)
            {
                return System.Drawing.Color.FromArgb(
                    buttonBrush.Color.A,
                    buttonBrush.Color.R,
                    buttonBrush.Color.G,
                    buttonBrush.Color.B).ToArgb();
            }

            return unchecked((int)0xFF1E90FF);
        }

        private static Brush TryCreateBrush(string color)
        {
            if (string.IsNullOrWhiteSpace(color))
            {
                return null;
            }

            try
            {
                return color.ToBrush();
            }
            catch
            {
                return null;
            }
        }

        private static int BrushToArgb(Brush brush)
        {
            if (brush is SolidColorBrush solid)
            {
                return System.Drawing.Color.FromArgb(
                    solid.Color.A,
                    solid.Color.R,
                    solid.Color.G,
                    solid.Color.B).ToArgb();
            }
            return unchecked((int)0xFF1E90FF);
        }
    }
}
