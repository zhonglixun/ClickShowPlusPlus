using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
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

        private readonly ClickShowRuntime _runtime;
        private ObservableCollection<FrameRateOption> _frameRateOptions;
        private bool _suppressRadioEvents;
        private bool _suppressScrollColorEvents;
        private bool _suppressHexSync;
        private CaptureOverlay _captureOverlay;
        private Version _updateAvailable;
        private bool _isDownloading;
        // idle / found / downloading / downloadFailed / verifyFailed / latest / checkFailed
        private string _updateStatus = "idle";
        private string _updateTag = "";
        private CancellationTokenSource _previewHoldCancellation;
        private System.Windows.Shapes.Ellipse _previewHoldRing;
        private ScaleTransform _previewHoldScale;
        private MouseButtons _previewHoldButton;
        private System.Windows.Point _previewHoldPoint;
        private System.Windows.Point _previewDownPoint;
        private long _previewDownTimeTicks;
        private bool _previewHoldFinishing;
        private PreviewOverlayWindow _previewOverlay;
        private static readonly string OwnProcessExe = (Process.GetCurrentProcess().ProcessName + ".exe").ToLowerInvariant();
        private const int MaxNotifyIconTextLength = 127;
        private bool _checkingUpdate;

        private AppearanceSetting _editing;
        private string _editingKey = "Light";
        private string _currentSectionKey = "Appearance";
        private ObservableCollection<ProcessEntry> _processList = new ObservableCollection<ProcessEntry>();

        public AppSetting Setting
        {
            get => _runtime.Setting;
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
            get => _runtime.AutoStart;
            set
            {
                _runtime.AutoStart = value;
                OnPropertyChanged(nameof(AutoStart));
            }
        }

        public MainWindow(ClickShowRuntime runtime)
        {
            _runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
            _suppressRadioEvents = true;
            _suppressHexSync = true;
            InitializeComponent();
            _suppressRadioEvents = false;
            _suppressHexSync = false;
            AttachRuntimeEvents();
            _runtime.EffectSuppressionProvider =
                point => IsPointInsidePreview(point.X, point.Y);
            // 自绘标题栏后窗口要能真正最大化，这里只限制初始尺寸，不再限制最大尺寸
            ApplyResponsiveMinimumSize();
            Height = Math.Min(800, Math.Max(MinHeight, SystemParameters.WorkArea.Height - 60));
            Width = Math.Min(1120, Math.Max(MinWidth, SystemParameters.WorkArea.Width - 60));
            DataContext = this;
            SourceInitialized += OnSourceInitialized;
            Closing += OnClosing;
            Closed += OnClosed;
            StateChanged += OnStateChanged;
        }

        private void AttachRuntimeEvents()
        {
            _runtime.SettingsChanged += Runtime_SettingsChanged;
            _runtime.AutoStartChanged += Runtime_AutoStartChanged;
            _runtime.UpdateAvailabilityChanged += Runtime_UpdateAvailabilityChanged;
            _runtime.RipplePauseChanged += Runtime_RipplePauseChanged;
        }

        private void DetachRuntimeEvents()
        {
            _runtime.SettingsChanged -= Runtime_SettingsChanged;
            _runtime.AutoStartChanged -= Runtime_AutoStartChanged;
            _runtime.UpdateAvailabilityChanged -= Runtime_UpdateAvailabilityChanged;
            _runtime.RipplePauseChanged -= Runtime_RipplePauseChanged;
        }

        private void Runtime_SettingsChanged(object sender, EventArgs e)
        {
            OnPropertyChanged(nameof(ScrollFeedbackBrush));
            _runtime.RefreshTrayTooltip();
        }

        private void Runtime_AutoStartChanged(object sender, EventArgs e)
        {
            OnPropertyChanged(nameof(AutoStart));
        }

        private void Runtime_UpdateAvailabilityChanged(object sender, EventArgs e)
        {
            SyncUpdateFromRuntime();
        }

        private void Runtime_RipplePauseChanged(object sender, EventArgs e)
        {
            if (RipplesSwitch != null)
            {
                RipplesSwitch.IsChecked = !_runtime.TrayPauseRipples;
            }
        }

        /// <summary>取当前语言的文案，找不到键时回退键名。</summary>
        private string L(string key)
        {
            return TryFindResource(key) as string ?? key;
        }

        #region 加载/保存

        /// <summary>把常驻运行时中的当前设置绑定到本次设置窗口。</summary>
        public void InitializeSettingsView()
        {
            ApplyStoredWindowSize();
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            RefreshLocalizedChrome();
            VersionText.Text = $"v{version.ToString(3)}";
            SidebarVersion.Text = "v" + version.ToString(3);
            ApplyUpdateTexts();
            RefreshScrollColorModeOptions();
            BindSetting();
            _runtime.RefreshTrayTooltip();
            SyncUpdateFromRuntime();
        }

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
            _runtime.RefreshTrayTooltip();
        }


        /// <summary>统一替换设置对象，确保旧对象的 PropertyChanged 订阅被释放。</summary>
        private void ReplaceSetting(AppSetting next)
        {
            _runtime.ReplaceSetting(next);
            OnPropertyChanged(nameof(Setting));
            OnPropertyChanged(nameof(Editing));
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
            RipplesSwitch.IsChecked = !_runtime.TrayPauseRipples;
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
            _runtime.RefreshTrayTooltip();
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
            _runtime.SaveSettings();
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
            if (_suppressRadioEvents
                || Setting == null
                || sender is not RadioButton radio
                || radio.Tag is not string code)
            {
                return;
            }
            _editingKey = code;
            Editing = _editingKey == "Dark" ? Setting.Dark : Setting.Light;
            OnPropertyChanged(nameof(HoverDotSidebarLabel));
            RefreshScrollColorModeOptions();
            SyncAllHexBoxes();
            SetEasingSelection();
            SetPresetSelection();
        }

        #endregion


        #region 点击波纹效果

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
            var startSize = size * NativeClickIndicator.ClickStartScale;
            var circle = new System.Windows.Shapes.Ellipse
            {
                Width = startSize,
                Height = startSize,
                Stroke = stroke,
                StrokeThickness = NativeClickIndicator.ClickStrokeDip
            };
            EnsurePreviewOverlayOpen();
            _previewOverlay.Canvas.Children.Add(circle);
            System.Windows.Controls.Canvas.SetLeft(circle, center.X - startSize / 2);
            System.Windows.Controls.Canvas.SetTop(circle, center.Y - startSize / 2);

            var duration = new Duration(TimeSpan.FromSeconds(Editing.RippleDurationMs / 1000.0));
            var fade = new DoubleAnimation(0, duration);
            var growWidth = new DoubleAnimation(size, duration)
            {
                EasingFunction = RippleEasingFactory.Create(Editing.RippleEasing)
            };
            var growHeight = new DoubleAnimation(size, duration)
            {
                EasingFunction = RippleEasingFactory.Create(Editing.RippleEasing)
            };
            var moveLeft = new DoubleAnimation(center.X - size / 2, duration)
            {
                EasingFunction = RippleEasingFactory.Create(Editing.RippleEasing)
            };
            var moveTop = new DoubleAnimation(center.Y - size / 2, duration)
            {
                EasingFunction = RippleEasingFactory.Create(Editing.RippleEasing)
            };
            var frameRate = ResolvePreviewFrameRate();
            Timeline.SetDesiredFrameRate(fade, frameRate);
            Timeline.SetDesiredFrameRate(growWidth, frameRate);
            Timeline.SetDesiredFrameRate(growHeight, frameRate);
            Timeline.SetDesiredFrameRate(moveLeft, frameRate);
            Timeline.SetDesiredFrameRate(moveTop, frameRate);
            circle.BeginAnimation(OpacityProperty, fade);
            circle.BeginAnimation(System.Windows.FrameworkElement.WidthProperty, growWidth);
            circle.BeginAnimation(System.Windows.FrameworkElement.HeightProperty, growHeight);
            circle.BeginAnimation(System.Windows.Controls.Canvas.LeftProperty, moveLeft);
            circle.BeginAnimation(System.Windows.Controls.Canvas.TopProperty, moveTop);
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

        private bool IsPointInsidePreview(int screenX, int screenY)
        {
            if (!IsLoaded
                || PreviewArea == null
                || PreviewArea.ActualWidth <= 0
                || PreviewArea.ActualHeight <= 0)
            {
                return false;
            }

            var topLeft = PreviewArea.PointToScreen(new System.Windows.Point(0, 0));
            var bottomRight = PreviewArea.PointToScreen(new System.Windows.Point(
                PreviewArea.ActualWidth,
                PreviewArea.ActualHeight));
            return screenX >= topLeft.X
                && screenX < bottomRight.X
                && screenY >= topLeft.Y
                && screenY < bottomRight.Y;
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
            var holdScale = NativeClickIndicator.HoldStartScale;
            var ring = new System.Windows.Shapes.Ellipse
            {
                Width = size,
                Height = size,
                Stroke = buttonSetting.Color.ToBrush(),
                StrokeThickness = NativeClickIndicator.HoldStrokeDip / holdScale,
                Opacity = 0.68,
                RenderTransformOrigin = new System.Windows.Point(0.5, 0.5)
            };
            var scale = new ScaleTransform(holdScale, holdScale);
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
            var opacityPulse = new DoubleAnimation(0.68, 0.88, new Duration(TimeSpan.FromMilliseconds(900)))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            var scalePulse = new DoubleAnimation(
                holdScale * 0.985,
                holdScale * 1.025,
                new Duration(TimeSpan.FromMilliseconds(900)))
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
            var stroke = new DoubleAnimation(
                NativeClickIndicator.ClickStrokeDip,
                duration);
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

        #region 滚轮预览

        private void PlayScrollPreview_Click(object sender, RoutedEventArgs e)
        {
            ScrollDistancePreviewControl?.Play();
        }


        #endregion

        #region 侧栏/导航


        private void RipplesSwitch_Changed(object sender, RoutedEventArgs e)
        {
            var enabled = RipplesSwitch.IsChecked == true;
            _runtime.TrayPauseRipples = !enabled;
            _runtime.RefreshTrayTooltip();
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
        }

        private void OnClosed(object sender, EventArgs e)
        {
            SaveSettings();
            DetachRuntimeEvents();
            _runtime.EffectSuppressionProvider = null;
            ThemeWatcher.ThemeChanged -= OnSystemThemeChanged;
            _runtime.CaptureArmed = false;

            CancelPreviewHold();
            _captureOverlay?.Close();
            _previewOverlay?.Close();
            _previewOverlay = null;
            Dispatcher.BeginInvoke(
                DispatcherPriority.ApplicationIdle,
                new Action(() =>
                {
                    GC.Collect(2, GCCollectionMode.Optimized, blocking: false);
                    GC.WaitForPendingFinalizers();
                    GC.Collect(2, GCCollectionMode.Optimized, blocking: false);
                }));
        }

        private void OnStateChanged(object sender, EventArgs e)
        {
            UpdateMaximizeIcon();
            UpdateWindowChromeSurface();
            if (WindowState == WindowState.Minimized)
            {
                this.Hide();
                Dispatcher.InvokeAsync(Close);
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
            App.ApplyAccentPreset(
                Setting.AccentColor,
                App.IsCurrentThemeLight,
                Setting.CustomAccentColor);
            _runtime.ApplySettings();
            OnPropertyChanged(nameof(ScrollFeedbackBrush));
            _runtime.RefreshTrayTooltip();
        }

        #endregion

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
