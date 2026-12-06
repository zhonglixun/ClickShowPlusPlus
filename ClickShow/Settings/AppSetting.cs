using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using System.Windows.Forms;
using System.Windows.Media;
using ClickShow.Utility;

namespace ClickShow.Settings
{
    /// <summary>
    /// 配置方案模式：跟随系统 / 始终浅色 / 始终深色。
    /// </summary>
    public enum ProfileMode
    {
        System,
        Light,
        Dark
    }

    public enum UiThemeMode
    {
        System,
        Light,
        Dark
    }

    /// <summary>
    /// 外观设置。浅色/深色各保存一套。
    /// </summary>
    public class AppearanceSetting : INotifyPropertyChanged
    {
        private bool _enableClickCircle = true;
        private bool _enableHoverDot = false;
        private bool _enableHoldFeedback = true;
        private bool _enableHoldBreathing = true;
        private bool _suppressHoldOnTextSelection = true;
        private bool _enableScrollFeedback = true;
        private int _scrollUpStartDistance = 24;
        private int _scrollDownStartDistance = 34;
        private int _scrollTravelDistance = 18;
        private string _scrollFeedbackColorMode = "Left";
        private string _scrollFeedbackColor = "#FF1E90FF";
        private Dictionary<MouseButtons, ButtonSetting> _mouseButtonSettings =
            new Dictionary<MouseButtons, ButtonSetting>()
            {
                {MouseButtons.Left, new ButtonSetting(Colors.DodgerBlue.ToArgb())},
                {MouseButtons.Middle, new ButtonSetting(Colors.Green.ToArgb())},
                {MouseButtons.Right, new ButtonSetting(Colors.OrangeRed.ToArgb())},
                {MouseButtons.XButton1, new ButtonSetting(Colors.Gray.ToArgb())},
                {MouseButtons.XButton2, new ButtonSetting(Colors.BlueViolet.ToArgb())}
            };

        private double _indicatorSize = 150;
        private double _rippleDurationMs = 400;
        private string _rippleEasing = "Linear";
        private string _ripplePreset = "Classic";
        private double _hoverDotSize = 60;
        private string _hoverDotFill = "#60FFFF5A";

        public bool EnableClickCircle
        {
            get => _enableClickCircle;
            set { _enableClickCircle = value; OnPropertyChanged(); }
        }

        public bool EnableHoverDot
        {
            get => _enableHoverDot;
            set { _enableHoverDot = value; OnPropertyChanged(); }
        }

        /// <summary>按住或拖动鼠标时，在光标处保留一个提示环。</summary>
        public bool EnableHoldFeedback
        {
            get => _enableHoldFeedback;
            set { _enableHoldFeedback = value; OnPropertyChanged(); }
        }

        /// <summary>按住提示环是否使用呼吸动画。</summary>
        public bool EnableHoldBreathing
        {
            get => _enableHoldBreathing;
            set { _enableHoldBreathing = value; OnPropertyChanged(); }
        }

        /// <summary>文字选择拖动时不显示按住提示环。</summary>
        public bool SuppressHoldOnTextSelection
        {
            get => _suppressHoldOnTextSelection;
            set { _suppressHoldOnTextSelection = value; OnPropertyChanged(); }
        }

        /// <summary>滚动时在光标附近显示方向提示。</summary>
        public bool EnableScrollFeedback
        {
            get => _enableScrollFeedback;
            set { _enableScrollFeedback = value; OnPropertyChanged(); }
        }

        /// <summary>滚轮箭头起点距光标的距离。</summary>
        public int ScrollUpStartDistance
        {
            get => _scrollUpStartDistance;
            set
            {
                _scrollUpStartDistance = Math.Clamp(value, 8, 36);
                OnPropertyChanged();
            }
        }

        public int ScrollDownStartDistance
        {
            get => _scrollDownStartDistance;
            set
            {
                _scrollDownStartDistance = Math.Clamp(value, 8, 36);
                OnPropertyChanged();
            }
        }

