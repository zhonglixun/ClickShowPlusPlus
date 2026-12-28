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
    public sealed partial class ClickShowRuntime : IDisposable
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

        public sealed class SideButtonCapturedEventArgs : EventArgs
        {
            public SideButtonCapturedEventArgs(int index, string trigger)
            {
                Index = index;
                Trigger = trigger;
            }

            public int Index { get; }
            public string Trigger { get; }
        }

        public sealed class UnknownSideButtonChord
        {
            public UnknownSideButtonChord(string trigger, string process)
            {
                Trigger = trigger;
                Process = process;
            }

            public string Trigger { get; }
            public string Process { get; }
        }


        private readonly Dispatcher _ui = Dispatcher.CurrentDispatcher;
        private EffectRenderer _effects;
        private MessageThread _input;
        private MouseHook.RawSideButtonMonitor _rawSideButtons;
        private volatile bool _swapSideButtons;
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
        // Zero = up, otherwise a raw chord or the physical X button that started the press.
        private const int RawChord = 1;
        private readonly int[] _sideButtonDownSource = new int[2];
        private readonly object _sideButtonGate = new object();
        private UnknownSideButtonChord _pendingUnknownChord;
        private readonly HashSet<string> _ignoredUnknownChords = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _notifiedUnknownChords = new(StringComparer.OrdinalIgnoreCase);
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
        private UpdateNoticeState _updateNotice;
        private bool _updateNoticeRegistered;
        // An isolated preview must not repair or replace the installed app's
        // startup command. In a sandbox this switch is session-only.
        private readonly RegistryKey _runKey = SettingsStore.IsIsolatedDataDirectory
            ? null
            : Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", true);
        private bool _autoStart;
        private bool _disposed;

        public AppSetting Setting => _setting;


        public bool CaptureArmed
        {
            get => _captureArmed;
            set
            {
                _captureArmed = value;
                if (value) CancelInput();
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
                ConfigureEffects();
                RipplePauseChanged?.Invoke(this, EventArgs.Empty);
                RefreshTrayTooltip();
            }
        }

        public bool HookStarted => _mouseHook?.IsStarted == true;

        public event EventHandler<SideButtonCapturedEventArgs> SideButtonCaptured;
        public event EventHandler UnknownSideButtonChordChanged;

        public UnknownSideButtonChord PendingUnknownChord
        {
            get
            {
                lock (_sideButtonGate)
                {
                    return _pendingUnknownChord;
                }
            }
        }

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

        public event EventHandler<WhatsNewEventArgs> WhatsNewAvailable;

        /// <summary>通知中心请求：运行时只描述事件，由界面层决定如何呈现。</summary>
        public event EventHandler<AppNotice> NoticeRequested;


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
            lock (_sideButtonGate)
            {
                _pendingUnknownChord = null;
                _ignoredUnknownChords.Clear();
                _notifiedUnknownChords.Clear();
            }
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
                RaiseNotice(new AppNotice
                {
                    Severity = NoticeSeverity.Error,
                    Title = L("noticeTitleError"),
                    Body = L("saveError") + ex.Message,
                    DedupeKey = "settings-save-error"
                });
                return false;
            }
        }


        public void Start() => StartCore(previewOnly: false);

        // A standalone settings window needs the real renderer, but must not
        // register a second tray icon, global input hook or update service.
        public void StartPreviewOnly() => StartCore(previewOnly: true);

        private void StartCore(bool previewOnly)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_effects != null) throw new InvalidOperationException("Runtime already started.");
            var started = Stopwatch.StartNew();
            string startupNotice = null;
            if (_setting == null)
            {
                LoadSetting(out startupNotice);
            }
            if (!previewOnly)
            {
                RegisterRunningVersion();
                LoadAutoStartStatus();
            }
            _effects = new EffectRenderer(previewOnly);
            _effects.SetButtonDownProvider(button =>
                (_rawSideButtons?.IsDown(button) ?? false) || CursorHelper.IsMouseButtonDown(PhysicalButtonForHold(button)));
            if (previewOnly)
            {
                ApplySettings();
                return;
            }
            _effects.MotionTrackingChanged += _ =>
            {
                if (!_disposed) _input?.Post(RefreshMouseTracking);
            };
            SystemEvents.SessionSwitch += OnSessionSwitch;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            SystemEvents.DisplaySettingsChanging += OnDisplayChanging;
            SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
            _shortcuts = new SceneShortcuts(OnShortcut);
            ApplySettings();
            CreateTaskbarIcon();
            if (!string.IsNullOrEmpty(startupNotice))
            {
                RaiseNotice(new AppNotice
                {
                    Severity = NoticeSeverity.Warning,
                    Title = L("noticeTitleConfig"),
                    Body = startupNotice,
                    DedupeKey = "startup-config"
                });
            }

            _input = new MessageThread("ClickShow input");
            _input.Invoke(() =>
            {
                _rawSideButtons = new MouseHook.RawSideButtonMonitor();
                _rawSideButtons.ButtonEvent += RawSideButtonMonitor_ButtonEvent;
                _rawSideButtons.Captured += RawSideButtonMonitor_Captured;
                _rawSideButtons.UnknownChord += RawSideButtonMonitor_UnknownChord;
                _rawSideButtons.Configure(
                    _setting?.SideButton1Trigger,
                    _setting?.SideButton2Trigger,
                    ContextRulesSnapshot(),
                    _swapSideButtons);

                _mouseHook = new MouseHook.MouseHook();
                ConfigureFocusInput();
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
                RaiseNotice(new AppNotice
                {
                    Severity = NoticeSeverity.Error,
                    Title = L("noticeTitleError"),
                    Body = L("hookFailed"),
                    DedupeKey = "hook-failed"
                });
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
                _swapSideButtons = _setting.SideButtonsSwapped;
                _shortcuts?.Apply(_setting);
                ConfigureEffects();
                if (_input != null && !_disposed)
                {
                    var trigger1 = _setting.SideButton1Trigger;
                    var trigger2 = _setting.SideButton2Trigger;
                    var rules = ContextRulesSnapshot();
                    _input.Invoke(() =>
                    {
                        _rawSideButtons?.Configure(trigger1, trigger2, rules, _swapSideButtons);
                        ConfigureFocusInput();
                    });
                }
                RefreshTrayTooltip();
                SettingsChanged?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                AppLog.Error("Failed to apply effect settings.", ex);
                RaiseNotice(new AppNotice
                {
                    Severity = NoticeSeverity.Error,
                    Title = L("noticeTitleError"),
                    Body = ex.Message,
                    DedupeKey = "apply-settings-error"
                });
            }
        }

        private List<(int Side, string Process, string Trigger)> ContextRulesSnapshot()
        {
            var result = new List<(int Side, string Process, string Trigger)>();
            if (_setting?.SideButtonRules == null)
            {
                return result;
            }
            foreach (var rule in _setting.SideButtonRules)
            {
                if (rule != null) result.Add((rule.Side, rule.Process ?? "", rule.Trigger ?? ""));
            }
            return result;
        }

        // Shell transitions can interrupt the input stream without a final mouse event.
        private void CancelInput()
        {
            _input?.Post(InterruptGestures);
            _effects?.CancelInput();
        }
        private void OnSessionSwitch(object sender, SessionSwitchEventArgs e) => CancelInput();
        private void OnDisplayChanging(object sender, EventArgs e) => CancelInput();
        private void OnDisplayChanged(object sender, EventArgs e) => _ui.InvokeAsync(() =>
        {
            if (!_disposed) ApplySettings();
        });
        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Suspend || e.Mode == PowerModes.Resume) CancelInput();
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
            SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
            _shortcuts?.Dispose();
            EndMute();
            _updateDownloadCancellation?.Cancel();
            _updateDownloadCancellation?.Dispose();
            _updateDownloadCancellation = null;
            if (_dirty) SaveSettings();
            _saveDelay.Stop();
            if (_input != null)
            {
                _input.Invoke(() =>
                {
                    _rawSideButtons?.Dispose();
                    _rawSideButtons = null;
                    _mouseHook?.Stop();
                });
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

        public void RaiseNotice(AppNotice notice)
        {
            if (_disposed || notice == null || string.IsNullOrWhiteSpace(notice.Body))
            {
                return;
            }
            NoticeRequested?.Invoke(this, notice);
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

        private void CreateTrayMenu()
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
            AddSceneMenuItems();
            _trayMenu.Items.Add(_pauseMenuItem);
            _trayMenu.Items.Add(_hoverDotMenuItem);
            _trayMenu.Items.Add(new Separator());
            _trayMenu.Items.Add(_exitMenuItem);
            _trayMenu.Opened += (_, _) =>
            {
                _menuOpen = true;
                CancelInput();
                RefreshTrayMenuState();
            };
            _trayMenu.Closed += (_, _) => _menuOpen = false;
        }

        private void CreateTaskbarIcon()
        {
            CreateTrayMenu();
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
            _taskbarIcon.TrayMouseMove += (_, _) =>
            {
                if (Environment.TickCount64 < _nextTrayCheck) return;
                _nextTrayCheck = Environment.TickCount64 + 300;
                RefreshTrayTooltip();
            };
            RefreshTrayTooltip();
            if (!SettingsStore.IsIsolatedDataDirectory) _ = CheckUpdateAvailabilityLaterAsync();
        }

        private void RefreshTrayMenuState()
        {
            if (_taskbarIcon == null || _pauseMenuItem == null)
            {
                return;
            }
            _openSettingsMenuItem.Header = L("trayOpenSettings");
            RefreshSceneMenu();
            _pauseMenuItem.Header = L("showRipples");
            _hoverDotMenuItem.Header = L("secHoverDot");
            _exitMenuItem.Header = L("trayExit");
            _pauseMenuItem.IsEnabled = HookStarted;
            _pauseMenuItem.IsChecked = !TrayPauseRipples;
            var appearance = TrayAppearance;
            _hoverDotMenuItem.IsEnabled = HookStarted && !Presenting && appearance == _effects?.Configured?.Default;
            _hoverDotMenuItem.IsChecked = appearance?.Hover == true;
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

            var appearance = TrayAppearance;
            var status = SceneStatus;
            var hookReady = status is "statusReady" or "statusProfile" or "presentMode" or "statusPaused";
            var rippleOn = hookReady
                && !TrayPauseRipples
                && appearance?.HasRipples == true;
            var hoverDotOn = hookReady && appearance?.Hover == true;
            var newline = Environment.NewLine;
            var text = "ClickShow++"
                + newline + L(status)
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
            if (_taskbarIcon.ToolTipText != text) _taskbarIcon.ToolTipText = text;
        }

        private static string L(string key)
        {
            return System.Windows.Application.Current?.TryFindResource(key) as string ?? key;
        }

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
                AppLog.Warn("Failed to save update notice state.", ex);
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
                var current = CurrentVersion();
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
                RaiseNotice(new AppNotice
                {
                    Severity = NoticeSeverity.Error,
                    Title = L("noticeTitleError"),
                    Body = L("autoStartSaveError"),
                    DedupeKey = "auto-start-save-error"
                });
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

        internal MouseButtons MapNativeButton(MouseButtons button) =>
            MouseHook.RawSideButtonMonitor.MapNativeButton(button, _swapSideButtons);

        internal MouseButtons PhysicalButtonForHold(MouseButtons button)
        {
            if (button is not (MouseButtons.XButton1 or MouseButtons.XButton2)) return button;
            var source = (MouseButtons)Volatile.Read(ref _sideButtonDownSource[button == MouseButtons.XButton1 ? 0 : 1]);
            // Changing the mapping mid-press must not redirect the watchdog or the release.
            return source is MouseButtons.XButton1 or MouseButtons.XButton2 ? source : MapNativeButton(button);
        }

        private void MouseHookOnMouseDown(object sender, MouseEventArgs e)
        {
            InterruptGestures();
            if (_menuOpen)
            {
                var point = e.Location;
                _ui.InvokeAsync(() =>
                {
                    if (_menuOpen && !IsPointInsideTrayMenu(point)) _trayMenu.IsOpen = false;
                });
                return;
            }
            if (e.Button is MouseButtons.XButton1 or MouseButtons.XButton2)
            {
                if (_rawSideButtons?.IsCapturing == true)
                {
                    _rawSideButtons.CaptureNative(e.Button);
                    return;
                }
                ApplyNativeSideButton(e.Button, e.Location, true);
                return;
            }
            if (!CaptureArmed) _effects.Button(e.Button, e.Location, true);
        }

        private void MouseHookOnMouseMove(int x, int y)
        {
            if (_menuOpen || CaptureArmed) return;
            if (_effects.WantsMotionEvents) _effects.Move(x, y);
            // Only query button/modifier state on a completed shake, never at mouse polling rate.
            if (_shake != null && !InputBlocked && _shake.Move(x, y, Environment.TickCount64)
                && !MouseHeld && CursorHelper.Modifiers() == Keys.None) _effects.Focus();
        }

        private void MouseHookOnMouseUp(object sender, MouseEventArgs e)
        {
            InterruptGestures();
            if (e.Button is MouseButtons.XButton1 or MouseButtons.XButton2)
            {
                ApplyNativeSideButton(e.Button, e.Location, false);
                return;
            }
            if (!_menuOpen && !CaptureArmed) _effects.Button(e.Button, e.Location, false);
        }

        internal void ApplyNativeSideButton(MouseButtons physical, Point point, bool down)
        {
            var target = MapNativeButton(physical);
            if (!down)
            {
                if (_sideButtonDownSource[0] == (int)physical) target = MouseButtons.XButton1;
                else if (_sideButtonDownSource[1] == (int)physical) target = MouseButtons.XButton2;
                else return;
            }
            ApplySideButtonEvent(target, point, down, (int)physical);
        }

        private void ApplySideButtonEvent(MouseButtons button, Point point, bool down, int source)
        {
            if (button is not (MouseButtons.XButton1 or MouseButtons.XButton2))
            {
                return;
            }
            var index = button == MouseButtons.XButton1 ? 0 : 1;
            if (down)
            {
                if (_menuOpen)
                {
                    _ui.InvokeAsync(() =>
                    {
                        if (_menuOpen && !IsPointInsideTrayMenu(point)) _trayMenu.IsOpen = false;
                    });
                    return;
                }
                if (CaptureArmed || _sideButtonDownSource[index] != 0)
                {
                    return;
                }
                Volatile.Write(ref _sideButtonDownSource[index], source);
                _effects?.Button(button, point, true);
            }
            else
            {
                if (_sideButtonDownSource[index] != source)
                {
                    return;
                }
                Volatile.Write(ref _sideButtonDownSource[index], 0);
                _effects?.Button(button, point, false);
            }
        }

        public void BeginSideButtonCapture(int index)
        {
            if (_disposed) return;
            _input?.Invoke(() =>
            {
                InterruptGestures();
                _rawSideButtons?.BeginCapture(index);
            });
        }

        public void CancelSideButtonCapture()
        {
            if (_disposed) return;
            _input?.Invoke(() => _rawSideButtons?.CancelCapture());
        }

        private void RawSideButtonMonitor_ButtonEvent(MouseButtons button, bool down, int x, int y)
        {
            InterruptGestures();
            ApplySideButtonEvent(button, new Point(x, y), down, RawChord);
        }

        private void RawSideButtonMonitor_Captured(int index, string trigger)
        {
            SideButtonCaptured?.Invoke(this, new SideButtonCapturedEventArgs(index, trigger));
        }

        private void RawSideButtonMonitor_UnknownChord(string spec, string process)
        {
            if (string.IsNullOrEmpty(spec) || string.IsNullOrEmpty(process))
            {
                return;
            }
            var key = process + "|" + spec;
            lock (_sideButtonGate)
            {
                if (_ignoredUnknownChords.Contains(key))
                {
                    return;
                }
                _pendingUnknownChord = new UnknownSideButtonChord(spec, process);
            }
            _ui.InvokeAsync(() =>
            {
                if (_disposed)
                {
                    return;
                }
                UnknownSideButtonChordChanged?.Invoke(this, EventArgs.Empty);
                if (_notifiedUnknownChords.Add(key))
                {
                    var display = MouseHook.SideButtonTrigger.FormatDisplay(spec);
                    RaiseNotice(new AppNotice
                    {
                        Severity = NoticeSeverity.Info,
                        Title = L("noticeTitleSideButton"),
                        Body = string.Format(L("sideButtonUnknownDetected"), display, process),
                        ActionLabel = L("trayOpenSettings"),
                        Action = () => ShowSettingsRequested?.Invoke(this, EventArgs.Empty),
                        DedupeKey = "side-button:" + key
                    });
                }
            });
        }

        public void BindPendingUnknownChord(int side)
        {
            UnknownSideButtonChord pending;
            lock (_sideButtonGate)
            {
                pending = _pendingUnknownChord;
            }
            if (pending == null || _setting == null || side is not (1 or 2))
            {
                return;
            }
            var rules = (_setting.SideButtonRules ?? new List<SideButtonRule>())
                .Where(rule => rule != null
                    && !((rule.Side == side
                            || string.Equals(rule.Trigger, pending.Trigger, StringComparison.OrdinalIgnoreCase))
                        && string.Equals(rule.Process, pending.Process, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            rules.Add(new SideButtonRule
            {
                Side = side,
                Process = pending.Process,
                Trigger = pending.Trigger
            });
            _setting.SideButtonRules = rules;
            lock (_sideButtonGate)
            {
                _pendingUnknownChord = null;
            }
            UnknownSideButtonChordChanged?.Invoke(this, EventArgs.Empty);
        }

        public void IgnorePendingUnknownChord()
        {
            lock (_sideButtonGate)
            {
                if (_pendingUnknownChord != null)
                {
                    _ignoredUnknownChords.Add(
                        _pendingUnknownChord.Process + "|" + _pendingUnknownChord.Trigger);
                }
                _pendingUnknownChord = null;
            }
            UnknownSideButtonChordChanged?.Invoke(this, EventArgs.Empty);
        }

        private void MouseHookOnMouseWheel(object sender, MouseEventArgs e) => Scroll(e, true);
        private void MouseHookOnMouseHWheel(object sender, MouseEventArgs e) => Scroll(e, false);

        private void Scroll(MouseEventArgs e, bool vertical)
        {
            InterruptGestures();
            if (!_menuOpen && !CaptureArmed) _effects.Scroll(vertical, e.Location, e.Delta);
        }
    }
}
