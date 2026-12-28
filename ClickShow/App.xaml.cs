using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using ClickShow.Settings;
using ClickShow.Utility;

namespace ClickShow
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            AppLog.Info("Application startup.");
            DispatcherUnhandledException += (_, args) =>
                AppLog.Error("Unhandled dispatcher exception.", args.Exception);
            AppDomain.CurrentDomain.UnhandledException += (_, args) =>
                AppLog.Error(
                    "Unhandled application exception.",
                    args.ExceptionObject as Exception);
            TaskScheduler.UnobservedTaskException += (_, args) =>
            {
                AppLog.Error("Unobserved task exception.", args.Exception);
                args.SetObserved();
            };
            ToolTipCenterBehavior.Register();
            var silent = Array.Exists(e.Args, arg => string.Equals(arg, "--silent", StringComparison.OrdinalIgnoreCase));
            var previewOnly = Array.Exists(e.Args, arg => string.Equals(arg, "--preview-only", StringComparison.OrdinalIgnoreCase));
            if (previewOnly && !SettingsStore.IsIsolatedDataDirectory)
            {
                AppLog.Warn("A standalone preview requires an isolated settings directory.");
                Shutdown(2);
                return;
            }
            // 单实例保护：双开会导致双重波纹与配置文件写入竞态
            var instanceSuffix = SettingsStore.InstanceSuffix;
            _instanceMutex = new Mutex(true, "Local\\ClickShow.SingleInstance" + instanceSuffix, out var createdNew);
            _ownsMutex = createdNew;
            if (!createdNew)
            {
                // 已有实例在运行：通知它显示设置窗口，然后本进程退出
                if (!silent)
                {
                    try
                    {
                        using var signal = EventWaitHandle.OpenExisting("Local\\ClickShow.ShowSettings" + instanceSuffix);
                        signal.Set();
                    }
                    catch (Exception)
                    {
                    }
                }
                _instanceMutex.Dispose();
                _instanceMutex = null;
                Shutdown();
                return;
            }
            _showSettings = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\ClickShow.ShowSettings" + instanceSuffix);
            _runtime = new ClickShowRuntime();
            _notifications = new UI.NotificationCenter(
                () => _runtime?.Setting?.EnableNotifications != false && _runtime?.Presenting != true);
            _runtime.NoticeRequested += Runtime_NoticeRequested;
            var setting = _runtime.LoadSetting(out var notice);
            _accentCode = setting.AccentColor;
            _accentCustomColor = setting.CustomAccentColor;
            _uiThemeMode = setting.UiThemeMode;
            ApplyLanguage(Languages.Resolve(setting.Language));
            ApplyTheme(ResolveLightTheme());
            ThemeWatcher.ThemeChanged += OnThemeChanged;
            _runtime.ShowSettingsRequested += (_, _) =>
                Dispatcher.InvokeAsync(() => ShowSettingsWindow(false));
            _runtime.ShowUpdateSettingsRequested += (_, _) =>
                Dispatcher.InvokeAsync(() => ShowSettingsWindow(true));
            _runtime.WhatsNewAvailable += Runtime_WhatsNewAvailable;
            _runtime.ExitRequested += (_, _) =>
            {
                _settingsWindow?.Close();
                Shutdown();
            };
            // Keep the normal executable, DPI manifest and cursor recovery guard.
            // An isolated review owns its window only, not a second desktop hook.
            if (previewOnly) _runtime.StartPreviewOnly();
            else _runtime.Start();
            if (!string.IsNullOrEmpty(notice))
            {
                _notifications.Show(new AppNotice
                {
                    Severity = NoticeSeverity.Warning,
                    Title = TryFindResource("noticeTitleConfig") as string ?? "ClickShow++",
                    Body = notice,
                    DedupeKey = "startup-config"
                });
            }
            _wakeRegistration = ThreadPool.RegisterWaitForSingleObject(_showSettings, (_, _) =>
                Dispatcher.InvokeAsync(() => ShowSettingsWindow(false)), null, Timeout.Infinite, false);
            if (previewOnly || !silent)
            {
                ShowSettingsWindow(false);
            }
            if (previewOnly && _settingsWindow != null)
            {
                _settingsWindow.Closed += (_, _) => Shutdown();
                AppLog.Info($"Preview-only window opened (hook={_runtime.HookStarted}, tray={_runtime.TaskbarIcon != null}).");
            }
        }

        private RegisteredWaitHandle _wakeRegistration;
        private Mutex _instanceMutex;

        private void OnThemeChanged()
        {
            Dispatcher.InvokeAsync(() =>
            {
                if (_runtime == null) return;
                if (_uiThemeMode == UiThemeMode.System) ApplyTheme(ThemeWatcher.IsLightTheme);
                else WindowThemeChanged?.Invoke(); // Transparency and contrast also affect fixed themes.
                if (_runtime.Setting.ProfileMode == ProfileMode.System || _uiThemeMode == UiThemeMode.System)
                    _runtime.ApplySettings();
                _settingsWindow?.OnSystemThemeChanged();
            });
        }
        private bool _ownsMutex;
        private EventWaitHandle _showSettings;
        private ClickShowRuntime _runtime;
        private UI.NotificationCenter _notifications;
        private MainWindow _settingsWindow;
        private UI.OnboardingWindow _firstRunWindow;
        private ClickShowRuntime.WhatsNewEventArgs _pendingWhatsNew;
        private UI.WhatsNewDialog _whatsNewDialog;
        private static string _accentCode = AccentPalette.DefaultKey;
        private static string _accentCustomColor = "#FF3B82F6";
        private static UiThemeMode _uiThemeMode = UiThemeMode.System;
        private static bool _isLightTheme = true;

        public static bool IsCurrentThemeLight => _isLightTheme;
        internal static event Action WindowThemeChanged;

        public static ClickShowRuntime Runtime => (Current as App)?._runtime;

        private void Runtime_NoticeRequested(object sender, AppNotice notice)
        {
            if (notice == null)
            {
                return;
            }
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.InvokeAsync(() => _notifications?.Show(notice));
                return;
            }
            _notifications?.Show(notice);
        }

        private void ShowFirstRunOnboarding(AppSetting setting)
        {
            var next = setting;
            try
            {
                _firstRunWindow = new UI.OnboardingWindow(setting, true);
                if (_firstRunWindow.ShowDialog() == true)
                {
                    next = _firstRunWindow.ResultSetting ?? setting;
                }
            }
            catch (Exception ex)
            {
                AppLog.Warn("Failed to show onboarding window.", ex);
            }
            finally
            {
                _firstRunWindow = null;
            }

            if (_runtime == null || Dispatcher.HasShutdownStarted) return;
            next.OnboardingCompleted = true;
            next.LastNotifiedVersion = setting.LastNotifiedVersion;
            _accentCode = next.AccentColor;
            _accentCustomColor = next.CustomAccentColor;
            try
            {
                _runtime.ReplaceSetting(next);
                ApplyUiThemeMode(next.UiThemeMode);
                // The renderer captured the startup profile before the wizard opened.
                _runtime.ApplySettings();
                _runtime.SaveSettings();
            }
            catch (Exception ex)
            {
                AppLog.Warn("Failed to apply onboarding settings.", ex);
            }
        }

        private void ShowSettingsWindow(bool showUpdate)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.InvokeAsync(() => ShowSettingsWindow(showUpdate));
                return;
            }

            if (_runtime == null || Dispatcher.HasShutdownStarted) return;
            // --silent defers first run until a user actually opens the settings.
            // A second launch or a tray click during ShowDialog must not create another window.
            if (_firstRunWindow != null)
            {
                _firstRunWindow.Activate();
                return;
            }
            if (_settingsWindow == null)
            {
                if (!_runtime.Setting.OnboardingCompleted)
                {
                    ShowFirstRunOnboarding(_runtime.Setting);
                    if (_runtime == null || Dispatcher.HasShutdownStarted) return;
                }
                var window = new MainWindow(_runtime);
                _settingsWindow = window;
                MainWindow = window;
                window.InitializeSettingsView();
                window.Closed += (_, _) =>
                {
                    if (ReferenceEquals(_settingsWindow, window))
                    {
                        _settingsWindow = null;
                        MainWindow = null;
                    }
                };
            }
            _settingsWindow.ShowSettingsWindow();
            if (showUpdate)
            {
                _settingsWindow.ShowUpdateSettings();
            }
            if (_pendingWhatsNew != null)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(ShowPendingWhatsNew));
            }
        }

        private void Runtime_WhatsNewAvailable(object sender, ClickShowRuntime.WhatsNewEventArgs e)
        {
            Dispatcher.InvokeAsync(() =>
            {
                _pendingWhatsNew = e;
                if (_settingsWindow?.IsVisible == true)
                {
                    Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(ShowPendingWhatsNew));
                }
            });
        }

        private void ShowPendingWhatsNew()
        {
            if (_pendingWhatsNew == null || _whatsNewDialog != null
                || _settingsWindow?.IsVisible != true)
            {
                return;
            }

            var offer = _pendingWhatsNew;
            var content = offer.Highlights?.Resolve(
                _runtime.Setting?.Language ?? Languages.Resolve(null));
            if (content?.HasItems != true)
            {
                return;
            }

            _pendingWhatsNew = null;
            var dialog = new UI.WhatsNewDialog(offer.Version, offer.ReleasePage, content)
            {
                Owner = _settingsWindow
            };
            _whatsNewDialog = dialog;
            var completed = false;
            try
            {
                dialog.ShowDialog();
                completed = true;
            }
            catch (Exception ex)
            {
                AppLog.Warn("Failed to show what's new dialog.", ex);
                _pendingWhatsNew = offer;
            }
            finally
            {
                if (ReferenceEquals(_whatsNewDialog, dialog))
                {
                    _whatsNewDialog = null;
                }
            }
            if (completed)
            {
                _runtime.MarkWhatsNewShown(offer.Version);
                if (_pendingWhatsNew != null && _settingsWindow?.IsVisible == true)
                {
                    Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(ShowPendingWhatsNew));
                }
            }
        }

        public static void ApplyUiThemeMode(UiThemeMode mode)
        {
            _uiThemeMode = mode;
            ApplyTheme(ResolveLightTheme());
        }

        private static bool ResolveLightTheme()
        {
            return _uiThemeMode switch
            {
                UiThemeMode.Light => true,
                UiThemeMode.Dark => false,
                _ => ThemeWatcher.IsLightTheme
            };
        }

        protected override void OnExit(ExitEventArgs e)
        {
            AppLog.Info("Application exit.");
            ThemeWatcher.ThemeChanged -= OnThemeChanged;
            _wakeRegistration?.Unregister(null);
            if (_runtime != null)
            {
                _runtime.NoticeRequested -= Runtime_NoticeRequested;
            }
            _notifications?.Dispose();
            _notifications = null;
            _runtime?.Dispose();
            _runtime = null;
            // 只有创建并持有互斥量的实例才能释放；副实例释放会抛异常
            if (_ownsMutex && _instanceMutex != null)
            {
                try
                {
                    _instanceMutex.ReleaseMutex();
                }
                catch (ApplicationException)
                {
                }
            }
            _instanceMutex?.Dispose();
            _instanceMutex = null;
            _showSettings?.Dispose();
            _showSettings = null;
            base.OnExit(e);
        }

        public static void ApplyLanguage(string code)
        {
            var lang = new ResourceDictionary { Source = new Uri($"Languages/{code}.xaml", UriKind.Relative) };
            var dicts = Current.Resources.MergedDictionaries;
            if (dicts.Count > 0)
            {
                dicts[0] = lang;
            }
            else
            {
                dicts.Insert(0, lang);
            }
        }

        public static void ApplyTheme(bool light)
        {
            _isLightTheme = light;
            var theme = new ResourceDictionary { Source = new Uri($"Themes/{(light ? "Light" : "Dark")}.xaml", UriKind.Relative) };
            foreach (var preset in AccentPalette.All)
                theme["Swatch." + preset.Key] = Frozen(light ? preset.Light : preset.Dark);
            var dicts = Current.Resources.MergedDictionaries;
            if (dicts.Count >= 2)
            {
                dicts[1] = theme;
            }
            else
            {
                dicts.Add(theme);
            }
            ApplyAccentPreset(_accentCode, light, _accentCustomColor);
            WindowThemeChanged?.Invoke();
        }

        /// <summary>应用用户选择的强调色预设。</summary>
        public static void ApplyAccentPreset(string code, bool light, string customColor = null)
        {
            _accentCode = AccentPalette.IsKnown(code)
                ? string.Equals(code, AccentPalette.CustomKey, StringComparison.OrdinalIgnoreCase)
                    ? AccentPalette.CustomKey
                    : code
                : AccentPalette.DefaultKey;
            if (!string.IsNullOrWhiteSpace(customColor))
            {
                _accentCustomColor = customColor;
            }

            var accent = _accentCode == AccentPalette.CustomKey
                ? ParseAccentColor(_accentCustomColor, light)
                : light
                    ? AccentPalette.Find(_accentCode).Light
                    : AccentPalette.Find(_accentCode).Dark;
            var bg = (Current.Resources["Bg"] as SolidColorBrush)?.Color ?? (light ? Colors.White : Colors.Black);
            var face = (Current.Resources["ControlFace"] as SolidColorBrush)?.Color ?? bg;
            var palette = AccentPalette.ForInterface(accent, bg, face, light);

            Current.Resources["Accent"] = Frozen(accent);
            Current.Resources["AccentControl"] = Frozen(palette.Control);
            Current.Resources["AccentAction"] = Frozen(palette.Action);
            Current.Resources["AccentInk"] = Frozen(palette.Ink);
            Current.Resources["AccentWash"] = Frozen(palette.Wash);
            Current.Resources["AccentHover"] = Frozen(palette.Hover);
            Current.Resources["AccentSoft"] = Frozen(palette.Soft);
        }

        private static Color ParseAccentColor(string value, bool light)
        {
            try
            {
                var color = (Color)ColorConverter.ConvertFromString(value);
                return Color.FromRgb(color.R, color.G, color.B);
            }
            catch
            {
                var fallback = AccentPalette.Find(AccentPalette.DefaultKey);
                return light ? fallback.Light : fallback.Dark;
            }
        }

        private static SolidColorBrush Frozen(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }
    }
}
