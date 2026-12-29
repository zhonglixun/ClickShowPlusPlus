using System;
using System.Diagnostics;
using System.Windows.Threading;
using ClickShow.Settings;
using ClickShow.Utility;
using Microsoft.Win32;

namespace ClickShow
{
    /// <summary>
    /// Headless application runtime. It owns the settings object, global input
    /// hook and desktop effects, and deliberately has no dependency on a
    /// settings window instance.
    /// </summary>
    public sealed partial class ClickShowRuntime : IDisposable
    {
        private readonly Dispatcher _ui = Dispatcher.CurrentDispatcher;
        private EffectRenderer _effects;
        private bool _dirty, _applyPending;
        private readonly DispatcherTimer _saveDelay = new(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(150)
        };

        public ClickShowRuntime()
        {
            _saveDelay.Tick += (_, _) => SaveSettings();
        }

        private AppSetting _setting;
        private bool _autoStart;
        private bool _disposed;

        public AppSetting Setting => _setting;

        internal EffectRenderer Effects => _effects;

        public bool AutoStart
        {
            get => _autoStart;
            set
            {
                if (_autoStart == value)
                {
                    return;
                }
                try
                {
                    AutoStartStore.Save(value);
                    _autoStart = value;
                }
                catch (Exception ex)
                {
                    AppLog.Error(LogEvent.AutoStartWrite, ex);
                    RaiseNotice(new AppNotice
                    {
                        Severity = NoticeSeverity.Error,
                        Title = L("noticeTitleError"),
                        Body = L("autoStartSaveError"),
                        DedupeKey = "auto-start-save-error"
                    });
                }
                AutoStartChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public event EventHandler<AppSetting> SettingReplaced;

        public event EventHandler SettingsChanged;

        public event EventHandler AutoStartChanged;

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
                AppLog.Error(LogEvent.SettingsWrite, ex);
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
            if (!SettingsStore.IsIsolatedDataDirectory) _ = CheckUpdateAvailabilityLaterAsync();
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

            StartInput();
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

            AppLog.Info(new(LogEvent.RuntimeReady)
                { StartupMs = started.ElapsedMilliseconds, Hook = HookStarted, Tray = _taskbarIcon != null });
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
                AppLog.Error(LogEvent.SettingsApply, ex);
                RaiseNotice(new AppNotice
                {
                    Severity = NoticeSeverity.Error,
                    Title = L("noticeTitleError"),
                    Body = ex.Message,
                    DedupeKey = "apply-settings-error"
                });
            }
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
            if (_disposed) return;
            ApplySettings();
            AppLog.Info(new(LogEvent.DisplayChanged) { SystemInfo = DiagnosticEnvironment.Read() });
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
            StopInput();
            _effects?.Dispose();
            _effects = null;
            _taskbarIcon?.Dispose();
            _taskbarIcon = null;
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

        private static string L(string key)
        {
            return System.Windows.Application.Current?.TryFindResource(key) as string ?? key;
        }

        private void LoadAutoStartStatus()
        {
            try
            {
                _autoStart = AutoStartStore.Load();
                AutoStartChanged?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                AppLog.Error(LogEvent.AutoStartRead, ex);
            }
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
    }
}
