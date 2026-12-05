using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using ClickShow.Settings;
using ClickShow.Utility;
using Microsoft.Win32;
using System.Windows.Forms;
using Brush = System.Windows.Media.Brush;
using Exception = System.Exception;
using MessageBox = System.Windows.MessageBox;
using MouseEventArgs = System.Windows.Forms.MouseEventArgs;
using MouseButtonState = ClickShow.Entities.MouseButtonState;
using ProcessEntry = ClickShow.Entities.ProcessEntry;
using Point = System.Drawing.Point;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using RadioButton = System.Windows.Controls.RadioButton;
using Button = System.Windows.Controls.Button;
using TextBox = System.Windows.Controls.TextBox;

namespace ClickShow
{
    public sealed class FrameRateOption : INotifyPropertyChanged
    {
        private string _display;

        public FrameRateOption(int value, string display)
        {
            Value = value;
            _display = display;
        }

        public int Value { get; }
        public string Display
        {
            get => _display;
            set
            {
                if (_display == value)
                {
                    return;
                }
                _display = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Display)));
            }
        }

        public override string ToString()
        {
            return Display;
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    public sealed class ScrollColorModeOption
    {
        public ScrollColorModeOption(string value, string display)
        {
            Value = value;
            Display = display;
        }

        public string Value { get; }
        public string Display { get; }

        public override string ToString()
        {
            return Display;
        }
    }

    /// <summary>
    /// 单窗口设置界面 + 特效调度。
    /// </summary>
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        private const long UP_SHOW_DISTANCE = 200;  //移动超过多少像素后显示抬起特效
        private const long UP_TICKS_DELTA = 500;   //长按多久后抬起显示抬起特效
        private const int HOLD_FEEDBACK_DELAY_MS = 300; //按住多久后出现提示环
        private const int HOLD_FEEDBACK_MOVE_DISTANCE = 16; //拖动超过多少像素后立即出现提示环
        private const int HOLD_FEEDBACK_MIN_VISIBLE_MS = 100; //按住环至少显示多久，短于此值仍按普通点击处理

        private MouseHook.MouseHook _mouseHook;
        private readonly IList<ClickIndicator> _clickIndicators = new List<ClickIndicator>();
        private readonly IDictionary<MouseButtons, ClickIndicator> _holdIndicators =
            new Dictionary<MouseButtons, ClickIndicator>();
        private readonly IDictionary<MouseButtons, int> _holdIndicatorSizes =
            new Dictionary<MouseButtons, int>();
        private readonly IDictionary<MouseButtons, IntPtr> _holdMonitorHandles =
            new Dictionary<MouseButtons, IntPtr>();
        private readonly IDictionary<MouseButtons, int> _holdFrameRates =
            new Dictionary<MouseButtons, int>();
        private DispatcherTimer _holdWatchdog;
        private ObservableCollection<FrameRateOption> _frameRateOptions;
        private HoverDot _hoverDot = null;
        private System.Windows.Forms.NotifyIcon _notifyIcon = null;
        private DebounceDispatcher _settingDebounceDispatcher;
        private bool _suppressRadioEvents;
        private bool _suppressScrollColorEvents;
        private bool _suppressHexSync;
        private volatile bool _captureArmed;
        private CaptureOverlay _captureOverlay;
        private bool _trayPauseRipples;
        private bool _forceClose;
        private System.Windows.Controls.MenuItem _openSettingsMenuItem;
        private System.Windows.Controls.MenuItem _pauseMenuItem;
        private System.Windows.Controls.MenuItem _hoverDotMenuItem;
        private System.Windows.Controls.MenuItem _exitMenuItem;
        private System.Windows.Controls.MenuItem _updateMenuItem;
        private System.Windows.Controls.Separator _updateMenuSeparator;
        private System.Windows.Controls.ContextMenu _trayMenu;
        private Version _updateAvailable;
        private string _updateUrl;
        private string _updateAssetUrl;
        private string _updateAssetName;
        private string _updateAssetDigest;
        private long _updateAssetSize;
        private bool _isDownloading;
        private bool _balloonOpensUpdateSettings;
        // idle / found / downloading / downloadFailed / verifyFailed / latest / checkFailed
        private string _updateStatus = "idle";
        private string _updateTag = "";
        private int _lastHoverX = int.MinValue;
        private int _lastHoverY = int.MinValue;
        private int _hoverPending;
        private CancellationTokenSource _previewHoldCancellation;
        private System.Windows.Shapes.Ellipse _previewHoldRing;
        private ScaleTransform _previewHoldScale;
        private MouseButtons _previewHoldButton;
        private System.Windows.Point _previewHoldPoint;
        private System.Windows.Point _previewDownPoint;
        private long _previewDownTimeTicks;
        private bool _previewHoldFinishing;
        private PreviewOverlayWindow _previewOverlay;
        private static readonly HttpClient UpdateHttpClient = new();
        private const string ReleasesPageUrl = "https://github.com/zhonglixun/ClickShowPlusPlus/releases";
        private static readonly string OwnProcessExe = (Process.GetCurrentProcess().ProcessName + ".exe").ToLowerInvariant();
        private const int MaxNotifyIconTextLength = 127;

        private readonly IDictionary<MouseButtons, Brush> _buttonBrushes =
            new Dictionary<MouseButtons, Brush>()
            {
                {MouseButtons.None, System.Windows.Media.Brushes.Black},
                {MouseButtons.Left, System.Windows.Media.Brushes.DodgerBlue},
                {MouseButtons.Middle, System.Windows.Media.Brushes.Green},
                {MouseButtons.Right, System.Windows.Media.Brushes.OrangeRed},
                {MouseButtons.XButton1, System.Windows.Media.Brushes.Gray},
                {MouseButtons.XButton2, System.Windows.Media.Brushes.BlueViolet},
            };
        private ScrollDirectionIndicator _scrollDirectionIndicator;

        private readonly IDictionary<MouseButtons, MouseButtonState> _buttonStates =
            new Dictionary<MouseButtons, MouseButtonState>()
            {
                {MouseButtons.Left, new MouseButtonState()},
                {MouseButtons.Middle, new MouseButtonState()},
                {MouseButtons.Right, new MouseButtonState()},
                {MouseButtons.XButton1, new MouseButtonState()},
                {MouseButtons.XButton2, new MouseButtonState()},
            };

        private AppSetting _setting;
        private AppearanceSetting _editing;
        private string _editingKey = "Light";
        private string _currentSectionKey = "Appearance";
        private ObservableCollection<ProcessEntry> _processList = new ObservableCollection<ProcessEntry>();
        private bool _autoStart;

        public AppSetting Setting
        {
            get => _setting;
            private set { _setting = value; OnPropertyChanged(nameof(Setting)); OnPropertyChanged(nameof(Editing)); }
        }

        /// <summary>当前正在编辑的外观套（浅色/深色）。</summary>
        public AppearanceSetting Editing
        {
            get => _editing;
            private set
            {
                _editing = value;
                OnPropertyChanged(nameof(Editing));
                OnPropertyChanged(nameof(HoverDotSidebarLabel));
                OnPropertyChanged(nameof(EditingProfileLabel));
                OnPropertyChanged(nameof(EditingProfileShortLabel));
                OnPropertyChanged(nameof(ScrollFeedbackBrush));
            }
        }

        public string CurrentSectionLabel =>
            _currentSectionKey == "Silence" ? L("secSilence")
            : _currentSectionKey == "General" ? L("secGeneral")
            : L("navAppearance");

        public string HoverDotSidebarLabel => L("secHoverDot");

        public string EditingProfileLabel => L("editingLabel");

        public string EditingProfileShortLabel => _editingKey == "Dark" ? L("editDark") : L("editLight");

        public Brush ScrollFeedbackBrush => ResolveScrollFeedbackBrush(Editing);

        private static Brush ResolveScrollFeedbackBrush(AppearanceSetting appearance)
        {
            if (appearance == null)
            {
                return Brushes.DodgerBlue;
            }

            if (string.Equals(
                    appearance.ScrollFeedbackColorMode,
                    "Custom",
                    StringComparison.OrdinalIgnoreCase))
            {
                return TryCreateBrush(appearance.ScrollFeedbackColor) ?? Brushes.DodgerBlue;
            }

            if (Enum.TryParse<MouseButtons>(
                    appearance.ScrollFeedbackColorMode,
                    true,
                    out var button)
                && appearance.MouseButtonSettings.TryGetValue(button, out var setting))
            {
                return TryCreateBrush(setting.Color) ?? Brushes.DodgerBlue;
            }

            return Brushes.DodgerBlue;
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

        private static string ResolveScrollFeedbackColorHex(AppearanceSetting appearance)
        {
            if (appearance == null)
            {
                return "#FF1E90FF";
            }

            if (string.Equals(
                    appearance.ScrollFeedbackColorMode,
                    "Custom",
                    StringComparison.OrdinalIgnoreCase)
                && TryCreateBrush(appearance.ScrollFeedbackColor) is SolidColorBrush customBrush)
            {
                return customBrush.Color.ToArgb();
            }

            if (Enum.TryParse<MouseButtons>(
                    appearance.ScrollFeedbackColorMode,
                    true,
                    out var button)
                && appearance.MouseButtonSettings.TryGetValue(button, out var setting)
                && TryCreateBrush(setting.Color) is SolidColorBrush buttonBrush)
            {
                return buttonBrush.Color.ToArgb();
            }

            return "#FF1E90FF";
        }

        public ObservableCollection<FrameRateOption> FrameRateOptions
        {
            get
            {
                if (_frameRateOptions == null)
                {
                    _frameRateOptions = new ObservableCollection<FrameRateOption>
                    {
                        new FrameRateOption(0, L("frameRateAuto")),
                        new FrameRateOption(30, "30 fps"),
                        new FrameRateOption(60, "60 fps"),
                        new FrameRateOption(90, "90 fps"),
                        new FrameRateOption(120, "120 fps")
                    };
                }
                return _frameRateOptions;
            }
        }

        private void UpdateFrameRateOptionLabels()
        {
            if (FrameRateOptions.Count > 0)
            {
                FrameRateOptions[0].Display = L("frameRateAuto");
            }
        }

        private void SetAccentSelection()
        {
            if (Setting == null)
            {
                return;
            }

            var selected = string.Equals(
                    Setting.AccentColor,
                    AccentPalette.CustomKey,
                    StringComparison.OrdinalIgnoreCase)
                ? AccentPalette.CustomKey
                : AccentPalette.Find(Setting.AccentColor).Key;
            var radios = new[]
            {
                AccentTechBlue,
                AccentIndigo,
                AccentSky,
                AccentViolet,
                AccentCoral,
                AccentEmerald,
                AccentAmber,
                AccentRose,
                AccentCustom
            };
            _suppressRadioEvents = true;
            foreach (var radio in radios)
            {
                radio.IsChecked = string.Equals((string)radio.Tag, selected, StringComparison.OrdinalIgnoreCase);
            }
            _suppressRadioEvents = false;
        }

        private void RefreshScrollColorModeOptions()
        {
            if (ScrollColorModeCombo == null || Editing == null)
            {
                return;
            }

            var selected = Editing.ScrollFeedbackColorMode;
            _suppressScrollColorEvents = true;
            ScrollColorModeCombo.ItemsSource = new[]
            {
                new ScrollColorModeOption(
                    "Left",
                    string.Format(L("scrollColorFollowFormat"), L("tileLeft"))),
                new ScrollColorModeOption(
                    "Middle",
                    string.Format(L("scrollColorFollowFormat"), L("tileMiddle"))),
                new ScrollColorModeOption(
                    "Right",
                    string.Format(L("scrollColorFollowFormat"), L("tileRight"))),
                new ScrollColorModeOption(
                    "XButton1",
                    string.Format(L("scrollColorFollowFormat"), "X1")),
                new ScrollColorModeOption(
                    "XButton2",
                    string.Format(L("scrollColorFollowFormat"), "X2")),
                new ScrollColorModeOption("Custom", L("presetCustom"))
            };
            ScrollColorModeCombo.SelectedValue = selected;
            if (ScrollColorModeCombo.SelectedIndex < 0)
            {
                ScrollColorModeCombo.SelectedValue = "Left";
            }
            _suppressScrollColorEvents = false;
        }

        private void ScrollColorModeCombo_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (_suppressScrollColorEvents
                || Editing == null
                || ScrollColorModeCombo.SelectedItem is not ScrollColorModeOption option)
            {
                return;
            }

            if (option.Value == "Custom" && !PickScrollFeedbackColor())
            {
                _suppressScrollColorEvents = true;
                ScrollColorModeCombo.SelectedValue = Editing.ScrollFeedbackColorMode;
                _suppressScrollColorEvents = false;
                return;
            }

            Editing.ScrollFeedbackColorMode = option.Value;
            OnPropertyChanged(nameof(ScrollFeedbackBrush));
            SaveSettings();
        }

        private void ScrollColorSwatch_Click(object sender, RoutedEventArgs e)
        {
            if (Editing == null || !PickScrollFeedbackColor())
            {
                return;
            }

            Editing.ScrollFeedbackColorMode = "Custom";
            RefreshScrollColorModeOptions();
            OnPropertyChanged(nameof(ScrollFeedbackBrush));
            SaveSettings();
        }

        private bool PickScrollFeedbackColor()
        {
            var dialog = new ClickShow.UI.ColorPickerDialog(
                ResolveScrollFeedbackColorHex(Editing))
            {
                Owner = this
            };
            if (dialog.ShowDialog() != true)
            {
                return false;
            }

            Editing.ScrollFeedbackColor = dialog.SelectedColorHex;
            return true;
        }

        private void SetUiThemeSelection()
        {
            if (Setting == null)
            {
                return;
            }

            var selected = Setting.UiThemeMode;
            var radios = new[] { UiThemeSystem, UiThemeLight, UiThemeDark };
            _suppressRadioEvents = true;
            foreach (var radio in radios)
            {
                radio.IsChecked = string.Equals(
                    (string)radio.Tag,
                    selected.ToString(),
                    StringComparison.OrdinalIgnoreCase);
            }
            _suppressRadioEvents = false;
        }

        private void UiThemeRadio_Checked(object sender, RoutedEventArgs e)
        {
            if (_suppressRadioEvents || Setting == null)
            {
                return;
            }

            var tag = (string)((RadioButton)sender).Tag;
            if (!Enum.TryParse(tag, out UiThemeMode mode) || Setting.UiThemeMode == mode)
            {
                return;
            }

            Setting.UiThemeMode = mode;
            App.ApplyUiThemeMode(mode);
            ApplyTitleBarTheme();
            SaveSettings();
        }

        private void AccentRadio_Checked(object sender, RoutedEventArgs e)
        {
            if (_suppressRadioEvents || Setting == null)
            {
                return;
            }

            var code = (string)((RadioButton)sender).Tag;
            if (string.Equals(Setting.AccentColor, code, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            Setting.AccentColor = code;
            App.ApplyAccentPreset(code, App.IsCurrentThemeLight, Setting.CustomAccentColor);
            SaveSettings();
        }

        private void AccentCustom_Click(object sender, RoutedEventArgs e)
        {
            if (Setting == null)
            {
                return;
            }

            var dialog = new ClickShow.UI.ColorPickerDialog(Setting.CustomAccentColor)
            {
                Owner = this
            };
            if (dialog.ShowDialog() != true)
            {
                SetAccentSelection();
                return;
            }

            Setting.CustomAccentColor = dialog.SelectedColorHex;
            Setting.AccentColor = AccentPalette.CustomKey;
            App.ApplyAccentPreset(
                Setting.AccentColor,
                App.IsCurrentThemeLight,
                Setting.CustomAccentColor);
            SetAccentSelection();
            SaveSettings();
        }

        public ObservableCollection<ProcessEntry> ProcessList
        {
            get => _processList;
            private set { _processList = value; OnPropertyChanged(nameof(ProcessList)); }
        }

        /// <summary>开机自启（注册表）。</summary>
        public bool AutoStart
        {
            get => _autoStart;
            set
            {
                _autoStart = value;
                SaveAutoStart();
                OnPropertyChanged(nameof(AutoStart));
            }
        }

        public MainWindow()
        {
            InitializeComponent();
            // 自绘标题栏后窗口要能真正最大化，这里只限制初始尺寸，不再限制最大尺寸
            ApplyResponsiveMinimumSize();
            Height = Math.Min(800, Math.Max(MinHeight, SystemParameters.WorkArea.Height - 60));
            Width = Math.Min(1120, Math.Max(MinWidth, SystemParameters.WorkArea.Width - 60));
            DataContext = this;
            SourceInitialized += OnSourceInitialized;
            Closing += OnClosing;
            Closed += OnClosed;
            StateChanged += OnStateChanged;
            _holdWatchdog = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromMilliseconds(100)
            };
            _holdWatchdog.Tick += HoldWatchdog_Tick;
            _holdWatchdog.Start();
            // 静默启动时设置窗口不会 Show；WPF ContextMenu 作为托盘菜单的
            // PlacementTarget 仍需要一个有效 HWND，否则冷启动后的首次右键
            // 可能没有可见反应。这里只创建隐藏句柄，不显示窗口。
            new WindowInteropHelper(this).EnsureHandle();
            CreateNotifyIcon();
        }

        /// <summary>取当前语言的文案，找不到键时回退键名。</summary>
        private string L(string key)
        {
            return TryFindResource(key) as string ?? key;
        }

        #region 加载/保存

        /// <summary>启动后端（配置/托盘/钩子）。窗口保持隐藏，仅托盘常驻。</summary>
        public void StartBackend()
        {
            LoadSetting();
            ApplyStoredWindowSize();
            LoadAutoStartStatus();
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            RefreshLocalizedChrome();
            VersionText.Text = $"v{version.ToString(3)}";
            SidebarVersion.Text = "v" + version.ToString(3);
            ApplyUpdateTexts();
            RefreshScrollColorModeOptions();
            ApplySettings();

            _mouseHook = new MouseHook.MouseHook();
            _mouseHook.MouseDown += MouseHookOnMouseDown;
            _mouseHook.MouseMove += MouseHookOnMouseMove;
            _mouseHook.MouseUp += MouseHookOnMouseUp;
            _mouseHook.MouseWheel += MouseHookOnMouseWheel;
            _mouseHook.MouseHWheel += MouseHookOnMouseHWheel;
            _mouseHook.Start();
            RefreshTrayTooltip();
            if (!_mouseHook.IsStarted)
            {
                _notifyIcon.ShowBalloonTip(4000, "ClickShow", L("hookFailed"), System.Windows.Forms.ToolTipIcon.Error);
            }

            Task.Run(async () =>
            {
                await Task.Delay(1000 * 10);
                Dispatcher.Invoke(() => BeginUpdateCheck());
            });
        }

        /// <summary>有有效历史尺寸时恢复；首次运行才使用适合当前工作区的默认大小。</summary>
        private void ApplyStoredWindowSize()
        {
            var work = SystemParameters.WorkArea;
            ApplyResponsiveMinimumSize(work);
            var maxWidth = Math.Max(MinWidth, work.Width - 24);
            var maxHeight = Math.Max(MinHeight, work.Height - 24);
            var defaultWidth = Math.Min(1120, Math.Max(MinWidth, work.Width - 60));
            var defaultHeight = Math.Min(800, Math.Max(MinHeight, work.Height - 60));
            var hasSavedWidth = Setting.WindowWidth > 0;
            var hasSavedHeight = Setting.WindowHeight > 0;

            Width = hasSavedWidth
                ? Math.Min(Math.Max(Setting.WindowWidth, MinWidth), maxWidth)
                : defaultWidth;
            Height = hasSavedHeight
                ? Math.Min(Math.Max(Setting.WindowHeight, MinHeight), maxHeight)
                : defaultHeight;
        }

        /// <summary>
        /// 保持常规桌面下的设计尺寸，但在高缩放或小工作区上降低硬下限，
        /// 避免窗口最小尺寸反而大于可用桌面而导致标题栏或按钮被裁掉。
        /// </summary>
        private void ApplyResponsiveMinimumSize()
        {
            ApplyResponsiveMinimumSize(SystemParameters.WorkArea);
        }

        private void ApplyResponsiveMinimumSize(Rect work)
        {
            MinWidth = Math.Min(960, Math.Max(640, work.Width - 24));
            MinHeight = Math.Min(640, Math.Max(480, work.Height - 24));
        }

        private void CaptureWindowSize()
        {
            if (Setting == null || !IsLoaded || ActualWidth <= 0 || ActualHeight <= 0)
            {
                return;
            }

            var bounds = WindowState == WindowState.Normal
                ? new Rect(Left, Top, ActualWidth, ActualHeight)
                : RestoreBounds;
            if (bounds.Width < MinWidth || bounds.Height < MinHeight)
            {
                return;
            }

            Setting.WindowWidth = bounds.Width;
            Setting.WindowHeight = bounds.Height;
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            if (PresentationSource.FromVisual(this) is HwndSource source)
            {
                source.AddHook(WndProc);
                source.CompositionTarget.BackgroundColor = Colors.Transparent;
            }
            ApplyTitleBarTheme();
            ThemeWatcher.ThemeChanged += OnSystemThemeChanged;
        }

        protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
        {
            base.OnDpiChanged(oldDpi, newDpi);
            // 跨显示器后重新应用 Mica/圆角，WPF 内容本身按 DIP 自动重排。
            Dispatcher.BeginInvoke(new Action(ApplyTitleBarTheme));
        }

        private const int WM_GETMINMAXINFO = 0x0024;

        [StructLayout(LayoutKind.Sequential)]
        private struct NATIVE_RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out NATIVE_RECT rect);

        [StructLayout(LayoutKind.Sequential)]
        private struct MI_RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MI_POINT
        {
            public int X, Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MONITORINFO
        {
            public int cbSize;
            public MI_RECT rcMonitor;
            public MI_RECT rcWork;
            public uint dwFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MINMAXINFO
        {
            public MI_POINT ptReserved;
            public MI_POINT ptMaxSize;
            public MI_POINT ptMaxPosition;
            public MI_POINT ptMinTrackSize;
            public MI_POINT ptMaxTrackSize;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

        [DllImport("user32.dll")]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO info);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int index);

        private const int SM_CXSIZEFRAME = 32;
        private const int SM_CYSIZEFRAME = 33;
        private const int SM_CXPADDEDBORDER = 92;

        /// <summary>无边框窗口最大化时贴合工作区，避免盖住任务栏或超出屏幕。</summary>
        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg != WM_GETMINMAXINFO)
            {
                return IntPtr.Zero;
            }
            var mmi = Marshal.PtrToStructure<MINMAXINFO>(lParam);
            var monitor = MonitorFromWindow(hwnd, 2);
            var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
            if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info))
            {
                // 窗口自带一圈不可见缩放宽限框，最大化时按框厚外扩，客户区才能正好铺满工作区
                var frame = GetSystemMetrics(SM_CXSIZEFRAME) + GetSystemMetrics(SM_CXPADDEDBORDER);
                mmi.ptMaxPosition.X = Math.Abs(info.rcWork.Left - info.rcMonitor.Left) - frame;
                mmi.ptMaxPosition.Y = Math.Abs(info.rcWork.Top - info.rcMonitor.Top) - frame;
                mmi.ptMaxSize.X = Math.Abs(info.rcWork.Right - info.rcWork.Left) + frame * 2;
                mmi.ptMaxSize.Y = Math.Abs(info.rcWork.Bottom - info.rcWork.Top) + frame * 2;
                mmi.ptMaxTrackSize.X = mmi.ptMaxSize.X;
                mmi.ptMaxTrackSize.Y = mmi.ptMaxSize.Y;
                Marshal.StructureToPtr(mmi, lParam, true);
                handled = true;
            }
            return IntPtr.Zero;
        }

        private void OnSystemThemeChanged()
        {
            Dispatcher.Invoke(() => ApplyTitleBarTheme());
        }

        private void ApplyTitleBarTheme()
        {
            var dark = !App.IsCurrentThemeLight;
            DwmHelper.ApplyDarkTitleBar(this, dark);
            DwmHelper.ApplyRoundedCorners(this);
            var mica = DwmHelper.TryApplyMica(this, dark);
            if (MicaFallback != null)
            {
                MicaFallback.Visibility = mica ? Visibility.Collapsed : Visibility.Visible;
            }
            RefreshTrayTooltip();
        }

        private void LoadSetting()
        {
            var setting = SettingsStore.Load(out var notice);
            if (!string.IsNullOrEmpty(notice))
            {
                _notifyIcon.ShowBalloonTip(3000, "ClickShow", notice, System.Windows.Forms.ToolTipIcon.Warning);
            }
            if (string.IsNullOrEmpty(setting.Language))
            {
                // 首次启动：按系统语言解析并固化
                setting.Language = Languages.Resolve(null);
            }
            ReplaceSetting(setting);
            BindSetting();
        }

        private void HookSettingEvents(AppSetting setting)
        {
            setting.PropertyChanged += OnSettingsPropertyChanged;
            foreach (var appearance in new[] { setting.Light, setting.Dark })
            {
                appearance.PropertyChanged += OnSettingsPropertyChanged;
                foreach (var bs in appearance.MouseButtonSettings.Values)
                {
                    bs.PropertyChanged += OnSettingsPropertyChanged;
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
                foreach (var bs in appearance.MouseButtonSettings.Values)
                {
                    bs.PropertyChanged -= OnSettingsPropertyChanged;
                }
            }
        }

        /// <summary>统一替换设置对象，确保旧对象的 PropertyChanged 订阅被释放。</summary>
        private void ReplaceSetting(AppSetting next)
        {
            if (next == null || ReferenceEquals(Setting, next))
            {
                return;
            }

            UnhookSettingEvents(Setting);
            Setting = next;
            HookSettingEvents(next);
        }

        private void OnSettingsPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            OnSettingPropertyChanged();
        }

        private void OnSettingPropertyChanged()
        {
            if (_settingDebounceDispatcher == null)
            {
                _settingDebounceDispatcher = new DebounceDispatcher();
            }
            _settingDebounceDispatcher.Debounce(100, o =>
            {
                SaveSettings();
                ApplySettings();
            });
        }

        /// <summary>把当前 Setting 绑定到界面（切套/导入/重置后调用）。</summary>
        private void BindSetting()
        {
            _suppressRadioEvents = true;
            ModeSystemRadio.IsChecked = Setting.ProfileMode == ProfileMode.System;
            ModeLightRadio.IsChecked = Setting.ProfileMode == ProfileMode.Light;
            ModeDarkRadio.IsChecked = Setting.ProfileMode == ProfileMode.Dark;
            _suppressRadioEvents = false;

            ProcessList = new ObservableCollection<ProcessEntry>(
                Setting.SilentProcesses.Select(name =>
                    new ProcessEntry(name, ProcessIconResolver.Resolve(name))));
            _editingKey = TargetEditingKeyForMode();
            EditLightRadio.IsChecked = _editingKey == "Light";
            EditDarkRadio.IsChecked = _editingKey == "Dark";
            Editing = _editingKey == "Dark" ? Setting.Dark : Setting.Light;
            RefreshScrollColorModeOptions();
            SetAccentSelection();
            SetUiThemeSelection();
            App.ApplyUiThemeMode(Setting.UiThemeMode);
            if (FrameRateCombo != null)
            {
                FrameRateCombo.SelectedValue = Setting.FrameRate;
                if (FrameRateCombo.SelectedIndex < 0)
                {
                    FrameRateCombo.SelectedIndex = 0;
                }
            }
            SyncAllHexBoxes();
            SetEasingSelection();
            SetPresetSelection();
            RipplesSwitch.IsChecked = !_trayPauseRipples;
            LanguageCombo.ItemsSource = Languages.NativeNames.Select(pair => pair.Value).ToList();
            LanguageCombo.SelectedIndex = Math.Max(0, Languages.NativeNames.FindIndex(pair => pair.Key == Setting.Language));
            OnPropertyChanged(nameof(Setting));
        }

        private void LanguageCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (Setting == null)
            {
                return;
            }
            if (LanguageCombo.SelectedIndex < 0 || LanguageCombo.SelectedIndex >= Languages.NativeNames.Count)
            {
                return;
            }
            var code = Languages.NativeNames[LanguageCombo.SelectedIndex].Key;
            if (code == Setting.Language)
            {
                return;
            }
            Setting.Language = code;
            App.ApplyLanguage(code);
            RefreshLocalizedChrome();
            OnPropertyChanged(nameof(CurrentSectionLabel));
            OnPropertyChanged(nameof(HoverDotSidebarLabel));
            OnPropertyChanged(nameof(EditingProfileLabel));
            OnPropertyChanged(nameof(EditingProfileShortLabel));
            UpdateFrameRateOptionLabels();
            RefreshScrollColorModeOptions();
            RefreshTransientLocalizedTexts();
            SetEasingSelection();
            SetPresetSelection();
            ApplyUpdateTexts();
            SaveSettings();
        }

        /// <summary>刷新由代码即时生成、不会随 DynamicResource 自动更新的错误提示。</summary>
        private void RefreshTransientLocalizedTexts()
        {
            if (HexError != null && HexError.Visibility == Visibility.Visible)
            {
                HexError.Text = L("invalidHex");
            }
            foreach (var box in new[] { HexLeft, HexMiddle, HexRight, HexX1, HexX2, HexDot })
            {
                if (box?.ToolTip is string)
                {
                    box.ToolTip = L("invalidHex");
                }
            }

            if (ProcessMessage != null)
            {
                ProcessMessage.Visibility = Visibility.Collapsed;
            }
        }

        /// <summary>语言切换后同步窗口标题与托盘菜单这些非绑定文案。</summary>
        private void RefreshLocalizedChrome()
        {
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            Title = $"ClickShow++ {L("settingsTitle")} {version.ToString(3)}";

            if (_notifyIcon != null)
            {
                _notifyIcon.BalloonTipText = "ClickShow++\n" + L("trayBalloon");
            }
            if (_openSettingsMenuItem != null)
            {
                _openSettingsMenuItem.Header = L("trayOpenSettings");
            }
            if (_pauseMenuItem != null)
            {
                _pauseMenuItem.Header = L("showRipples");
            }
            if (_hoverDotMenuItem != null)
            {
                _hoverDotMenuItem.Header = L("secHoverDot");
            }
            if (_exitMenuItem != null)
            {
                _exitMenuItem.Header = L("trayExit");
            }
            RefreshTrayTooltip();
        }

        private void SetEasingSelection()
        {
            if (Editing == null)
            {
                return;
            }
            var map = new Dictionary<string, RadioButton>
            {
                { "Linear", EasingLinear },
                { "CubicOut", EasingCubic },
                { "ExponentialOut", EasingExpo },
                { "BackOut", EasingBack },
                { "ElasticOut", EasingElastic }
            };
            if (map.TryGetValue(Editing.RippleEasing ?? "Linear", out var radio))
            {
                radio.IsChecked = true;
            }
        }

        private void EasingRadio_Checked(object sender, RoutedEventArgs e)
        {
            if (Editing == null || sender is not RadioButton radio || radio.Tag is not string code)
            {
                return;
            }
            if (Editing.RippleEasing != code)
            {
                Editing.RippleEasing = code;
            }
        }

        private void SetPresetSelection()
        {
            if (Editing == null)
            {
                return;
            }
            var map = new Dictionary<string, RadioButton>
            {
                { "Classic", PresetClassic },
                { "Neon", PresetNeon },
                { "Candy", PresetCandy },
                { "Ocean", PresetOcean },
                { "Sunset", PresetSunset },
                { "Forest", PresetForest },
                { "Berry", PresetBerry },
                { "Macaron", PresetMacaron },
                { "Custom", PresetCustom }
            };
            if (map.TryGetValue(Editing.RipplePreset ?? "Custom", out var radio))
            {
                radio.IsChecked = true;
            }
            else
            {
                PresetCustom.IsChecked = true;
            }
        }

        private void PresetRadio_Checked(object sender, RoutedEventArgs e)
        {
            if (Editing == null || sender is not RadioButton radio || radio.Tag is not string code)
            {
                return;
            }
            if (code == Editing.RipplePreset)
            {
                return;
            }
            if (code != "Custom" && RippleThemePresets.TryGetColors(code, out var colors))
            {
                var order = new[] { MouseButtons.Left, MouseButtons.Middle, MouseButtons.Right, MouseButtons.XButton1, MouseButtons.XButton2 };
                for (var i = 0; i < order.Length; i++)
                {
                    if (Editing.MouseButtonSettings.TryGetValue(order[i], out var bs))
                    {
                        bs.Color = colors[i];
                    }
                }
                SyncAllHexBoxes();
            }
            Editing.RipplePreset = code;
        }

        private void SaveSettings()
        {
            try
            {
                SettingsStore.Save(Setting);
            }
            catch (Exception ex)
            {
                _notifyIcon.ShowBalloonTip(2000, "ClickShow", L("saveError") + ex.Message, System.Windows.Forms.ToolTipIcon.Warning);
            }
        }

        #endregion

        #region 配置方案/编辑切换

        private void ModeRadio_Checked(object sender, RoutedEventArgs e)
        {
            if (_suppressRadioEvents || Setting == null)
            {
                return;
            }
            Setting.ProfileMode = (ProfileMode)Enum.Parse(typeof(ProfileMode), (string)((RadioButton)sender).Tag);
            AlignEditingToMode();
            ApplySettings();
            SaveSettings();
        }

        private string TargetEditingKeyForMode()
        {
            if (Setting.ProfileMode == ProfileMode.Light)
            {
                return "Light";
            }
            if (Setting.ProfileMode == ProfileMode.Dark)
            {
                return "Dark";
            }
            return ThemeWatcher.IsLightTheme ? "Light" : "Dark";
        }

        private void AlignEditingToMode()
        {
            if (Setting == null)
            {
                return;
            }
            var target = TargetEditingKeyForMode();
            if (_editingKey == target)
            {
                return;
            }
            if (target == "Dark")
            {
                EditDarkRadio.IsChecked = true;
            }
            else
            {
                EditLightRadio.IsChecked = true;
            }
        }

        private void EditRadio_Checked(object sender, RoutedEventArgs e)
        {
            if (Setting == null)
            {
                return;
            }
            _editingKey = (string)((RadioButton)sender).Tag;
            Editing = _editingKey == "Dark" ? Setting.Dark : Setting.Light;
            OnPropertyChanged(nameof(HoverDotSidebarLabel));
            RefreshScrollColorModeOptions();
            SyncAllHexBoxes();
            SetEasingSelection();
            SetPresetSelection();
        }

        #endregion

        #region 鼠标位置浮标

        private void UpdateHoverDot()
        {
            var appearance = Setting.ActiveAppearance;
            if (appearance.EnableHoverDot)
            {
                if (_hoverDot == null)
                {
                    _hoverDot = new HoverDot();
                }

                _hoverDot.Width = _hoverDot.Height = appearance.HoverDotSize;
                _hoverDot.SetDotBrush(appearance.HoverDotFill.ToBrush());
                _hoverDot.Show();
            }
            else
            {
                if (_hoverDot != null)
                {
                    _hoverDot.Close();
                    _hoverDot = null;
                }
            }
        }

        #endregion

        #region 点击波纹效果

        private ClickIndicator GetClickIndicatorWindow(double size)
        {
            var indicator = _clickIndicators.FirstOrDefault(x => x.IsIdle
                                                                 && x.Width > size - 1
                                                                 && x.Width < size + 1);
            if (indicator != null)
            {
                indicator.Prepare();
                KillDeadWindow();
                return indicator;
            }

            indicator = new ClickIndicator(size)
            {
                WindowStartupLocation = WindowStartupLocation.Manual,
                Topmost = true,
                ShowActivated = false
            };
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

        private int ResolvePreviewFrameRate()
        {
            try
            {
                var screenPoint = PreviewArea.PointToScreen(new System.Windows.Point(
                    PreviewArea.ActualWidth / 2,
                    PreviewArea.ActualHeight / 2));
                return ResolveFrameRate(Setting.FrameRate, (int)screenPoint.X, (int)screenPoint.Y);
            }
            catch
            {
                return 120;
            }
        }

        private void ShowIndicator(MouseButtons button, Point point, bool isDown)
        {
            try
            {
                var appearance = Setting.ActiveAppearance;
                // 先查目标显示器 DPI，一次落位，避免跨屏时尺寸/位置错乱
                var dpi = MonitorHelper.GetDpiScaleForPoint(point.X, point.Y);
                var indicator = GetClickIndicatorWindow(appearance.IndicatorSize);

                Brush brush = _buttonBrushes[button];
                indicator.Play(
                    brush,
                    isDown,
                    appearance.RippleDurationMs / 1000.0,
                    RippleEasingFactory.Create(appearance.RippleEasing),
                    ResolveFrameRate(Setting.FrameRate, point.X, point.Y));

                var size = (int)Math.Round(appearance.IndicatorSize * dpi);
                MoveWindowWrapper(indicator,
                    point.X - (int)(size / 2),
                    point.Y - (int)(size / 2), size, size);
            }
            catch
            {
            }
        }

        private async Task ScheduleHoldFeedbackAsync(MouseButtons button, CancellationToken token)
        {
            try
            {
                await Task.Delay(HOLD_FEEDBACK_DELAY_MS, token).ConfigureAwait(false);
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

            var appearance = Setting.ActiveAppearance;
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
            Dispatcher.InvokeAsync(() => BeginHoldFeedback(button));
        }

        private void BeginHoldFeedback(MouseButtons button)
        {
            var state = _buttonStates[button];
            state.HoldRequested = false;
            if (!state.IsDown || state.HoldVisible)
            {
                return;
            }

            var appearance = Setting.ActiveAppearance;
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
                var frameRate = ResolveFrameRate(Setting.FrameRate, point.X, point.Y);
                var indicator = new ClickIndicator(appearance.IndicatorSize)
                {
                    WindowStartupLocation = WindowStartupLocation.Manual,
                    Topmost = true,
                    ShowActivated = false
                };
                indicator.BeginHold(_buttonBrushes[button], frameRate, appearance.EnableHoldBreathing);
                _holdIndicators[button] = indicator;
                _holdMonitorHandles[button] = monitor;
                _holdFrameRates[button] = frameRate;
                state.HoldVisible = true;
                state.HoldVisibleSinceTicks = Environment.TickCount;

                var size = (int)Math.Round(appearance.IndicatorSize * dpi);
                _holdIndicatorSizes[button] = size;
                MoveWindowWrapper(indicator,
                    point.X - size / 2,
                    point.Y - size / 2,
                    size,
                    size);
            }
            catch
            {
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
                var appearance = Setting.ActiveAppearance;
                var monitor = MonitorHelper.GetMonitorHandleForPoint(point.X, point.Y);
                var monitorChanged = !_holdMonitorHandles.TryGetValue(button, out var lastMonitor)
                    || lastMonitor != monitor;

                if (monitorChanged)
                {
                    var dpi = MonitorHelper.GetDpiScaleForPoint(point.X, point.Y);
                    var size = (int)Math.Round(appearance.IndicatorSize * dpi);
                    var frameRate = ResolveFrameRate(Setting.FrameRate, point.X, point.Y);
                    _holdIndicatorSizes[button] = size;
                    _holdMonitorHandles[button] = monitor;
                    _holdFrameRates[button] = frameRate;
                    indicator.SetFrameRate(frameRate);
                    MoveWindowWrapper(indicator,
                        point.X - size / 2,
                        point.Y - size / 2,
                        size,
                        size);
                }
                else if (_holdIndicatorSizes.TryGetValue(button, out var size))
                {
                    MoveWindowOnly(indicator, point.X - size / 2, point.Y - size / 2);
                }
            }
            catch
            {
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
                var appearance = Setting.ActiveAppearance;
                if (size > 0)
                {
                    MoveWindowOnly(indicator, point.X - size / 2, point.Y - size / 2);
                }
                indicator.FinishHold(
                    appearance.RippleDurationMs * 0.75 / 1000.0,
                    RippleEasingFactory.Create(appearance.RippleEasing),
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

        /// <summary>关闭长时间未使用的indicator</summary>
        private void KillDeadWindow()
        {
            var deadIndicators = _clickIndicators
                .Where(x => x.IsIdle && (Environment.TickCount - x.LastLiveTime) / 1000 > 5)
                .ToList();
            foreach (var i in deadIndicators)
            {
                i.Close();
                _clickIndicators.Remove(i);
            }
        }

        #endregion

        #region 波纹预览

        private void PreviewArea_MouseDown(object sender, MouseButtonEventArgs e)
        {
            MouseButtons button;
            switch (e.ChangedButton)
            {
                case MouseButton.Left: button = MouseButtons.Left; break;
                case MouseButton.Middle: button = MouseButtons.Middle; break;
                case MouseButton.Right: button = MouseButtons.Right; break;
                case MouseButton.XButton1: button = MouseButtons.XButton1; break;
                case MouseButton.XButton2: button = MouseButtons.XButton2; break;
                default: return;
            }

            e.Handled = true;
            if (Editing == null
                || !Editing.EnableClickCircle
                || !Editing.MouseButtonSettings.TryGetValue(button, out var bs)
                || !bs.IsEnabled)
            {
                return;
            }

            var position = e.GetPosition(PreviewArea);
            _previewDownPoint = position;
            _previewDownTimeTicks = Environment.TickCount;
            if (Editing.EnableHoldFeedback)
            {
                PreviewArea.CaptureMouse();
                StartPreviewHold(button, position);
            }
            else
            {
                SpawnPreviewRipple(position, bs.Color.ToBrush());
            }
        }

        private void SpawnPreviewRipple(System.Windows.Point center, Brush stroke)
        {
            var size = Editing.IndicatorSize;
            var circle = new System.Windows.Shapes.Ellipse
            {
                Width = size,
                Height = size,
                Stroke = stroke,
                StrokeThickness = 3,
                RenderTransformOrigin = new System.Windows.Point(0.5, 0.5)
            };
            var scale = new ScaleTransform(0.2, 0.2);
            circle.RenderTransform = scale;
            EnsurePreviewOverlayOpen();
            _previewOverlay.Canvas.Children.Add(circle);
            System.Windows.Controls.Canvas.SetLeft(circle, center.X - size / 2);
            System.Windows.Controls.Canvas.SetTop(circle, center.Y - size / 2);

            var duration = new Duration(TimeSpan.FromSeconds(Editing.RippleDurationMs / 1000.0));
            var fade = new DoubleAnimation(0, duration);
            var grow = new DoubleAnimation(1, duration);
            grow.EasingFunction = RippleEasingFactory.Create(Editing.RippleEasing);
            var frameRate = ResolvePreviewFrameRate();
            Timeline.SetDesiredFrameRate(fade, frameRate);
            Timeline.SetDesiredFrameRate(grow, frameRate);
            circle.BeginAnimation(OpacityProperty, fade);
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
            fade.Completed += (s, e) =>
            {
                _previewOverlay?.Canvas.Children.Remove(circle);
                ClosePreviewOverlayIfEmpty();
            };
        }

        private void PreviewArea_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (Editing == null || !PreviewArea.IsMouseCaptured)
            {
                return;
            }

            var point = e.GetPosition(PreviewArea);
            if (_previewHoldRing != null)
            {
                _previewHoldPoint = point;
                PositionPreviewHold(_previewHoldRing, point);
                return;
            }

            if (!Editing.EnableClickCircle || !Editing.EnableHoldFeedback)
            {
                return;
            }
            var dx = point.X - _previewHoldPoint.X;
            var dy = point.Y - _previewHoldPoint.Y;
            if (dx * dx + dy * dy >= HOLD_FEEDBACK_MOVE_DISTANCE * HOLD_FEEDBACK_MOVE_DISTANCE)
            {
                _previewHoldPoint = point;
                ShowPreviewHold(_previewHoldButton);
            }
        }

        private void PreviewArea_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!PreviewArea.IsMouseCaptured)
            {
                return;
            }

            var point = e.GetPosition(PreviewArea);
            if (_previewHoldRing != null)
            {
                FinishPreviewHold(point);
            }
            else
            {
                CancelPreviewHold();
                if (Editing.EnableHoldFeedback
                    && Editing.MouseButtonSettings.TryGetValue(_previewHoldButton, out var bs)
                    && IsShortPreviewPress(point))
                {
                    SpawnPreviewRipple(point, bs.Color.ToBrush());
                }
            }
            PreviewArea.ReleaseMouseCapture();
        }

        private bool IsShortPreviewPress(System.Windows.Point point)
        {
            var dx = point.X - _previewDownPoint.X;
            var dy = point.Y - _previewDownPoint.Y;
            return Environment.TickCount <= _previewDownTimeTicks + HOLD_FEEDBACK_DELAY_MS
                && dx * dx + dy * dy < HOLD_FEEDBACK_MOVE_DISTANCE * HOLD_FEEDBACK_MOVE_DISTANCE;
        }

        private void PreviewArea_LostMouseCapture(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (!_previewHoldFinishing)
            {
                CancelPreviewHold();
            }
        }

        private void StartPreviewHold(MouseButtons button, System.Windows.Point point)
        {
            CancelPreviewHold();
            _previewHoldButton = button;
            _previewHoldPoint = point;
            _previewHoldCancellation = new CancellationTokenSource();
            _ = SchedulePreviewHoldAsync(_previewHoldCancellation.Token);
        }

        private async Task SchedulePreviewHoldAsync(CancellationToken token)
        {
            try
            {
                await Task.Delay(HOLD_FEEDBACK_DELAY_MS, token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (token.IsCancellationRequested || !PreviewArea.IsMouseCaptured)
            {
                return;
            }
            ShowPreviewHold(_previewHoldButton);
        }

        private void ShowPreviewHold(MouseButtons button)
        {
            if (_previewHoldRing != null
                || Editing == null
                || !Editing.EnableClickCircle
                || !Editing.EnableHoldFeedback
                || !Editing.MouseButtonSettings.TryGetValue(button, out var buttonSetting)
                || !buttonSetting.IsEnabled)
            {
                return;
            }

            var size = Editing.IndicatorSize;
            var ring = new System.Windows.Shapes.Ellipse
            {
                Width = size,
                Height = size,
                Stroke = buttonSetting.Color.ToBrush(),
                StrokeThickness = 4.5,
                Opacity = 0.68,
                RenderTransformOrigin = new System.Windows.Point(0.5, 0.5)
            };
            var scale = new ScaleTransform(0.55, 0.55);
            ring.RenderTransform = scale;
            PositionPreviewHold(ring, _previewHoldPoint);
            EnsurePreviewOverlayOpen();
            _previewOverlay.Canvas.Children.Add(ring);

            _previewHoldRing = ring;
            _previewHoldScale = scale;
            _previewHoldFinishing = false;

            if (!Editing.EnableHoldBreathing)
            {
                return;
            }

            var frameRate = ResolvePreviewFrameRate();
            var opacityPulse = new DoubleAnimation(0.56, 0.76, new Duration(TimeSpan.FromMilliseconds(900)))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            var scalePulse = new DoubleAnimation(0.542, 0.564, new Duration(TimeSpan.FromMilliseconds(900)))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            Timeline.SetDesiredFrameRate(opacityPulse, frameRate);
            Timeline.SetDesiredFrameRate(scalePulse, frameRate);
            ring.BeginAnimation(OpacityProperty, opacityPulse);
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, scalePulse);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, scalePulse);
        }

        private void PositionPreviewHold(System.Windows.Shapes.Ellipse ring, System.Windows.Point center)
        {
            var size = ring.Width;
            System.Windows.Controls.Canvas.SetLeft(ring, center.X - size / 2);
            System.Windows.Controls.Canvas.SetTop(ring, center.Y - size / 2);
        }

        private void FinishPreviewHold(System.Windows.Point point)
        {
            CancelPreviewHoldDelay();
            var ring = _previewHoldRing;
            var scale = _previewHoldScale;
            if (ring == null || scale == null)
            {
                return;
            }

            PositionPreviewHold(ring, point);
            ring.BeginAnimation(OpacityProperty, null);
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            _previewHoldFinishing = true;
            var frameRate = ResolvePreviewFrameRate();
            var duration = new Duration(TimeSpan.FromSeconds(Math.Max(
                0.05,
                Editing.RippleDurationMs * 0.75 / 1000.0)));
            var fade = new DoubleAnimation(0, duration);
            var grow = new DoubleAnimation(1, duration)
            {
                EasingFunction = RippleEasingFactory.Create(Editing.RippleEasing)
            };
            var stroke = new DoubleAnimation(3, duration);
            Timeline.SetDesiredFrameRate(fade, frameRate);
            Timeline.SetDesiredFrameRate(grow, frameRate);
            Timeline.SetDesiredFrameRate(stroke, frameRate);

            ring.BeginAnimation(OpacityProperty, fade);
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
            ring.BeginAnimation(System.Windows.Shapes.Shape.StrokeThicknessProperty, stroke);
            fade.Completed += (s, e) =>
            {
                _previewOverlay?.Canvas.Children.Remove(ring);
                _previewHoldRing = null;
                _previewHoldScale = null;
                _previewHoldFinishing = false;
                ClosePreviewOverlayIfEmpty();
            };
        }

        private void CancelPreviewHold()
        {
            CancelPreviewHoldDelay();
            _previewHoldFinishing = false;
            var ring = _previewHoldRing;
            var scale = _previewHoldScale;
            _previewHoldRing = null;
            _previewHoldScale = null;
            if (ring != null)
            {
                ring.BeginAnimation(OpacityProperty, null);
                if (scale != null)
                {
                    scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                    scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                }
                _previewOverlay?.Canvas.Children.Remove(ring);
            }
            ClosePreviewOverlayIfEmpty();
        }

        private void EnsurePreviewOverlayOpen()
        {
            if (_previewOverlay == null)
            {
                _previewOverlay = new PreviewOverlayWindow();
            }

            var width = Math.Max(1, PreviewArea.ActualWidth);
            var height = Math.Max(1, PreviewArea.ActualHeight);
            _previewOverlay.Width = width;
            _previewOverlay.Height = height;

            var screenPoint = PreviewArea.PointToScreen(new System.Windows.Point(0, 0));
            var dpi = VisualTreeHelper.GetDpi(PreviewArea);
            var showOverlay = !_previewOverlay.IsVisible;
            if (showOverlay)
            {
                // 先显示空的透明层，再立刻定到预览区，避免 WPF 在 Show 时重置位置。
                _previewOverlay.Show();
            }
            MoveWindowWrapper(
                _previewOverlay,
                (int)Math.Round(screenPoint.X),
                (int)Math.Round(screenPoint.Y),
                (int)Math.Round(width * dpi.DpiScaleX),
                (int)Math.Round(height * dpi.DpiScaleY));
        }

        private void ClosePreviewOverlayIfEmpty()
        {
            if (_previewOverlay != null
                && _previewHoldRing == null
                && _previewOverlay.Canvas.Children.Count == 0)
            {
                _previewOverlay.Hide();
            }
        }

        private void CancelPreviewHoldDelay()
        {
            var cancellation = _previewHoldCancellation;
            _previewHoldCancellation = null;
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

        /// <summary>色块按钮：打开系统取色对话框修改对应颜色。</summary>
        private void Swatch_Click(object sender, RoutedEventArgs e)
        {
            if (Editing == null)
            {
                return;
            }

            var key = (string)((Button)sender).Tag;
            ButtonSetting buttonSetting = null;
            string current;
            if (key == "HoverDotFill")
            {
                current = Editing.HoverDotFill;
            }
            else
            {
                var mb = (MouseButtons)Enum.Parse(typeof(MouseButtons), key);
                if (!Editing.MouseButtonSettings.TryGetValue(mb, out buttonSetting))
                {
                    return;
                }
                current = buttonSetting.Color;
            }

            var dlg = new ClickShow.UI.ColorPickerDialog(current) { Owner = this };
            if (dlg.ShowDialog() != true)
            {
                return;
            }

            var argb = dlg.SelectedColorHex;
            if (buttonSetting != null)
            {
                buttonSetting.Color = argb;
                Editing.RipplePreset = "Custom";
                SetPresetSelection();
            }
            else
            {
                Editing.HoverDotFill = argb;
            }
            SyncAllHexBoxes();
        }

        private static System.Drawing.Color ToDrawingColor(string hex)
        {
            try
            {
                var m = (System.Windows.Media.Color)ColorConverter.ConvertFromString(hex);
                return System.Drawing.Color.FromArgb(m.A, m.R, m.G, m.B);
            }
            catch
            {
                return System.Drawing.Color.White;
            }
        }

        #region 十六进制颜色输入

        private void HexBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_suppressHexSync || Editing == null)
            {
                return;
            }
            var box = (TextBox)sender;
            var text = box.Text.Trim();
            if (IsValidHexColor(text))
            {
                HideHexError();
                SetColorByKey((string)box.Tag, NormalizeHex(text));
            }
        }

        private void HexBox_LostFocus(object sender, RoutedEventArgs e)
        {
            var box = (TextBox)sender;
            if (IsValidHexColor(box.Text.Trim()))
            {
                SyncHexBox(box);
            }
            else
            {
                ShowHexError(box);
            }
        }

        private void HexBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter)
            {
                return;
            }
            e.Handled = true;
            var box = (TextBox)sender;
            if (IsValidHexColor(box.Text.Trim()))
            {
                SyncHexBox(box);
            }
            else
            {
                ShowHexError(box);
            }
        }

        private void SyncHexBox(TextBox box)
        {
            _suppressHexSync = true;
            box.Text = GetColorByKey((string)box.Tag);
            box.CaretIndex = box.Text.Length;
            _suppressHexSync = false;
        }

        private void SyncAllHexBoxes()
        {
            HideHexError();
            foreach (var box in new[] { HexLeft, HexMiddle, HexRight, HexX1, HexX2, HexDot })
            {
                SyncHexBox(box);
            }
        }

        private void ShowHexError(TextBox box)
        {
            if (HexError != null)
            {
                HexError.Text = L("invalidHex");
                HexError.Visibility = Visibility.Visible;
            }
            box.BorderBrush = (Brush)FindResource("Danger");
            box.ToolTip = L("invalidHex");
        }

        private void HideHexError()
        {
            if (HexError != null)
            {
                HexError.Visibility = Visibility.Collapsed;
            }
            foreach (var box in new[] { HexLeft, HexMiddle, HexRight, HexX1, HexX2, HexDot })
            {
                if (box == null)
                {
                    continue;
                }
                box.ClearValue(System.Windows.Controls.Control.BorderBrushProperty);
                box.ClearValue(FrameworkElement.ToolTipProperty);
            }
        }

        private static bool IsValidHexColor(string text)
        {
            if (text == null)
            {
                return false;
            }
            return System.Text.RegularExpressions.Regex.IsMatch(text, "^#?([0-9a-fA-F]{6}|[0-9a-fA-F]{8})$");
        }

        private static string NormalizeHex(string text)
        {
            var hex = text.Trim().TrimStart('#').ToUpperInvariant();
            if (hex.Length == 6)
            {
                hex = "FF" + hex;
            }
            return "#" + hex;
        }

        private string GetColorByKey(string key)
        {
            if (Editing == null)
            {
                return "#FF808080";
            }
            if (key == "HoverDotFill")
            {
                return Editing.HoverDotFill;
            }
            return Editing.MouseButtonSettings.TryGetValue((MouseButtons)Enum.Parse(typeof(MouseButtons), key), out var bs)
                ? bs.Color
                : "#FF808080";
        }

        private void SetColorByKey(string key, string value)
        {
            if (Editing == null)
            {
                return;
            }
            if (key == "HoverDotFill")
            {
                Editing.HoverDotFill = value;
                return;
            }
            if (Editing.MouseButtonSettings.TryGetValue((MouseButtons)Enum.Parse(typeof(MouseButtons), key), out var bs))
            {
                bs.Color = value;
                // 手动改色后不再匹配预设
                Editing.RipplePreset = "Custom";
                SetPresetSelection();
            }
        }

        #endregion

        #endregion

        #region 鼠标hook处理

        private void MouseHookOnMouseDown(object sender, MouseEventArgs e)
        {
            if (_trayMenu?.IsOpen == true)
            {
                if (!IsPointInsideTrayMenu(e.Location))
                {
                    _ = Dispatcher.InvokeAsync(() => _trayMenu.IsOpen = false);
                }
                return;
            }

            if (_captureArmed)
            {
                return;
            }

            var point = e.Location;
            var button = e.Button;
            var suppressed = _trayPauseRipples || SilenceChecker.ShouldSuppress(Setting);
            var state = _buttonStates[button];

            CancelHoldDelay(state);
            // 新按下时先关闭可能遗留的同键按住环，避免对象切换后留下孤儿窗口。
            Dispatcher.InvokeAsync(() => CancelHoldFeedback(button));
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

            var appearance = Setting.ActiveAppearance;
            if (!appearance.EnableClickCircle || !appearance.MouseButtonSettings[e.Button].IsEnabled)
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
                // 关闭按住反馈时保留原有“按下即扩散”的即时反馈。
                Dispatcher.InvokeAsync(() => { ShowIndicator(button, point, true); });
            }
        }

        private void MouseHookOnMouseUp(object sender, MouseEventArgs e)
        {
            if (_trayMenu?.IsOpen == true)
            {
                return;
            }
            if (_captureArmed)
            {
                return;
            }

            var downState = _buttonStates[e.Button];
            var suppressed = downState.Suppressed || _trayPauseRipples || SilenceChecker.ShouldSuppress(Setting);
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
                    Dispatcher.InvokeAsync(() => CancelHoldFeedback(e.Button));
                }
                return;
            }

            var appearance = Setting.ActiveAppearance;
            if (!appearance.EnableClickCircle || !appearance.MouseButtonSettings[e.Button].IsEnabled)
            {
                if (holdWasVisible)
                {
                    Dispatcher.InvokeAsync(() => CancelHoldFeedback(e.Button));
                }
                return;
            }

            var point = e.Location;
            var movedX = point.X - downState.DownPosition.X;
            var movedY = point.Y - downState.DownPosition.Y;
            var movedSquared = movedX * movedX + movedY * movedY;
            var movedBeyondHoldThreshold =
                movedSquared >= HOLD_FEEDBACK_MOVE_DISTANCE * HOLD_FEEDBACK_MOVE_DISTANCE;
            if (holdWasVisible)
            {
                // 触控板轻点可能在阈值边缘短暂触发按住环。若环尚未稳定显示就松开，
                // 且没有明显拖动，则回退为普通点击，避免“按住后立即扩散”的误判。
                if (holdVisibleForMs < HOLD_FEEDBACK_MIN_VISIBLE_MS
                    && !movedBeyondHoldThreshold
                    && !holdTriggeredByMove)
                {
                    Dispatcher.InvokeAsync(() =>
                    {
                        CancelHoldFeedback(e.Button);
                        ShowIndicator(e.Button, point, true);
                    });
                    return;
                }

                Dispatcher.InvokeAsync(() => FinishHoldFeedback(e.Button, point));
                return;
            }

            if (appearance.EnableHoldFeedback)
            {
                // 开启按住反馈后，只有短按才播放完整波纹；长按和拖动完全交给按住环。
                var isShortPress = Environment.TickCount <= (downState.DownTimeTicks + HOLD_FEEDBACK_DELAY_MS)
                    && !movedBeyondHoldThreshold;
                // 文字场景只抑制按住环，不吞掉真正的短点击；拖动超过阈值才视为选择。
                var isTextClick = textSelectionSuppressed
                    && !movedBeyondHoldThreshold;
                if (isShortPress || isTextClick)
                {
                    // 短按没有按住环作为主反馈，必须使用主波纹样式；
                    // 否则只会播放更淡、更短的“抬起”次级波纹。
                    Dispatcher.InvokeAsync(() => { ShowIndicator(e.Button, point, true); });
                }
                return;
            }

            // 关闭按住反馈时保留旧逻辑：长按抬起或明显拖动抬起时补一次抬起波纹。
            if (((point.X - downState.DownPosition.X) * (point.X - downState.DownPosition.X)
                 + (point.Y - downState.DownPosition.Y) * (point.Y - downState.DownPosition.Y)) > UP_SHOW_DISTANCE * UP_SHOW_DISTANCE
                || (Environment.TickCount > (downState.DownTimeTicks + UP_TICKS_DELTA)))
            {
                Dispatcher.InvokeAsync(() => { ShowIndicator(e.Button, point, false); });
            }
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
            if (e.Delta == 0 || _trayMenu?.IsOpen == true || _captureArmed)
            {
                return;
            }

            var settings = Setting;
            var appearance = settings?.ActiveAppearance;
            if (appearance == null
                || !appearance.EnableScrollFeedback
                || _trayPauseRipples
                || SilenceChecker.ShouldSuppress(settings))
            {
                return;
            }

            var direction = vertical
                ? (e.Delta > 0 ? ScrollDirection.Up : ScrollDirection.Down)
                : (e.Delta > 0 ? ScrollDirection.Right : ScrollDirection.Left);
            var point = e.Location;
            var delta = e.Delta;
            Dispatcher.InvokeAsync(() => ShowScrollFeedback(point, direction, delta));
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

                var appearance = Setting?.ActiveAppearance;
                if (appearance == null
                    || !appearance.EnableScrollFeedback
                    || _trayPauseRipples
                    || SilenceChecker.ShouldSuppress(Setting))
                {
                    return;
                }

                if (_scrollDirectionIndicator == null)
                {
                    _scrollDirectionIndicator = new ScrollDirectionIndicator
                    {
                        WindowStartupLocation = WindowStartupLocation.Manual,
                        Topmost = true,
                        ShowActivated = false
                    };
                    _scrollDirectionIndicator.AnchorProvider = () =>
                    {
                        var x = Volatile.Read(ref _lastHoverX);
                        var y = Volatile.Read(ref _lastHoverY);
                        return x == int.MinValue || y == int.MinValue
                            ? Point.Empty
                            : new Point(x, y);
                    };
                }

                var startDistance = direction switch
                {
                    ScrollDirection.Up => appearance.ScrollUpStartDistance,
                    ScrollDirection.Down => appearance.ScrollDownStartDistance,
                    _ => 28
                };
                if (!_scrollDirectionIndicator.IsVisible)
                {
                    _lastHoverX = point.X;
                    _lastHoverY = point.Y;
                }

                var brush = ResolveScrollFeedbackBrush(appearance);
                var maximumOffset = direction switch
                {
                    ScrollDirection.Up => appearance.ScrollTravelDistance,
                    ScrollDirection.Down => appearance.ScrollTravelDistance,
                    ScrollDirection.Left => 14,
                    ScrollDirection.Right => 18,
                    _ => 18
                };
                _scrollDirectionIndicator.AddImpulse(
                    brush,
                    direction,
                    delta,
                    maximumOffset,
                    startDistance,
                    point);
            }
            catch
            {
            }
        }

        private void CloseScrollFeedback()
        {
            if (_scrollDirectionIndicator == null)
            {
                return;
            }
            _scrollDirectionIndicator.Close();
            _scrollDirectionIndicator = null;
        }

        private void PlayScrollPreview_Click(object sender, RoutedEventArgs e)
        {
            ScrollDistancePreviewControl?.Play();
        }

        private bool IsPointInsideTrayMenu(Point screenPoint)
        {
            if (_trayMenu == null || PresentationSource.FromVisual(_trayMenu) is not HwndSource source)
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

        private void MouseHookOnMouseMove(object sender, MouseEventArgs e)
        {
            _lastHoverX = e.Location.X;
            _lastHoverY = e.Location.Y;

            var appearance = Setting?.ActiveAppearance;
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
                        Dispatcher.InvokeAsync(() => CancelHoldFeedback(pair.Key));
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
                if (dx * dx + dy * dy >= HOLD_FEEDBACK_MOVE_DISTANCE * HOLD_FEEDBACK_MOVE_DISTANCE)
                {
                    state.HoldTriggeredByMove = true;
                    RequestHoldFeedback(pair.Key);
                }
            }

            // 合并高频移动：同一时刻最多排一个落位任务，避免队列里堆满过期坐标造成浮标拖尾
            if ((_hoverDot != null || hasVisibleHold)
                && Interlocked.Exchange(ref _hoverPending, 1) == 0)
            {
                Dispatcher.InvokeAsync(ApplyHoverDotPosition);
            }
        }

        private bool ShouldSuppressHoldForTextSelection(MouseButtonState state)
        {
            if (Setting?.ActiveAppearance?.SuppressHoldOnTextSelection != true
                || !CursorHelper.IsTextCursor())
            {
                return false;
            }

            state.SuppressHoldForTextSelection = true;
            return true;
        }

        private void ApplyHoverDotPosition()
        {
            Interlocked.Exchange(ref _hoverPending, 0);
            var x = _lastHoverX;
            var y = _lastHoverY;
            var dot = _hoverDot;
            if (dot != null)
            {
                var size = (int)(Setting.ActiveAppearance.HoverDotSize * dot.GetDpiScale());
                MoveWindowWrapper(dot, x - size / 2, y - size / 2, size, size);
            }

            foreach (var pair in _buttonStates)
            {
                if (pair.Value.IsDown && pair.Value.HoldVisible)
                {
                    MoveHoldFeedback(pair.Key, pair.Value.LastPosition);
                }
            }

        }

        #endregion

        #region 指定程序静默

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
            if (Setting.SilentProcesses.Contains(name))
            {
                ShowProcessMessage(L("processDuplicate"));
                return false;
            }
            Setting.SilentProcesses.Add(name);
            ProcessList.Add(new ProcessEntry(name, ProcessIconResolver.Resolve(name)));
            SaveSettings();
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
            if (e.Key == Key.Enter)
            {
                if (AddProcess(AddProcessBox.Text))
                {
                    AddProcessBox.Text = "";
                }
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
                var name = System.IO.Path.GetFileName(dlg.FileName);
                ProcessIconResolver.RememberPath(name, dlg.FileName);
                AddProcess(name);
            }
        }

        private void CaptureForeground_Click(object sender, RoutedEventArgs e)
        {
            if (_captureArmed)
            {
                DisarmCapture();
                return;
            }

            _captureArmed = true;
            CaptureHint.Visibility = Visibility.Visible;
            // 保持动态资源引用，语言切换时按钮文字跟随更新
            CaptureButton.SetResourceReference(ContentProperty, "captureCancel");
            CaptureButton.SetResourceReference(System.Windows.Controls.Control.BackgroundProperty, "AccentSoft");
            CaptureButton.SetResourceReference(System.Windows.Controls.Control.BorderBrushProperty, "Accent");
            CaptureButton.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "Accent");
            CaptureButton.FontWeight = FontWeights.SemiBold;

            _captureOverlay = new CaptureOverlay();
            _captureOverlay.Captured += OnCaptureOverlayCaptured;
            _captureOverlay.Cancelled += DisarmCapture;
            _captureOverlay.Show();
        }

        private void DisarmCapture()
        {
            _captureArmed = false;
            if (_captureOverlay != null)
            {
                _captureOverlay.Close();
                _captureOverlay = null;
            }
            CaptureHint.Visibility = Visibility.Collapsed;
            CaptureButton.SetResourceReference(ContentProperty, "captureStart");
            CaptureButton.ClearValue(System.Windows.Controls.Control.BackgroundProperty);
            CaptureButton.ClearValue(System.Windows.Controls.Control.BorderBrushProperty);
            CaptureButton.ClearValue(System.Windows.Controls.Control.ForegroundProperty);
            CaptureButton.ClearValue(System.Windows.Controls.Control.FontWeightProperty);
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
                _notifyIcon.ShowBalloonTip(2500, "ClickShow", L("captureNone"), System.Windows.Forms.ToolTipIcon.Info);
                return;
            }
            AddProcess(exe);
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && _captureArmed)
            {
                DisarmCapture();
                e.Handled = true;
            }
        }

        private void ChipRemove_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is ProcessEntry entry)
            {
                Setting.SilentProcesses.Remove(entry.Name);
                ProcessList.Remove(entry);
                SaveSettings();
            }
        }

        #endregion

        #region 通用

        // The path to the key where Windows looks for startup applications
        private readonly RegistryKey _runKey = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", true);
        private const string AppName = "ClickShow";

        private void LoadAutoStartStatus()
        {
            try
            {
                var existing = _runKey.GetValue(AppName) as string;
                if (string.IsNullOrEmpty(existing))
                {
                    _autoStart = false;
                }
                else
                {
                    // 旧安装路径已删除时，把自启指向修复为当前程序
                    var target = ExtractAutoStartExecutable(existing);
                    var current = Process.GetCurrentProcess().MainModule?.FileName;
                    if (string.IsNullOrEmpty(target) || !File.Exists(target))
                    {
                        if (!string.IsNullOrEmpty(current))
                        {
                            _runKey.SetValue(AppName, QuoteAutoStartCommand(current));
                        }
                    }
                    else if (existing.IndexOf("--silent", StringComparison.OrdinalIgnoreCase) < 0
                             && !string.IsNullOrEmpty(current))
                    {
                        // 新版本把“登录时静默启动”和“手动打开显示设置”区分开。
                        _runKey.SetValue(AppName, QuoteAutoStartCommand(current));
                    }
                    _autoStart = true;
                }
                OnPropertyChanged(nameof(AutoStart));
            }
            catch (Exception ex)
            {
                MessageBox.Show(L("autoStartLoadError") + ex.Message);
            }
        }

        private void SaveAutoStart()
        {
            try
            {
                if (_autoStart)
                {
                    var current = Process.GetCurrentProcess().MainModule?.FileName ?? AppName;
                    _runKey.SetValue(AppName, QuoteAutoStartCommand(current));
                }
                else
                {
                    _runKey.DeleteValue(AppName, false);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(L("autoStartSaveError") + ex.Message);
            }
        }

        private static string ExtractAutoStartExecutable(string command)
        {
            if (string.IsNullOrWhiteSpace(command))
            {
                return null;
            }

            var trimmed = command.Trim();
            if (trimmed[0] == '"')
            {
                var closingQuote = trimmed.IndexOf('"', 1);
                return closingQuote > 1 ? trimmed.Substring(1, closingQuote - 1) : null;
            }

            var argumentStart = trimmed.IndexOf(" --", StringComparison.Ordinal);
            return (argumentStart > 0 ? trimmed.Substring(0, argumentStart) : trimmed).Trim();
        }

        private static string QuoteAutoStartCommand(string executable)
        {
            return "\"" + executable + "\" --silent";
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
                    File.WriteAllText(dlg.FileName, MyJsonConverter.Serialize(Setting));
                    _notifyIcon.ShowBalloonTip(2000, "ClickShow", L("exportDone") + dlg.FileName, System.Windows.Forms.ToolTipIcon.Info);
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
                var keepLanguage = Setting.Language;
                ReplaceSetting(setting);
                Setting.Language = keepLanguage;
                BindSetting();
                ApplySettings();
                SaveSettings();
                _notifyIcon.ShowBalloonTip(2000, "ClickShow", L("importDone"), System.Windows.Forms.ToolTipIcon.Info);
            }
            catch (Exception ex)
            {
                MessageBox.Show(L("importFail") + ex.Message);
            }
        }

        private void ResetDefault_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(L("resetConfirm"), "ClickShow", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }
            var keepLanguage = Setting.Language;
            var newSetting = new AppSetting { Language = keepLanguage };
            ReplaceSetting(newSetting);
            BindSetting();
            ApplySettings();
            SaveSettings();
        }

        #endregion

        #region 版本更新

        private void CheckUpdate()
        {
            if (TryUpdateFromManifest())
            {
                return;
            }
            try
            {
                var json = UpdateHttpClient.GetStringAsync(
                    "https://api.github.com/repos/zhonglixun/ClickShowPlusPlus/releases/latest").Result;
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                var tag = doc.RootElement.GetProperty("tag_name").GetString() ?? "";
                var url = doc.RootElement.GetProperty("html_url").GetString() ?? ReleasesPageUrl;
                var match = System.Text.RegularExpressions.Regex.Match(tag, @"\d+(?:\.\d+){1,3}");
                if (!match.Success)
                {
                    throw new FormatException("unrecognized version tag: " + tag);
                }
                var newVersion = new Version(match.Value);
                var current = Assembly.GetExecutingAssembly().GetName().Version;

                string assetUrl = null, assetName = null;
                string assetDigest = null;
                long assetSize = 0;
                if (doc.RootElement.TryGetProperty("assets", out var assets))
                {
                    var lite = new FileInfo(Process.GetCurrentProcess().MainModule.FileName).Length < 10L * 1024 * 1024;
                    foreach (var asset in assets.EnumerateArray())
                    {
                        var name = asset.GetProperty("name").GetString() ?? "";
                        if (!name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || !name.Contains("Setup"))
                        {
                            continue;
                        }
                        var isLite = name.Contains("-lite");
                        if (assetUrl == null || isLite == lite)
                        {
                            assetUrl = asset.GetProperty("browser_download_url").GetString();
                            assetName = name;
                            assetDigest = asset.TryGetProperty("digest", out var digest) ? digest.GetString() : null;
                            assetSize = asset.GetProperty("size").GetInt64();
                            if (isLite == lite)
                            {
                                break;
                            }
                        }
                    }
                }

                Dispatcher.InvokeAsync(() =>
                {
                    _updateUrl = url;
                    _updateAssetUrl = assetUrl;
                    _updateAssetName = assetName;
                    _updateAssetDigest = assetDigest;
                    _updateAssetSize = assetSize;
                    if (newVersion > current)
                    {
                        _updateAvailable = newVersion;
                        _updateTag = tag;
                        _updateStatus = "found";
                    }
                    else
                    {
                        _updateAvailable = null;
                        _updateStatus = "latest";
                    }
                    ApplyUpdateTexts();
                });
            }
            catch (Exception)
            {
                Dispatcher.InvokeAsync(() =>
                {
                    _updateStatus = "checkFailed";
                    ApplyUpdateTexts();
                });
            }
        }

        private void CheckUpdate_Click(object sender, RoutedEventArgs e)
        {
            if (_updateAvailable != null && !string.IsNullOrEmpty(_updateAssetUrl))
            {
                _ = DownloadAndInstallAsync();
                return;
            }
            if (_updateAvailable != null && !string.IsNullOrEmpty(_updateUrl))
            {
                try
                {
                    Process.Start(new ProcessStartInfo(_updateUrl) { UseShellExecute = true });
                }
                catch
                {
                }
                return;
            }
            BeginUpdateCheck();
        }

        private bool _checkingUpdate;

        /// <summary>检查更新：按钮转圈并禁用，避免用户以为没反应或重复点击。</summary>
        private void BeginUpdateCheck()
        {
            if (_checkingUpdate)
            {
                return;
            }
            _checkingUpdate = true;
            UpdateButton.IsEnabled = false;
            UpdateSpinner.Visibility = Visibility.Visible;
            var spin = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(0.9))
            {
                RepeatBehavior = RepeatBehavior.Forever
            };
            SpinnerRotate.BeginAnimation(RotateTransform.AngleProperty, spin);
            Task.Run(() =>
            {
                try
                {
                    CheckUpdate();
                }
                finally
                {
                    Dispatcher.Invoke(() =>
                    {
                        _checkingUpdate = false;
                        UpdateButton.IsEnabled = true;
                        SpinnerRotate.BeginAnimation(RotateTransform.AngleProperty, null);
                        UpdateSpinner.Visibility = Visibility.Collapsed;
                    });
                }
            });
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
            RefreshUpdateIndicators();
            MaybeNotifyUpdateAvailable();
        }

        private void RefreshUpdateIndicators()
        {
            var hasUpdate = _updateAvailable != null;
            if (UpdateNavDot != null)
            {
                UpdateNavDot.Visibility = hasUpdate ? Visibility.Visible : Visibility.Collapsed;
            }

            if (_updateMenuItem == null)
            {
                return;
            }

            _updateMenuItem.Header = hasUpdate
                ? string.Format(L("updateFound"), _updateTag)
                : "";
            _updateMenuItem.Visibility = hasUpdate
                ? Visibility.Visible
                : Visibility.Collapsed;
            if (_updateMenuSeparator != null)
            {
                _updateMenuSeparator.Visibility = _updateMenuItem.Visibility;
            }
        }

        private void MaybeNotifyUpdateAvailable()
        {
            if (_updateAvailable == null
                || string.IsNullOrEmpty(_updateTag)
                || _notifyIcon == null
                || (IsVisible && WindowState != WindowState.Minimized))
            {
                return;
            }

            if (Setting != null
                && string.Equals(Setting.LastNotifiedVersion, _updateTag, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (Setting != null)
            {
                Setting.LastNotifiedVersion = _updateTag;
                SaveSettings();
            }

            _balloonOpensUpdateSettings = true;
            _notifyIcon.BalloonTipTitle = "ClickShow++";
            _notifyIcon.BalloonTipText = string.Format(L("updateFound"), _updateTag)
                + " · " + L("trayOpenSettings");
            _notifyIcon.BalloonTipIcon = System.Windows.Forms.ToolTipIcon.Info;
            _notifyIcon.ShowBalloonTip(5000);
        }

        private void ShowUpdateSettings()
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

        /// <summary>优先读取仓库内的静态清单（raw CDN，无 API 配额限制）。</summary>
        private bool TryUpdateFromManifest()
        {
            try
            {
                var json = UpdateHttpClient.GetStringAsync(
                    "https://raw.githubusercontent.com/zhonglixun/ClickShowPlusPlus/main/docs/latest.json").Result;
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                var root = doc.RootElement;
                var versionText = root.GetProperty("version").GetString() ?? "";
                var page = root.GetProperty("page").GetString() ?? ReleasesPageUrl;
                var newVersion = new Version(versionText);
                var current = Assembly.GetExecutingAssembly().GetName().Version;

                string assetUrl = null, assetName = null, digest = null;
                long size = 0;
                if (root.TryGetProperty("assets", out var assets))
                {
                    var lite = new FileInfo(Process.GetCurrentProcess().MainModule.FileName).Length < 10L * 1024 * 1024;
                    foreach (var asset in assets.EnumerateArray())
                    {
                        var name = asset.GetProperty("name").GetString() ?? "";
                        if (!name.Contains("Setup"))
                        {
                            continue;
                        }
                        var isLite = name.Contains("-lite");
                        assetUrl = asset.GetProperty("url").GetString();
                        assetName = name;
                        size = asset.GetProperty("size").GetInt64();
                        digest = "sha256:" + asset.GetProperty("sha256").GetString();
                        if (isLite == lite)
                        {
                            break;
                        }
                    }
                }

                _ = Dispatcher.InvokeAsync(() =>
                {
                    _updateUrl = page;
                    _updateAssetUrl = assetUrl;
                    _updateAssetName = assetName;
                    _updateAssetDigest = digest;
                    _updateAssetSize = size;
                    if (newVersion > current)
                    {
                        _updateAvailable = newVersion;
                        _updateTag = "v" + versionText;
                        _updateStatus = "found";
                    }
                    else
                    {
                        _updateAvailable = null;
                        _updateStatus = "latest";
                    }
                    ApplyUpdateTexts();
                });
                return true;
            }
            catch
            {
                return false;
            }
        }

        private async Task DownloadAndInstallAsync()
        {
            if (_isDownloading)
            {
                return;
            }
            _isDownloading = true;
            UpdateButton.IsEnabled = false;
            UpdateProgressRow.Visibility = Visibility.Visible;
            UpdateProgress.Value = 0;
            UpdateProgressText.Text = "0%";

            var target = Path.Combine(Path.GetTempPath(), _updateAssetName ?? "ClickShow-Setup.exe");
            try
            {
                using var response = await UpdateHttpClient.GetAsync(_updateAssetUrl, HttpCompletionOption.ResponseHeadersRead);
                response.EnsureSuccessStatusCode();
                var total = response.Content.Headers.ContentLength ?? _updateAssetSize;

                await using var source = await response.Content.ReadAsStreamAsync();
                long received = 0;
                var lastPercent = -1;
                // 写完必须先关闭文件句柄，否则后面的校验读不到文件
                await using (var destination = File.Create(target))
                {
                    var buffer = new byte[81920];
                    int count;
                    while ((count = await source.ReadAsync(buffer, 0, buffer.Length)) > 0)
                    {
                        await destination.WriteAsync(buffer, 0, count);
                        received += count;
                        var percent = total > 0 ? (int)(received * 100 / total) : 0;
                        if (percent != lastPercent)
                        {
                            lastPercent = percent;
                            var done = received / 1048576.0;
                            var all = total / 1048576.0;
                            _ = Dispatcher.InvokeAsync(() =>
                            {
                                UpdateProgress.Value = percent;
                                UpdateProgressText.Text = $"{percent}% · {done:0.0}/{all:0.0} MB";
                            });
                        }
                    }
                }

                if (!string.IsNullOrEmpty(_updateAssetDigest))
                {
                    var expected = _updateAssetDigest.StartsWith("sha256:")
                        ? _updateAssetDigest.Substring(7)
                        : _updateAssetDigest;
                    using var sha = SHA256.Create();
                    await using var check = File.OpenRead(target);
                    var actual = Convert.ToHexString(await sha.ComputeHashAsync(check));
                    if (!actual.Equals(expected, StringComparison.OrdinalIgnoreCase))
                    {
                        File.Delete(target);
                        throw new InvalidDataException("checksum mismatch");
                    }
                }

                _ = Dispatcher.InvokeAsync(() =>
                {
                    _updateStatus = "downloading";
                    ApplyUpdateTexts();
                    UpdateProgressRow.Visibility = Visibility.Collapsed;
                    try
                    {
                        Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
                    }
                    catch
                    {
                        _updateStatus = "downloadFailed";
                        ApplyUpdateTexts();
                        UpdateButton.IsEnabled = true;
                        return;
                    }
                    // 安装器需要覆盖文件，先退出托盘实例
                    _forceClose = true;
                    Close();
                });
            }
            catch (InvalidDataException)
            {
                _ = Dispatcher.InvokeAsync(() =>
                {
                    _updateStatus = "verifyFailed";
                    ApplyUpdateTexts();
                    UpdateButton.IsEnabled = true;
                    UpdateProgressRow.Visibility = Visibility.Collapsed;
                });
            }
            catch
            {
                _ = Dispatcher.InvokeAsync(() =>
                {
                    _updateStatus = "downloadFailed";
                    ApplyUpdateTexts();
                    UpdateButton.IsEnabled = true;
                    UpdateProgressRow.Visibility = Visibility.Collapsed;
                });
            }
            finally
            {
                _isDownloading = false;
            }
        }

        #endregion

        #region 托盘图标

        private void CreateNotifyIcon()
        {
            _notifyIcon = new System.Windows.Forms.NotifyIcon();
            using (Stream iconStream = System.Windows.Application
                       .GetResourceStream(new Uri(
                           $"pack://application:,,,/{Assembly.GetEntryAssembly().GetName().Name};component/clickshow.ico"))
                       .Stream)
            {
                _notifyIcon.Icon = new System.Drawing.Icon(iconStream);
            }

            _notifyIcon.BalloonTipText = "ClickShow++\n" + L("trayBalloon");
            _notifyIcon.Text = "ClickShow++";
            _notifyIcon.MouseClick += NotifyIconOnClick;
            _notifyIcon.BalloonTipClicked += (sender, args) =>
            {
                if (!_balloonOpensUpdateSettings)
                {
                    return;
                }

                _balloonOpensUpdateSettings = false;
                Dispatcher.InvokeAsync(ShowUpdateSettings);
            };
            _notifyIcon.Visible = true;

            _trayMenu = new System.Windows.Controls.ContextMenu
            {
                StaysOpen = false
            };
            _openSettingsMenuItem = new System.Windows.Controls.MenuItem
            {
                Header = L("trayOpenSettings")
            };
            _openSettingsMenuItem.Click += (sender, args) => ShowSettingsWindow();

            _updateMenuItem = new System.Windows.Controls.MenuItem
            {
                Visibility = Visibility.Collapsed
            };
            _updateMenuItem.Click += (sender, args) => ShowUpdateSettings();
            _updateMenuSeparator = new System.Windows.Controls.Separator
            {
                Visibility = Visibility.Collapsed
            };

            _pauseMenuItem = new System.Windows.Controls.MenuItem
            {
                Header = L("showRipples"),
                IsCheckable = true,
                IsChecked = true
            };
            _pauseMenuItem.Click += (sender, args) =>
            {
                var enabled = _pauseMenuItem.IsChecked;
                _trayPauseRipples = !enabled;
                if (RipplesSwitch != null && RipplesSwitch.IsChecked != enabled)
                {
                    RipplesSwitch.IsChecked = enabled;
                }
                RefreshTrayTooltip();
            };

            _hoverDotMenuItem = new System.Windows.Controls.MenuItem
            {
                Header = L("secHoverDot"),
                IsCheckable = true,
                IsChecked = Setting?.ActiveAppearance.EnableHoverDot == true
            };
            _hoverDotMenuItem.Click += (sender, args) =>
            {
                if (Setting != null)
                {
                    Setting.ActiveAppearance.EnableHoverDot = _hoverDotMenuItem.IsChecked;
                }
                RefreshTrayTooltip();
            };

            _exitMenuItem = new System.Windows.Controls.MenuItem
            {
                Header = L("trayExit")
            };
            _exitMenuItem.Click += (sender, args) =>
            {
                _forceClose = true;
                this.Close();
            };

            _trayMenu.Items.Add(_updateMenuItem);
            _trayMenu.Items.Add(_updateMenuSeparator);
            _trayMenu.Items.Add(_openSettingsMenuItem);
            _trayMenu.Items.Add(_pauseMenuItem);
            _trayMenu.Items.Add(_hoverDotMenuItem);
            _trayMenu.Items.Add(new System.Windows.Controls.Separator());
            _trayMenu.Items.Add(_exitMenuItem);
            _trayMenu.Opened += (sender, args) =>
            {
                if (_pauseMenuItem == null)
                {
                    return;
                }
                _pauseMenuItem.IsEnabled = _mouseHook != null && _mouseHook.IsStarted;
                _pauseMenuItem.IsChecked = !_trayPauseRipples;
                _hoverDotMenuItem.IsEnabled = _mouseHook != null && _mouseHook.IsStarted;
                _hoverDotMenuItem.IsChecked = Setting?.ActiveAppearance.EnableHoverDot == true;
                RefreshUpdateIndicators();
            };
        }

        private void NotifyIconOnClick(object sender, EventArgs e)
        {
            if (e is System.Windows.Forms.MouseEventArgs me && me.Button == System.Windows.Forms.MouseButtons.Left)
            {
                ShowSettingsWindow();
            }
            else if (e is System.Windows.Forms.MouseEventArgs right && right.Button == System.Windows.Forms.MouseButtons.Right)
            {
                Dispatcher.InvokeAsync(() =>
                {
                    if (_trayMenu == null)
                    {
                        return;
                    }
                    _pauseMenuItem.IsEnabled = _mouseHook != null && _mouseHook.IsStarted;
                    _pauseMenuItem.IsChecked = !_trayPauseRipples;
                    _hoverDotMenuItem.IsEnabled = _mouseHook != null && _mouseHook.IsStarted;
                    _hoverDotMenuItem.IsChecked = Setting?.ActiveAppearance.EnableHoverDot == true;
                    RefreshUpdateIndicators();
                    _trayMenu.PlacementTarget = this;
                    _trayMenu.Placement = PlacementMode.MousePoint;
                    _trayMenu.IsOpen = true;
                });
            }
        }

        private void RefreshTrayTooltip()
        {
            if (_notifyIcon == null)
            {
                return;
            }

            var appearance = Setting?.ActiveAppearance;
            var hookReady = _mouseHook?.IsStarted == true;
            var rippleOn = hookReady
                           && !_trayPauseRipples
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

            _notifyIcon.Text = text;
        }

        private void RipplesSwitch_Changed(object sender, RoutedEventArgs e)
        {
            var enabled = RipplesSwitch.IsChecked == true;
            _trayPauseRipples = !enabled;
            if (_pauseMenuItem != null && _pauseMenuItem.IsChecked != enabled)
            {
                _pauseMenuItem.IsChecked = enabled;
            }
            RefreshTrayTooltip();
        }

        private void Nav_Checked(object sender, RoutedEventArgs e)
        {
            if (AppearancePage == null || SilencePage == null || GeneralPage == null)
            {
                return;
            }
            var tag = (sender as RadioButton)?.Tag as string;
            if (!string.IsNullOrEmpty(tag))
            {
                _currentSectionKey = tag;
                OnPropertyChanged(nameof(CurrentSectionLabel));
            }
            AppearancePage.Visibility = tag == "Appearance" ? Visibility.Visible : Visibility.Collapsed;
            SilencePage.Visibility = tag == "Silence" ? Visibility.Visible : Visibility.Collapsed;
            GeneralPage.Visibility = tag == "General" ? Visibility.Visible : Visibility.Collapsed;

            var target = tag == "Silence" ? SilencePage : tag == "General" ? GeneralPage : AppearancePage;
            target.BeginAnimation(OpacityProperty, null);
            target.Opacity = 1;
            if (IsLoaded && SystemParameters.ClientAreaAnimation)
            {
                target.Opacity = 0;
                target.BeginAnimation(
                    OpacityProperty,
                    new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(120))
                    {
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                    });
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void OpenRepo_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo("https://github.com/zhonglixun/ClickShowPlusPlus") { UseShellExecute = true });
            }
            catch
            {
            }
        }

        /// <summary>从托盘或第二个实例唤出设置窗口。</summary>
        public void ShowSettingsWindow()
        {
            if (WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }
            if (!IsVisible)
            {
                this.Show();
            }
            if (WindowState != WindowState.Normal)
            {
                WindowState = WindowState.Normal;
            }
            this.Activate();
        }

        #endregion

        #region 窗口事件

        private void OnClosing(object sender, CancelEventArgs e)
        {
            CaptureWindowSize();
            SaveSettings();
            if (!_forceClose)
            {
                e.Cancel = true;
                this.Hide();
                MaybeNotifyUpdateAvailable();
            }
        }

        private void OnClosed(object sender, EventArgs e)
        {
            SaveSettings();
            if (_mouseHook != null)
            {
                _mouseHook.MouseMove -= MouseHookOnMouseMove;
                _mouseHook.MouseDown -= MouseHookOnMouseDown;
                _mouseHook.MouseUp -= MouseHookOnMouseUp;
                _mouseHook.MouseWheel -= MouseHookOnMouseWheel;
                _mouseHook.MouseHWheel -= MouseHookOnMouseHWheel;
                _mouseHook.Stop();
            }

            _captureArmed = false;

            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
            }

            foreach (var x in _clickIndicators)
            {
                x.Close();
            }

            CloseScrollFeedback();
            CancelAllHoldFeedback();
            foreach (var state in _buttonStates.Values)
            {
                CancelHoldDelay(state);
            }
            CancelPreviewHold();
            _hoverDot?.Close();
            _captureOverlay?.Close();
            _previewOverlay?.Close();
            _previewOverlay = null;
            _holdWatchdog?.Stop();
        }

        private void OnStateChanged(object sender, EventArgs e)
        {
            UpdateMaximizeIcon();
            UpdateWindowChromeSurface();
            if (WindowState == WindowState.Minimized)
            {
                this.Hide();
                MaybeNotifyUpdateAvailable();
            }
        }

        private void UpdateWindowChromeSurface()
        {
            if (RootSurface == null)
            {
                return;
            }
            var maximized = WindowState == WindowState.Maximized;
            RootSurface.CornerRadius = maximized ? new CornerRadius(0) : new CornerRadius(8);
            RootSurface.BorderThickness = maximized ? new Thickness(0) : new Thickness(1);
        }

        private void UpdateMaximizeIcon()
        {
            if (MaxIcon == null)
            {
                return;
            }
            var maximized = WindowState == WindowState.Maximized;
            MaxIcon.Visibility = maximized ? Visibility.Collapsed : Visibility.Visible;
            RestoreIcon.Visibility = maximized ? Visibility.Visible : Visibility.Collapsed;
            var label = L(maximized ? "restoreButton" : "maximizeButton");
            if (MaximizeButton != null)
            {
                AutomationProperties.SetName(MaximizeButton, label);
                MaximizeButton.ToolTip = label;
            }
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                ToggleMaximize();
                return;
            }
            try
            {
                DragMove();
            }
            catch
            {
            }
        }

        private void TitleMinimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void TitleMaximize_Click(object sender, RoutedEventArgs e)
        {
            ToggleMaximize();
        }

        private void TitleClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void ToggleMaximize()
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        public void MoveWindowWrapper(Window window, int X, int Y, int nWidth, int nHeight)
        {
            var handle = new WindowInteropHelper(window).Handle;
            WindowHelper.SetWindowPos(handle,
                (IntPtr)WindowHelper.SpecialWindowHandles.HWND_TOPMOST,
                X, Y,
                nWidth, nHeight,
                WindowHelper.SetWindowPosFlags.SWP_NOACTIVATE
            );
        }

        private void MoveWindowOnly(Window window, int X, int Y)
        {
            var handle = new WindowInteropHelper(window).Handle;
            WindowHelper.SetWindowPos(handle,
                (IntPtr)WindowHelper.SpecialWindowHandles.HWND_TOPMOST,
                X,
                Y,
                0,
                0,
                WindowHelper.SetWindowPosFlags.SWP_NOACTIVATE
                | WindowHelper.SetWindowPosFlags.SWP_NOSIZE
                | WindowHelper.SetWindowPosFlags.SWP_NOZORDER);
        }

        #endregion

        #region 设置应用

        private void ApplySettings()
        {
            try
            {
                var appearance = Setting.ActiveAppearance;
                App.ApplyAccentPreset(
                    Setting.AccentColor,
                    App.IsCurrentThemeLight,
                    Setting.CustomAccentColor);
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
                OnPropertyChanged(nameof(ScrollFeedbackBrush));
                RefreshTrayTooltip();
            }
            catch (Exception ex)
            {
                _notifyIcon.ShowBalloonTip(2000, "ClickShow", L("applyError") + ex.Message, System.Windows.Forms.ToolTipIcon.Warning);
            }
        }

        #endregion

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
