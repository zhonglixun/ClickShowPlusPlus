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
            var silent = false;
            foreach (var arg in e.Args)
            {
                if (string.Equals(arg, "--silent", StringComparison.OrdinalIgnoreCase))
                {
                    silent = true;
                    break;
                }
            }
            // 单实例保护：双开会导致双重波纹与配置文件写入竞态
            _instanceMutex = new Mutex(true, "Local\\ClickShow.SingleInstance", out var createdNew);
            _ownsMutex = createdNew;
            if (!createdNew)
            {
                // 已有实例在运行：通知它显示设置窗口，然后本进程退出
                if (!silent)
                {
                    try
                    {
                        using var signal = EventWaitHandle.OpenExisting("Local\\ClickShow.ShowSettings");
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
            _showSettings = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\ClickShow.ShowSettings");
            _runtime = new ClickShowRuntime();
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
            _runtime.Start();
            if (!string.IsNullOrEmpty(notice))
                _runtime.ShowBalloon(notice, Hardcodet.Wpf.TaskbarNotification.BalloonIcon.Warning);
            if (!silent)
            {
                ShowSettingsWindow(false);
            }

            _wakeRegistration = ThreadPool.RegisterWaitForSingleObject(_showSettings, (_, _) =>
                Dispatcher.InvokeAsync(() => ShowSettingsWindow(false)), null, Timeout.Infinite, false);
        }

        private RegisteredWaitHandle _wakeRegistration;
        private Mutex _instanceMutex;

        private void OnThemeChanged()
        {
            Dispatcher.InvokeAsync(() =>
            {
                if (_runtime == null) return;
                if (_uiThemeMode == UiThemeMode.System) ApplyTheme(ThemeWatcher.IsLightTheme);
                if (_runtime.Setting.ProfileMode == ProfileMode.System || _uiThemeMode == UiThemeMode.System)
                    _runtime.ApplySettings();
                _settingsWindow?.OnSystemThemeChanged();
            });
        }
        private bool _ownsMutex;
        private EventWaitHandle _showSettings;
        private ClickShowRuntime _runtime;
        private MainWindow _settingsWindow;
        private ClickShowRuntime.WhatsNewEventArgs _pendingWhatsNew;
        private UI.WhatsNewDialog _whatsNewDialog;
        private static string _accentCode = AccentPalette.DefaultKey;
        private static string _accentCustomColor = "#FF3B82F6";
        private static UiThemeMode _uiThemeMode = UiThemeMode.System;
        private static bool _isLightTheme = true;

        public static bool IsCurrentThemeLight => _isLightTheme;

        public static ClickShowRuntime Runtime => (Current as App)?._runtime;

        private void ShowSettingsWindow(bool showUpdate)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.InvokeAsync(() => ShowSettingsWindow(showUpdate));
                return;
            }

            if (_settingsWindow == null)
            {
                var window = new MainWindow(_runtime);
                _settingsWindow = window;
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
            var hover = Blend(accent, light ? Colors.Black : Colors.White, 0.14);
            var soft = Blend(accent, (Current.Resources["Bg"] as SolidColorBrush)?.Color ?? Colors.White, light ? 0.88 : 0.82);
            var fg = Luminance(accent) > 0.62 ? Colors.Black : Colors.White;

            Current.Resources["Accent"] = Frozen(accent);
            Current.Resources["AccentHover"] = Frozen(hover);
            Current.Resources["AccentSoft"] = Frozen(soft);
            Current.Resources["AccentForeground"] = Frozen(fg);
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

        private static Color Blend(Color a, Color b, double amountOfB)
        {
            byte Mix(byte x, byte y) => (byte)Math.Round(x * (1 - amountOfB) + y * amountOfB);
            return Color.FromRgb(Mix(a.R, b.R), Mix(a.G, b.G), Mix(a.B, b.B));
        }

        private static double Luminance(Color c)
        {
            return (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255.0;
        }

        private static SolidColorBrush Frozen(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }
    }
}
