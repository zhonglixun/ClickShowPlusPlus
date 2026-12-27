using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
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
using ClickShow.MouseHook;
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
    public sealed class EnumSelectionConverter : System.Windows.Data.IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            value is Enum selected && selected.Equals(parameter);

        // A radio group also unchecks the old item. Only the newly checked item writes the model.
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            value is true && parameter is Enum choice && targetType.IsInstanceOfType(choice)
                ? choice : System.Windows.Data.Binding.DoNothing;
    }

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
        public sealed class SideButtonRuleView
        {
            public SideButtonRuleView(SideButtonRule rule, string display, string removeLabel)
            {
                Rule = rule;
                Display = display;
                RemoveLabel = removeLabel;
            }

            public SideButtonRule Rule { get; }
            public string Display { get; }
            public string RemoveLabel { get; }
        }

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
        private bool _closed;
        private System.Drawing.Rectangle _previewBounds;
        private static readonly string OwnProcessExe = (Process.GetCurrentProcess().ProcessName + ".exe").ToLowerInvariant();
        private const int MaxNotifyIconTextLength = 127;
        private bool _checkingUpdate;
        private int _sideButtonCaptureIndex;

        private AppearanceSetting _editing;
        private string _editingKey = "Light";
        private string _currentSectionKey = "Appearance";
        private ObservableCollection<ProcessEntry> _processList = new ObservableCollection<ProcessEntry>();
        private ObservableCollection<ProcessEntry> _whitelistList = new ObservableCollection<ProcessEntry>();
        private bool _captureWhitelist;
        public ObservableCollection<SideButtonRuleView> SideButtonRuleItems { get; } =
            new ObservableCollection<SideButtonRuleView>();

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
                OnPropertyChanged(nameof(RippleSizeSummary));
                OnPropertyChanged(nameof(RippleDurationSummary));
                UpdateModifiedLinks();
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

        /// <summary>数值旁的人话档位，避免只看到裸 px / ms。</summary>
        public string RippleSizeSummary
        {
            get
            {
                var size = Editing?.IndicatorSize ?? 150;
                var key = size <= 118 ? "rippleSizeFeelCompact"
                    : size <= 178 ? "rippleSizeFeelBalanced"
                    : "rippleSizeFeelBold";
                return $"{size:0} px · {L(key)}";
            }
        }

        public string RippleDurationSummary
        {
            get
            {
                var duration = Editing?.RippleDurationMs ?? 400;
                var key = duration <= 320 ? "rippleDurationFeelQuick"
                    : duration <= 450 ? "rippleDurationFeelNatural"
                    : duration <= 560 ? "rippleDurationFeelCalm"
                    : "rippleDurationFeelSlow";
                return $"{duration:0} ms · {L(key)}";
            }
        }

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

            if (option.Value == "Custom" && !PickScrollFeedbackColor(Editing.ScrollFeedbackColor))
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

        private bool PickScrollFeedbackColor(string initialColor = null)
        {
            var profile = Editing;
            var dialog = new ClickShow.UI.ColorPickerDialog(initialColor ?? ResolveScrollFeedbackColorHex(profile))
            {
                Owner = this
            };
            if (dialog.ShowDialog() != true || !ReferenceEquals(profile, Editing)
                || !SettingsStore.IsValidColor(dialog.SelectedColorHex))
            {
                return false;
            }

            profile.ScrollFeedbackColor = dialog.SelectedColorHex;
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

        public ObservableCollection<ProcessEntry> WhitelistList
        {
            get => _whitelistList;
            private set { _whitelistList = value; OnPropertyChanged(nameof(WhitelistList)); }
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
            InitializeLayout();
            InitializeSearchBehavior();
            _suppressRadioEvents = false;
            _suppressHexSync = false;
            AttachRuntimeEvents();
            Loaded += (_, _) => RefreshPreview(true);
            PreviewArea.SizeChanged += (_, _) => RefreshPreview();
            PreviewArea.IsVisibleChanged += (_, _) => RefreshPreview();
            PreviewArea.LayoutUpdated += PreviewLayoutUpdated;
            if (!_runtime.HookStarted)
            {
                PreviewArea.MouseEnter += PreviewArea_MouseMove;
                PreviewArea.MouseMove += PreviewArea_MouseMove;
                PreviewArea.MouseLeave += PreviewArea_MouseLeave;
            }
            LocationChanged += (_, _) => RefreshPreview();
            Deactivated += (_, _) =>
            {
                _previewBounds = default;
                _runtime.Effects?.SetPreview(IntPtr.Zero, default, null);
                HidePresetHoverPreview();
            };
            Activated += (_, _) => RefreshPreview(true);
            // 自绘标题栏后窗口要能真正最大化，这里只限制初始尺寸，不再限制最大尺寸
            ApplyResponsiveMinimumSize();
            Height = Math.Min(800, Math.Max(MinHeight, SystemParameters.WorkArea.Height - 60));
            Width = Math.Min(1120, Math.Max(MinWidth, SystemParameters.WorkArea.Width - 60));
            DataContext = this;
            SourceInitialized += OnSourceInitialized;
            DwmHelper.AttachBackdrop(this, RootSurface, "ShellSurface");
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
            _runtime.SideButtonCaptured += Runtime_SideButtonCaptured;
            _runtime.UnknownSideButtonChordChanged += Runtime_UnknownSideButtonChordChanged;
        }

        private void DetachRuntimeEvents()
        {
            _runtime.SettingsChanged -= Runtime_SettingsChanged;
            _runtime.AutoStartChanged -= Runtime_AutoStartChanged;
            _runtime.UpdateAvailabilityChanged -= Runtime_UpdateAvailabilityChanged;
            _runtime.RipplePauseChanged -= Runtime_RipplePauseChanged;
            _runtime.SideButtonCaptured -= Runtime_SideButtonCaptured;
            _runtime.UnknownSideButtonChordChanged -= Runtime_UnknownSideButtonChordChanged;
        }

        private void Runtime_SettingsChanged(object sender, EventArgs e)
        {
            OnPropertyChanged(nameof(ScrollFeedbackBrush));
            OnPropertyChanged(nameof(RippleSizeSummary));
            OnPropertyChanged(nameof(RippleDurationSummary));
            UpdateModifiedLinks();
            UpdatePresetHoverPreviewContent();
            RefreshPreview(true);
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

        /// <summary>在设置窗口底部显示一条短暂的窗口内反馈，不触发系统通知。</summary>
        public void ShowInlineNotice(
            NoticeSeverity severity,
            string message,
            string actionLabel = null,
            Action action = null,
            TimeSpan? duration = null)
        {
            if (string.IsNullOrWhiteSpace(message) || InlineNoticeBar == null)
            {
                return;
            }
            InlineNoticeBar.Show(new AppNotice
            {
                Severity = severity,
                Body = message,
                ActionLabel = actionLabel,
                Action = action,
                Duration = duration
            });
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
                if (!_runtime.HookStarted) source.AddHook(PreviewWheelProc);
            }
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

        internal void OnSystemThemeChanged()
        {
            _runtime.RefreshTrayTooltip();
            if (Setting.ProfileMode == ProfileMode.System) AlignEditingToMode();
        }

        private void ReplaceSetting(AppSetting next)
        {
            var previous = Setting;
            // These belong to the current installation, not the imported profile.
            next.Language = previous.Language;
            next.OnboardingCompleted = previous.OnboardingCompleted;
            next.LastNotifiedVersion = previous.LastNotifiedVersion;
            SettingsStore.Validate(next);
            try
            {
                InstallSetting(next);
                SettingsStore.Save(next);
            }
            catch
            {
                if (!ReferenceEquals(Setting, previous)) InstallSetting(previous);
                throw;
            }
        }

        private void InstallSetting(AppSetting next)
        {
            _runtime.ReplaceSetting(next);
            OnPropertyChanged(nameof(Setting));
            BindSetting();
            ApplySettings();
        }

        /// <summary>把当前 Setting 绑定到界面（切套/导入/重置后调用）。</summary>
        private void BindSetting()
        {
            (Setting.EnableGlow ? GlowEffect : ClassicEffect).IsChecked = true;
            _suppressRadioEvents = true;
            ModeSystemRadio.IsChecked = Setting.ProfileMode == ProfileMode.System;
            ModeLightRadio.IsChecked = Setting.ProfileMode == ProfileMode.Light;
            ModeDarkRadio.IsChecked = Setting.ProfileMode == ProfileMode.Dark;
            _suppressRadioEvents = false;

            ProcessList = new ObservableCollection<ProcessEntry>(
                Setting.SilentProcesses.Select(name =>
                    new ProcessEntry(name, ProcessIconResolver.Resolve(name))));
            WhitelistList = new ObservableCollection<ProcessEntry>(
                Setting.SilentWhitelist.Select(name =>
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
            RefreshPreview(true);
            RipplesSwitch.IsChecked = !_runtime.TrayPauseRipples;
            LanguageCombo.ItemsSource = Languages.NativeNames.Select(pair => pair.Value).ToList();
            LanguageCombo.SelectedIndex = Math.Max(0, Languages.NativeNames.FindIndex(pair => pair.Key == Setting.Language));
            RefreshSideButtonUi();
            UpdateModifiedLinks();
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
            RefreshSideButtonUi();
            OnPropertyChanged(nameof(RippleSizeSummary));
            OnPropertyChanged(nameof(RippleDurationSummary));
            UpdatePresetHoverPreviewContent();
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
            if (WhitelistMessage != null)
            {
                WhitelistMessage.Visibility = Visibility.Collapsed;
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
            UpdatePresetHoverPreviewContent();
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
        }

        private void Effect_Click(object sender, RoutedEventArgs e)
        {
            Setting.EnableGlow = sender == GlowEffect;
            UpdatePresetHoverPreviewContent();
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
            RefreshPreview(true);
            UpdatePresetHoverPreviewContent();
        }

        #endregion


        #region 点击波纹效果

        // Preview clicks share the native input, gesture and drawing paths. Publish only
        // the visible physical rectangle, never send WPF objects to the effects thread.
        private void RefreshPreview(bool force = false)
        {
            if (!IsLoaded || _closed || _runtime.Effects == null) return;
            var bounds = System.Drawing.Rectangle.Empty;
            if (Editing != null && IsActive && PreviewArea.IsVisible && WindowState != WindowState.Minimized
                && PresentationSource.FromVisual(PreviewArea) != null)
            {
                bounds = System.Drawing.Rectangle.Intersect(ScreenBounds(PreviewArea), ScreenBounds(AppearancePage));
            }
            if (!force && bounds == _previewBounds) return;
            _previewBounds = bounds;
            if (bounds.Width <= 0 || bounds.Height <= 0)
                _runtime.Effects.SetPreview(IntPtr.Zero, default, null);
            else
                _runtime.Effects.SetPreview(new WindowInteropHelper(this).Handle, bounds,
                    EffectStyle.Capture(Editing, Setting));
        }

        private void PreviewLayoutUpdated(object sender, EventArgs e) => RefreshPreview();

        private static System.Drawing.Rectangle ScreenBounds(FrameworkElement element)
        {
            var start = element.PointToScreen(new System.Windows.Point());
            var end = element.PointToScreen(new System.Windows.Point(element.ActualWidth, element.ActualHeight));
            return System.Drawing.Rectangle.FromLTRB((int)Math.Ceiling(start.X), (int)Math.Ceiling(start.Y),
                (int)Math.Floor(end.X), (int)Math.Floor(end.Y));
        }

        // Only the hookless fallback uses WPF pointer events. The native renderer
        // still schedules frames, samples the tip and clips them to the preview.
        private EffectRenderer LocalPreviewEffects =>
            !_closed && IsActive && !_runtime.HookStarted && !_runtime.CaptureArmed
                ? _runtime.Effects : null;

        private Point PreviewPoint(System.Windows.Input.MouseEventArgs e)
        {
            var point = PreviewArea.PointToScreen(e.GetPosition(PreviewArea));
            return new Point((int)Math.Round(point.X), (int)Math.Round(point.Y));
        }

        private void PreviewArea_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (LocalPreviewEffects is not { WantsMotionEvents: true } effects) return;
            var point = PreviewPoint(e);
            if (_previewBounds.Contains(point)) effects.Move(point.X, point.Y);
        }

        private void PreviewArea_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (!_runtime.HookStarted) _runtime.Effects?.LeavePreview();
        }

        // WPF has no horizontal wheel event. Observe both axes once, without
        // consuming the message or blocking the settings page's own scrolling.
        private IntPtr PreviewWheelProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg is NativeMethods.WM_MOUSEWHEEL or NativeMethods.WM_MOUSEHWHEEL
                && LocalPreviewEffects is { } effects
                && TryPreviewWheel(wParam, lParam, _previewBounds, out var point, out var delta))
                effects.Scroll(msg == NativeMethods.WM_MOUSEWHEEL, point, delta);
            return IntPtr.Zero;
        }

        internal static bool TryPreviewWheel(IntPtr wParam, IntPtr lParam, System.Drawing.Rectangle bounds,
            out Point point, out int delta)
        {
            // Both wheel messages use physical screen coordinates, including
            // negative values on displays left of or above the primary display.
            var position = lParam.ToInt64();
            point = new Point(unchecked((short)position), unchecked((short)(position >> 16)));
            delta = unchecked((short)(wParam.ToInt64() >> 16));
            return delta != 0 && bounds.Contains(point);
        }

        private void PreviewArea_MouseDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            // A settings-only window can exist before any renderer has started.
            // With a live hook the same press is already on the input thread.
            if (LocalPreviewEffects is not { } effects) return;
            RefreshPreview(true);
            if (PreviewArea.CaptureMouse())
                ForwardPreviewButton(effects, e, true);
        }

        private void PreviewArea_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!PreviewArea.IsMouseCaptured) return;
            try
            {
                if (!_runtime.HookStarted && _runtime.Effects is { } effects)
                    ForwardPreviewButton(effects, e, false);
            }
            finally
            {
                PreviewArea.ReleaseMouseCapture();
            }
        }

        private void ForwardPreviewButton(EffectRenderer effects, MouseButtonEventArgs e, bool down)
        {
            var button = e.ChangedButton switch
            {
                MouseButton.Right => MouseButtons.Right,
                MouseButton.Middle => MouseButtons.Middle,
                MouseButton.XButton1 => MouseButtons.XButton1,
                MouseButton.XButton2 => MouseButtons.XButton2,
                _ => MouseButtons.Left
            };
            effects.Button(button, PreviewPoint(e), down);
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
            UpdatePresetHoverPreviewContent();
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
                UpdatePresetHoverPreviewContent();
            }
        }

        #endregion

        #endregion

        #region 滚轮预览

        private void PlayScrollPreview_Click(object sender, RoutedEventArgs e)
        {
            if (ScrollDistancePreviewControl.IsPlaying) ScrollDistancePreviewControl.Stop();
            else ScrollDistancePreviewControl.Play();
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
            if (tag != "Appearance") HidePresetHoverPreview();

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
            if (_runtime.PendingUnknownChord != null && NavGeneral != null)
            {
                NavGeneral.IsChecked = true;
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
                {
                    if (!_closed && _runtime.PendingUnknownChord != null)
                    {
                        SideButtonUnknownPanel?.BringIntoView();
                    }
                }));
            }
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
            _closed = true;
            HidePresetHoverPreview();
            ScrollDistancePreviewControl.Stop();
            PreviewArea.LayoutUpdated -= PreviewLayoutUpdated;
            DetachRuntimeEvents();
            _runtime.Effects?.SetPreview(IntPtr.Zero, default, null);
            _runtime.CaptureArmed = false;
            _sideButtonCaptureIndex = 0;
            _runtime.CancelSideButtonCapture();
            _captureOverlay?.Close();
        }

        private void OnStateChanged(object sender, EventArgs e)
        {
            UpdateMaximizeIcon();
            UpdateWindowChromeSurface();
            if (WindowState == WindowState.Minimized)
            {
                HidePresetHoverPreview();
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

        #endregion

        #region 侧键识别

        private void SideButtonRecord_Click(object sender, RoutedEventArgs e)
        {
            if (Setting == null
                || sender is not Button button
                || button.Tag is not string tag
                || !int.TryParse(tag, out var index))
            {
                return;
            }
            index = index == 2 ? 2 : 1;
            if (_sideButtonCaptureIndex == index)
            {
                _sideButtonCaptureIndex = 0;
                _runtime.CancelSideButtonCapture();
                RefreshSideButtonUi();
                return;
            }
            _sideButtonCaptureIndex = index;
            _runtime.BeginSideButtonCapture(index);
            RefreshSideButtonUi();
        }

        private void SideButtonClear_Click(object sender, RoutedEventArgs e)
        {
            if (Setting == null
                || sender is not Button button
                || button.Tag is not string tag
                || !int.TryParse(tag, out var index))
            {
                return;
            }
            index = index == 2 ? 2 : 1;
            if (_sideButtonCaptureIndex == index)
            {
                _sideButtonCaptureIndex = 0;
                _runtime.CancelSideButtonCapture();
            }
            if (index == 1)
            {
                Setting.SideButton1Trigger = "";
                if (SideButtonTrigger.IsNativeButton(Setting.SideButton2Trigger))
                    Setting.SideButton2Trigger = "";
            }
            else
            {
                Setting.SideButton2Trigger = "";
                if (SideButtonTrigger.IsNativeButton(Setting.SideButton1Trigger))
                    Setting.SideButton1Trigger = "";
            }
            Setting.SideButtonSwapNative = false;
            Setting.SideButtonSwapOrder = false;
            _runtime.SaveSettings();
            RefreshSideButtonUi();
        }

        private void SideButtonSwap_Click(object sender, RoutedEventArgs e)
        {
            if (Setting == null)
            {
                return;
            }
            var hasRecorded = !string.IsNullOrWhiteSpace(Setting.SideButton1Trigger)
                || !string.IsNullOrWhiteSpace(Setting.SideButton2Trigger);
            if (hasRecorded)
            {
                var first = Setting.SideButton1Trigger;
                Setting.SideButton1Trigger = Setting.SideButton2Trigger;
                Setting.SideButton2Trigger = first;
                Setting.SideButtonSwapNative = false;
                Setting.SideButtonSwapOrder = false;
            }
            else
            {
                Setting.SideButtonSwapOrder = !Setting.SideButtonSwapOrder;
            }
            _runtime.SaveSettings();
            RefreshSideButtonUi();
        }

        private void Runtime_SideButtonCaptured(object sender, ClickShowRuntime.SideButtonCapturedEventArgs e)
        {
            Dispatcher.InvokeAsync(() =>
            {
                if (_closed || Setting == null)
                {
                    return;
                }
                _sideButtonCaptureIndex = 0;
                Setting.SideButtonSwapOrder = false;
                var native = string.Equals(e.Trigger, "X1", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(e.Trigger, "X2", StringComparison.OrdinalIgnoreCase);
                if (native)
                {
                    var physical = string.Equals(e.Trigger, "X1", StringComparison.OrdinalIgnoreCase) ? 1 : 2;
                    var token = physical == 1 ? "X1" : "X2";
                    var swapped = e.Index == 1 ? physical == 2 : physical == 1;
                    Setting.SideButtonSwapNative = swapped;
                    if (swapped)
                    {
                        if (e.Index == 1)
                        {
                            if (SideButtonTrigger.IsNativeButton(Setting.SideButton2Trigger))
                                Setting.SideButton2Trigger = "X1";
                            Setting.SideButton1Trigger = "X2";
                        }
                        else
                        {
                            if (SideButtonTrigger.IsNativeButton(Setting.SideButton1Trigger))
                                Setting.SideButton1Trigger = "X2";
                            Setting.SideButton2Trigger = "X1";
                        }
                    }
                    else if (e.Index == 1)
                    {
                        if (SideButtonTrigger.IsNativeButton(Setting.SideButton2Trigger))
                            Setting.SideButton2Trigger = "";
                        Setting.SideButton1Trigger = "X1";
                    }
                    else
                    {
                        if (SideButtonTrigger.IsNativeButton(Setting.SideButton1Trigger))
                            Setting.SideButton1Trigger = "";
                        Setting.SideButton2Trigger = "X2";
                    }
                }
                else if (e.Index == 1)
                {
                    Setting.SideButton1Trigger = e.Trigger;
                }
                else if (e.Index == 2)
                {
                    Setting.SideButton2Trigger = e.Trigger;
                }
                _runtime.SaveSettings();
                RefreshSideButtonUi();
            });
        }

        private void RefreshSideButtonUi()
        {
            if (Setting == null
                || SideButton1Status == null
                || SideButton2Status == null)
            {
                return;
            }
            RefreshSideButtonRow(1, SideButton1Status, SideButton1Record, SideButton1Clear, Setting.SideButton1Trigger);
            RefreshSideButtonRow(2, SideButton2Status, SideButton2Record, SideButton2Clear, Setting.SideButton2Trigger);
            var swappedIcon = Setting.SideButtonSwapOrder
                || Setting.SideButtonSwapNative
                || string.Equals(Setting.SideButton1Trigger, "X2", StringComparison.OrdinalIgnoreCase)
                || string.Equals(Setting.SideButton2Trigger, "X1", StringComparison.OrdinalIgnoreCase);
            if (SideButtonUpperBadge != null) SideButtonUpperBadge.Text = swappedIcon ? "1" : "2";
            if (SideButtonLowerBadge != null) SideButtonLowerBadge.Text = swappedIcon ? "2" : "1";
            // The colour editor illustrates the same physical position as the setup diagram.
            if (ButtonOneGlyph != null) ButtonOneGlyph.Content = swappedIcon ? "XButton2" : "XButton1";
            if (ButtonTwoGlyph != null) ButtonTwoGlyph.Content = swappedIcon ? "XButton1" : "XButton2";
            RefreshSideButtonRulesUi();
            RefreshSideButtonUnknownUi();
        }

        private void RefreshSideButtonRow(
            int index,
            TextBlock status,
            Button record,
            Button clear,
            string trigger)
        {
            var recording = _sideButtonCaptureIndex == index;
            var recordText = L(recording ? "cancelButton" : "sideButtonRecord");
            record.Content = recordText;
            AutomationProperties.SetName(record, recordText);
            clear.IsEnabled = !recording
                && (!string.IsNullOrWhiteSpace(trigger)
                    || Setting?.SideButtonSwapNative == true
                    || Setting?.SideButtonSwapOrder == true);
            AutomationProperties.SetName(clear, L("sideButtonClear"));
            var autoSwapped = string.IsNullOrWhiteSpace(trigger)
                && (Setting?.SideButtonSwapOrder == true || Setting?.SideButtonSwapNative == true);
            status.Text = recording
                ? L("sideButtonRecording")
                : !string.IsNullOrWhiteSpace(trigger)
                    ? L("sideButtonStatusRecorded") + " " + SideButtonTrigger.FormatDisplay(trigger)
                    : L(autoSwapped ? "sideButtonStatusAutoSwapped" : "sideButtonStatusAuto");
        }

        private void RefreshSideButtonRulesUi()
        {
            SideButtonRuleItems.Clear();
            var rules = Setting?.SideButtonRules;
            if (rules != null)
            {
                foreach (var rule in rules)
                {
                    if (rule == null) continue;
                    var side = rule.Side == 1 ? L("sideButtonX1") : L("sideButtonX2");
                    var display = $"{rule.Process}  ·  {side}  ·  {SideButtonTrigger.FormatDisplay(rule.Trigger)}";
                    SideButtonRuleItems.Add(new SideButtonRuleView(rule, display, L("sideButtonRuleRemove")));
                }
            }
            if (SideButtonRulesEmpty != null)
            {
                SideButtonRulesEmpty.Visibility = SideButtonRuleItems.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
            if (SideButtonRulesList != null)
            {
                SideButtonRulesList.Visibility = SideButtonRuleItems.Count == 0
                    ? Visibility.Collapsed
                    : Visibility.Visible;
            }
        }

        private void RefreshSideButtonUnknownUi()
        {
            if (SideButtonUnknownPanel == null || SideButtonUnknownText == null || SideButtonUnknownHint == null)
            {
                return;
            }
            var pending = _runtime.PendingUnknownChord;
            if (pending == null)
            {
                SideButtonUnknownPanel.Visibility = Visibility.Collapsed;
                return;
            }
            SideButtonUnknownPanel.Visibility = Visibility.Visible;
            SideButtonUnknownText.Text = string.Format(
                L("sideButtonUnknownDetected"),
                SideButtonTrigger.FormatDisplay(pending.Trigger),
                pending.Process);
            SideButtonUnknownHint.Text = L("sideButtonUnknownHint");
        }

        private void Runtime_UnknownSideButtonChordChanged(object sender, EventArgs e)
        {
            Dispatcher.InvokeAsync(() =>
            {
                if (!_closed) RefreshSideButtonUi();
            });
        }

        private void SideButtonUnknownBind_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button
                || button.Tag is not string tag
                || !int.TryParse(tag, out var side)
                || side is not (1 or 2))
            {
                return;
            }
            _runtime.BindPendingUnknownChord(side);
            RefreshSideButtonUi();
        }

        private void SideButtonUnknownIgnore_Click(object sender, RoutedEventArgs e)
        {
            _runtime.IgnorePendingUnknownChord();
            RefreshSideButtonUi();
        }

        private void SideButtonRuleRemove_Click(object sender, RoutedEventArgs e)
        {
            if (Setting == null || sender is not Button button || button.Tag is not SideButtonRuleView view)
            {
                return;
            }
            var rules = Setting.SideButtonRules
                .Where(rule => rule != null && !ReferenceEquals(rule, view.Rule))
                .ToList();
            Setting.SideButtonRules = rules;
            _runtime.SaveSettings();
            RefreshSideButtonUi();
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