        /// <summary>向上和向下共用的滚轮箭头行程长度。</summary>
        public int ScrollTravelDistance
        {
            get => _scrollTravelDistance;
            set
            {
                _scrollTravelDistance = Math.Clamp(value, 4, 30);
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 滚轮提示颜色来源：Left/Middle/Right/XButton1/XButton2/Custom。
        /// 默认跟随左键，保持旧版观感。
        /// </summary>
        public string ScrollFeedbackColorMode
        {
            get => _scrollFeedbackColorMode;
            set
            {
                _scrollFeedbackColorMode = value?.ToLowerInvariant() switch
                {
                    "left" => "Left",
                    "middle" => "Middle",
                    "right" => "Right",
                    "xbutton1" => "XButton1",
                    "xbutton2" => "XButton2",
                    "custom" => "Custom",
                    _ => "Left"
                };
                OnPropertyChanged();
            }
        }

        /// <summary>自定义滚轮提示颜色（跟随模式不使用时仍保留）。</summary>
        public string ScrollFeedbackColor
        {
            get => _scrollFeedbackColor;
            set
            {
                _scrollFeedbackColor = string.IsNullOrWhiteSpace(value)
                    ? "#FF1E90FF"
                    : value;
                OnPropertyChanged();
            }
        }

        public Dictionary<MouseButtons, ButtonSetting> MouseButtonSettings
        {
            get => _mouseButtonSettings;
            set { _mouseButtonSettings = value; OnPropertyChanged(); }
        }

        public double IndicatorSize
        {
            get => _indicatorSize;
            set { _indicatorSize = value; OnPropertyChanged(); }
        }

        /// <summary>波纹动画时长（毫秒）。</summary>
        public double RippleDurationMs
        {
            get => _rippleDurationMs;
            set { _rippleDurationMs = value; OnPropertyChanged(); }
        }

        /// <summary>波纹扩散样式（缓动函数代码）。</summary>
        public string RippleEasing
        {
            get => _rippleEasing;
            set { _rippleEasing = value; OnPropertyChanged(); }
        }

        /// <summary>当前匹配的颜色预设主题（手动改色后变为 Custom）。</summary>
        public string RipplePreset
        {
            get => _ripplePreset;
            set { _ripplePreset = value; OnPropertyChanged(); }
        }

        public double HoverDotSize
        {
            get => _hoverDotSize;
            set { _hoverDotSize = value; OnPropertyChanged(); }
        }

        public string HoverDotFill
        {
            get => _hoverDotFill;
            set { _hoverDotFill = value; OnPropertyChanged(); }
        }

        public AppearanceSetting Clone()
        {
            var copy = new AppearanceSetting
            {
                EnableClickCircle = EnableClickCircle,
                EnableHoverDot = EnableHoverDot,
                EnableHoldFeedback = EnableHoldFeedback,
                EnableHoldBreathing = EnableHoldBreathing,
                SuppressHoldOnTextSelection = SuppressHoldOnTextSelection,
                EnableScrollFeedback = EnableScrollFeedback,
                ScrollUpStartDistance = ScrollUpStartDistance,
                ScrollDownStartDistance = ScrollDownStartDistance,
                ScrollTravelDistance = ScrollTravelDistance,
                ScrollFeedbackColorMode = ScrollFeedbackColorMode,
                ScrollFeedbackColor = ScrollFeedbackColor,
                IndicatorSize = IndicatorSize,
                RippleDurationMs = RippleDurationMs,
                RippleEasing = RippleEasing,
                RipplePreset = RipplePreset,
                HoverDotSize = HoverDotSize,
                HoverDotFill = HoverDotFill,
                MouseButtonSettings = new Dictionary<MouseButtons, ButtonSetting>()
            };
            foreach (var pair in MouseButtonSettings)
            {
                copy.MouseButtonSettings[pair.Key] = new ButtonSetting(pair.Value.IsEnabled, pair.Value.Color);
            }
            return copy;
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    /// <summary>
    /// 设置信息 v2：外观浅色/深色两套，行为设置全局一份。
    /// </summary>
    public class AppSetting : INotifyPropertyChanged
    {
        private ProfileMode _profileMode = ProfileMode.System;
        private UiThemeMode _uiThemeMode = UiThemeMode.System;
        private string _language = "";
        private bool _silenceEnabled = true;
        private bool _fullscreenHide = true;
        private int _frameRate;
        private string _accentColor = AccentPalette.DefaultKey;
        private string _customAccentColor = "#FF3B82F6";
        private List<string> _silentProcesses = new List<string>();

        /// <summary>当前配置方案</summary>
        public ProfileMode ProfileMode
        {
            get => _profileMode;
            set
            {
                _profileMode = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ActiveAppearance));
            }
        }

        /// <summary>应用界面主题；独立于波纹的明暗配置。</summary>
        public UiThemeMode UiThemeMode
        {
            get => _uiThemeMode;
            set { _uiThemeMode = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 界面语言代码（空 = 首次启动按系统语言解析并固化；用户显式选择后优先于系统语言）。
        /// </summary>
        public string Language
        {
            get => _language;
            set { _language = value; OnPropertyChanged(); }
        }

        public AppearanceSetting Light { get; set; } = new AppearanceSetting();

        public AppearanceSetting Dark { get; set; } = new AppearanceSetting();

        /// <summary>当前生效的外观</summary>
        [JsonIgnore]
        public AppearanceSetting ActiveAppearance
        {
            get
            {
                switch (ProfileMode)
                {
                    case ProfileMode.Light:
                        return Light;
                    case ProfileMode.Dark:
                        return Dark;
                    default:
                        return ThemeWatcher.IsLightTheme ? Light : Dark;
                }
            }
        }

        /// <summary>启用静默功能（全屏/指定程序时隐藏特效）</summary>
        public bool SilenceEnabled
        {
            get => _silenceEnabled;
            set { _silenceEnabled = value; OnPropertyChanged(); }
        }

        /// <summary>前台窗口全屏时隐藏特效</summary>
        public bool FullscreenHide
        {
            get => _fullscreenHide;
            set { _fullscreenHide = value; OnPropertyChanged(); }
        }

        /// <summary>渲染帧率；0 表示自动跟随当前显示器刷新率。</summary>
        public int FrameRate
        {
            get => _frameRate;
            set { _frameRate = value; OnPropertyChanged(); }
        }

        /// <summary>界面强调色预设键。</summary>
        public string AccentColor
        {
            get => _accentColor;
            set
            {
                _accentColor = AccentPalette.IsKnown(value)
                    ? string.Equals(value, AccentPalette.CustomKey, StringComparison.OrdinalIgnoreCase)
                        ? AccentPalette.CustomKey
                        : value
                    : AccentPalette.DefaultKey;
                OnPropertyChanged();
            }
        }

        /// <summary>自定义界面强调色（AccentColor = Custom 时使用）。</summary>
        public string CustomAccentColor
        {
            get => _customAccentColor;
            set
            {
                _customAccentColor = string.IsNullOrWhiteSpace(value)
                    ? "#FF3B82F6"
                    : value;
                OnPropertyChanged();
            }
        }

        /// <summary>指定静默的程序（exe 名，前台时始终隐藏特效）</summary>
        public List<string> SilentProcesses
        {
            get => _silentProcesses;
            set { _silentProcesses = value; OnPropertyChanged(); }
        }

        /// <summary>上次提醒的最新版本，避免重复提醒。</summary>
        public string LastNotifiedVersion { get; set; }

        /// <summary>上次关闭时普通窗口的宽度；0 表示尚未记录，使用首次打开尺寸。</summary>
        public double WindowWidth { get; set; }

        /// <summary>上次关闭时普通窗口的高度；0 表示尚未记录，使用首次打开尺寸。</summary>
        public double WindowHeight { get; set; }

        /// <summary>从旧版单套设置生成双套设置（两套取相同初值）。</summary>
        public static AppSetting FromSingleAppearance(AppearanceSetting appearance)
        {
            var setting = new AppSetting
            {
                Light = appearance.Clone(),
                Dark = appearance.Clone()
            };
            return setting;
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
