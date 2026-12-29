using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Forms;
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

    public enum ScrollFeedbackStyle
    {
        Push,
        DoubleArc
    }

    public enum HoverDotShape { Solid, Hollow }
    public enum HoverDotEffect { Follow, Classic, Glow }
    public enum FocusActivation { Shortcut, LeftCtrl, RightCtrl, Shake }
    // Keep numeric IDs from the trial build; its retired style was 0.
    public enum DoubleClickStyle { Chase = 1, Bloom, Lens }

    // Unknown styles from a newer export fall back locally, without losing either profile.
    internal sealed class AppearanceChoiceConverter<T> : JsonConverter<T> where T : struct, Enum
    {
        private static readonly T[] Values = Enum.GetValues<T>();

        public override T Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.String)
            {
                string name = reader.GetString();
                foreach (var value in Values)
                    if (string.Equals(name, value.ToString(), StringComparison.OrdinalIgnoreCase)) return value;
            }
            if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out int id))
            {
                foreach (var value in Values)
                    if (Convert.ToInt32(value) == id) return value;
            }

            reader.Skip();
            return default;
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.ToString());
    }

    /// <summary>
    /// 外观设置。浅色/深色各保存一套。
    /// </summary>
    public class AppearanceSetting : INotifyPropertyChanged
    {
        private bool _enableClickCircle = true;
        private bool _doubleClickEcho;
        private DoubleClickStyle _doubleClickStyle = DoubleClickStyle.Chase;
        private bool _enableHoverDot = false;
        private bool _adaptiveHover;
        private HoverDotShape _hoverDotShape;
        private HoverDotEffect _hoverDotEffect;
        private bool _enableTrail = false;
        private bool _enableTrailMorph = true;
        private bool _enableTrailShaping;
        private string _trailColorMode = "Auto";
        private string _trailColor = "#FF3B82F6";
        private int _trailSpeed = 1000;
        public const double DefaultTrailLength = 160d;
        private int _trailLength = (int)DefaultTrailLength;
        private int _trailFadeMs = 180;
        private bool _enableHoldFeedback = true;
        private bool _enableHoldBreathing = true;
        private bool _enableHoldInertia = true;
        private bool _suppressHoldOnTextSelection = true;
        private bool _enableScrollFeedback = true;
        private ScrollFeedbackStyle _scrollStyle = ScrollFeedbackStyle.Push;
        private int _scrollUpStartDistance = 24;
        private int _scrollDownStartDistance = 34;
        private int _scrollTravelDistance = 18;
        private string _scrollFeedbackColorMode = "Left";
        private string _scrollFeedbackColor = "#FF1E90FF";
        private Dictionary<MouseButtons, ButtonSetting> _mouseButtonSettings =
            new Dictionary<MouseButtons, ButtonSetting>()
            {
                {MouseButtons.Left, new ButtonSetting(RippleThemePresets.ClassicLeft)},
                {MouseButtons.Middle, new ButtonSetting(RippleThemePresets.ClassicMiddle)},
                {MouseButtons.Right, new ButtonSetting(RippleThemePresets.ClassicRight)},
                {MouseButtons.XButton1, new ButtonSetting(RippleThemePresets.ClassicX1)},
                {MouseButtons.XButton2, new ButtonSetting(RippleThemePresets.ClassicX2)}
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

        public bool DoubleClickEcho
        {
            get => _doubleClickEcho;
            set
            {
                if (_doubleClickEcho == value) return;
                _doubleClickEcho = value;
                OnPropertyChanged();
            }
        }

        [JsonConverter(typeof(AppearanceChoiceConverter<DoubleClickStyle>))]
        public DoubleClickStyle DoubleClickStyle
        {
            get => _doubleClickStyle;
            set
            {
                var next = Enum.IsDefined(value) ? value : DoubleClickStyle.Chase;
                if (_doubleClickStyle == next) return;
                _doubleClickStyle = next;
                OnPropertyChanged();
            }
        }

        public bool EnableHoverDot
        {
            get => _enableHoverDot;
            set { _enableHoverDot = value; OnPropertyChanged(); }
        }

        public bool AdaptiveHover
        {
            get => _adaptiveHover;
            set
            {
                if (_adaptiveHover == value) return;
                _adaptiveHover = value;
                OnPropertyChanged();
            }
        }

        [JsonConverter(typeof(AppearanceChoiceConverter<HoverDotShape>))]
        public HoverDotShape HoverDotShape
        {
            get => _hoverDotShape;
            set
            {
                var next = Enum.IsDefined(value) ? value : HoverDotShape.Solid;
                if (_hoverDotShape == next) return;
                _hoverDotShape = next;
                OnPropertyChanged();
            }
        }

        [JsonConverter(typeof(AppearanceChoiceConverter<HoverDotEffect>))]
        public HoverDotEffect HoverDotEffect
        {
            get => _hoverDotEffect;
            set
            {
                var next = Enum.IsDefined(value) ? value : HoverDotEffect.Follow;
                if (_hoverDotEffect == next) return;
                _hoverDotEffect = next;
                OnPropertyChanged();
            }
        }

        public static IReadOnlyList<string> TrailColorModes { get; } = Array.AsReadOnly(new[]
        {
            "Auto", "Accent", "Left", "Middle", "Right", "XButton1", "XButton2", "Custom"
        });

        /// <summary>高速拖尾默认关闭，已有配置按各自保存的开关状态加载。</summary>
        public bool EnableTrail
        {
            get => _enableTrail;
            set { _enableTrail = value; OnPropertyChanged(); }
        }

        /// <summary>仅在拖尾开启时让光标变形，关闭拖尾时保留此偏好。</summary>
        public bool EnableTrailMorph
        {
            get => _enableTrailMorph;
            set
            {
                if (_enableTrailMorph == value) return;
                _enableTrailMorph = value;
                OnPropertyChanged();
            }
        }

        public bool EnableTrailShaping
        {
            get => _enableTrailShaping;
            set
            {
                if (_enableTrailShaping == value) return;
                _enableTrailShaping = value;
                OnPropertyChanged();
            }
        }

        public string TrailColorMode
        {
            get => _trailColorMode;
            set
            {
                _trailColorMode = TrailColorModes.FirstOrDefault(mode =>
                    string.Equals(mode, value, StringComparison.OrdinalIgnoreCase)) ?? value;
                OnPropertyChanged();
            }
        }

        /// <summary>切换颜色来源时保留自定义颜色及透明度。</summary>
        public string TrailColor
        {
            get => _trailColor;
            set { _trailColor = value; OnPropertyChanged(); }
        }

        /// <summary>触发拖尾的移动速度（DIP/s）。</summary>
        public int TrailSpeed
        {
            get => _trailSpeed;
            set { _trailSpeed = value; OnPropertyChanged(); }
        }

        /// <summary>拖尾基准长度（DIP），实际长度随移动速度和转向变化。</summary>
        public int TrailLength
        {
            get => _trailLength;
            set { _trailLength = value; OnPropertyChanged(); }
        }

        /// <summary>拖尾淡出时长（毫秒）。</summary>
        public int TrailFadeMs
        {
            get => _trailFadeMs;
            set { _trailFadeMs = value; OnPropertyChanged(); }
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

        /// <summary>长按提示环移动时是否产生方向拉伸的惯性效果。</summary>
        public bool EnableHoldInertia
        {
            get => _enableHoldInertia;
            set
            {
                if (_enableHoldInertia == value) return;
                _enableHoldInertia = value;
                OnPropertyChanged();
            }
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

        [JsonConverter(typeof(AppearanceChoiceConverter<ScrollFeedbackStyle>))]
        public ScrollFeedbackStyle ScrollStyle
        {
            get => _scrollStyle;
            set
            {
                var style = value == ScrollFeedbackStyle.DoubleArc ? value : ScrollFeedbackStyle.Push;
                if (_scrollStyle == style) return;
                _scrollStyle = style;
                OnPropertyChanged();
            }
        }

        // 缺失字段沿用初值。显式无效值保留到 SettingsStore.Validate，避免坏文件被当成有效备份。
        /// <summary>滚轮箭头起点距光标的距离。</summary>
        public int ScrollUpStartDistance
        {
            get => _scrollUpStartDistance;
            set
            {
                _scrollUpStartDistance = value;
                OnPropertyChanged();
            }
        }

        public int ScrollDownStartDistance
        {
            get => _scrollDownStartDistance;
            set
            {
                _scrollDownStartDistance = value;
                OnPropertyChanged();
            }
        }

        /// <summary>向上和向下共用的滚轮箭头行程长度。</summary>
        public int ScrollTravelDistance
        {
            get => _scrollTravelDistance;
            set
            {
                _scrollTravelDistance = value;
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
                    _ => value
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
                _scrollFeedbackColor = value;
                OnPropertyChanged();
            }
        }

        // Colour references use logical slots even when their own ripples are disabled.
        internal string ResolveScrollColor()
        {
            string color = null;
            if (ScrollFeedbackColorMode == "Custom") color = ScrollFeedbackColor;
            else if (Enum.TryParse<MouseButtons>(ScrollFeedbackColorMode, true, out var button)
                && MouseButtonSettings.TryGetValue(button, out var item)) color = item.Color;
            return SettingsStore.IsValidColor(color) ? color : "#FF1E90FF";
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
            set
            {
                _rippleEasing = RippleEasingFactory.Supported.FirstOrDefault(code =>
                    string.Equals(code, value, StringComparison.OrdinalIgnoreCase)) ?? value;
                OnPropertyChanged();
            }
        }

        /// <summary>当前匹配的颜色预设主题（手动改色后变为 Custom）。</summary>
        public string RipplePreset
        {
            get => _ripplePreset;
            set
            {
                _ripplePreset = string.Equals(value, "Custom", StringComparison.OrdinalIgnoreCase)
                    ? "Custom"
                    : RippleThemePresets.Ids.FirstOrDefault(code =>
                        string.Equals(code, value, StringComparison.OrdinalIgnoreCase)) ?? value;
                OnPropertyChanged();
            }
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
                DoubleClickEcho = DoubleClickEcho,
                DoubleClickStyle = DoubleClickStyle,
                EnableHoverDot = EnableHoverDot,
                AdaptiveHover = AdaptiveHover,
                HoverDotShape = HoverDotShape,
                HoverDotEffect = HoverDotEffect,
                EnableTrail = EnableTrail,
                EnableTrailMorph = EnableTrailMorph,
                EnableTrailShaping = EnableTrailShaping,
                TrailColorMode = TrailColorMode,
                TrailColor = TrailColor,
                TrailSpeed = TrailSpeed,
                TrailLength = TrailLength,
                TrailFadeMs = TrailFadeMs,
                EnableHoldFeedback = EnableHoldFeedback,
                EnableHoldBreathing = EnableHoldBreathing,
                EnableHoldInertia = EnableHoldInertia,
                SuppressHoldOnTextSelection = SuppressHoldOnTextSelection,
                EnableScrollFeedback = EnableScrollFeedback,
                ScrollStyle = ScrollStyle,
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

    public sealed class SideButtonRule
    {
        /// <summary>1 = XButton1, 2 = XButton2.</summary>
        public int Side { get; set; }

        /// <summary>应用进程名，例如 chrome.exe。</summary>
        public string Process { get; set; } = "";

        /// <summary>键盘和弦规格，例如 11+5A。</summary>
        public string Trigger { get; set; } = "";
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
        private bool _borderlessFullscreenHide = true;
        private bool _enableGlow = true;
        private bool _enableNotifications = true;
        private bool _showEffectsInCapture = true;
        private bool _highContrastFeedback;
        private string[] _targetDisplays = Array.Empty<string>();
        internal const string DefaultToggleShortcut = "Ctrl+Alt+1";
        internal const string DefaultPresentationShortcut = "Ctrl+Alt+2";
        internal const string DefaultFocusShortcut = "Ctrl+Alt+3";
        private string _toggleShortcut = DefaultToggleShortcut;
        private string _presentationShortcut = DefaultPresentationShortcut;
        private string _focusShortcut = DefaultFocusShortcut;
        private bool _enableFocusBeacon;
        private bool _focusFullScreenDim;
        private FocusActivation _focusActivation = FocusActivation.LeftCtrl;
        internal static IReadOnlyList<string> FocusColorModes { get; } = Array.AsReadOnly(new[]
        {
            "Silver", "Accent", "Left", "Middle", "Right", "XButton1", "XButton2", "Custom"
        });
        private string _focusColorMode = "Silver";
        private string _focusColor = "";
        private Dictionary<string, VisualProfile> _appProfiles = new(StringComparer.OrdinalIgnoreCase);
        private VisualProfile _presentationProfile;

        /// <summary>是否显示桌面通知卡片（更新、未绑定侧键、后台错误等）。</summary>
        public bool EnableNotifications
        {
            get => _enableNotifications;
            set
            {
                if (_enableNotifications == value) return;
                _enableNotifications = value;
                OnPropertyChanged();
            }
        }

        public bool EnableGlow
        {
            get => _enableGlow;
            set
            {
                if (_enableGlow == value) return;
                _enableGlow = value;
                OnPropertyChanged();
            }
        }

        public bool ShowEffectsInCapture
        {
            get => _showEffectsInCapture;
            set
            {
                if (_showEffectsInCapture == value) return;
                _showEffectsInCapture = value;
                OnPropertyChanged();
            }
        }

        public bool HighContrastFeedback
        {
            get => _highContrastFeedback;
            set
            {
                if (_highContrastFeedback == value) return;
                _highContrastFeedback = value;
                OnPropertyChanged();
            }
        }

        /// <summary>空数组表示所有显示器；指定的设备断开后仍保留选择。</summary>
        public string[] TargetDisplays
        {
            get => _targetDisplays;
            set
            {
                if (_targetDisplays == value) return;
                _targetDisplays = value;
                OnPropertyChanged();
            }
        }

        public string ToggleShortcut
        {
            get => _toggleShortcut;
            set
            {
                if (_toggleShortcut == value) return;
                _toggleShortcut = value;
                OnPropertyChanged();
            }
        }

        public string PresentationShortcut
        {
            get => _presentationShortcut;
            set
            {
                if (_presentationShortcut == value) return;
                _presentationShortcut = value;
                OnPropertyChanged();
            }
        }

        public bool EnableFocusBeacon
        {
            get => _enableFocusBeacon;
            set
            {
                if (_enableFocusBeacon == value) return;
                _enableFocusBeacon = value;
                OnPropertyChanged();
            }
        }

        public bool FocusFullScreenDim
        {
            get => _focusFullScreenDim;
            set
            {
                if (_focusFullScreenDim == value) return;
                _focusFullScreenDim = value;
                OnPropertyChanged();
            }
        }

        public FocusActivation FocusActivation
        {
            get => _focusActivation;
            set
            {
                if (_focusActivation == value) return;
                _focusActivation = value;
                OnPropertyChanged();
            }
        }

        // 切换到手势只释放注册，保留原组合键（包括用户主动清空的状态）。
        public string FocusShortcut
        {
            get => _focusShortcut;
            set
            {
                if (_focusShortcut == value) return;
                _focusShortcut = value;
                OnPropertyChanged();
            }
        }

        public string FocusColorMode
        {
            get => _focusColorMode;
            set
            {
                value = FocusColorModes.FirstOrDefault(mode =>
                    string.Equals(mode, value, StringComparison.OrdinalIgnoreCase)) ?? value;
                if (_focusColorMode == value) return;
                _focusColorMode = value;
                OnPropertyChanged();
            }
        }

        /// <summary>切换聚焦颜色来源时保留上次自定义的颜色和透明度。</summary>
        public string FocusColor
        {
            get => _focusColor;
            set
            {
                if (_focusColor == value) return;
                _focusColor = value;
                OnPropertyChanged();
            }
        }

        // 按键已在输入侧映射为逻辑键；即使该键的波纹关闭，也可以引用它的颜色。
        internal string ResolveFocusColor(AppearanceSetting appearance, string mode) => mode switch
        {
            "Silver" => "#FFE6EAEE",
            "Accent" => null,
            "Custom" => FocusColor,
            _ => Enum.TryParse<MouseButtons>(mode, out var key)
                && appearance.MouseButtonSettings.TryGetValue(key, out var button) ? button.Color : null
        };

        public Dictionary<string, VisualProfile> AppProfiles
        {
            get => _appProfiles;
            set
            {
                // JSON 反序列化创建的字典默认区分大小写，Windows 进程名不区分。
                _appProfiles = value == null || value.Comparer == StringComparer.OrdinalIgnoreCase
                    ? value : new Dictionary<string, VisualProfile>(value, StringComparer.OrdinalIgnoreCase);
                OnPropertyChanged();
            }
        }

        public VisualProfile PresentationProfile
        {
            get => _presentationProfile;
            set
            {
                if (_presentationProfile == value) return;
                _presentationProfile = value;
                OnPropertyChanged();
            }
        }

        private int _frameRate;
        private string _accentColor = AccentPalette.DefaultKey;
        private string _customAccentColor = "#FF3B82F6";
        private string _sideButton1Trigger = "";
        private string _sideButton2Trigger = "";
        private bool _sideButtonSwapNative;
        private bool _sideButtonSwapOrder;
        private List<SideButtonRule> _sideButtonRules = new List<SideButtonRule>();
        private List<string> _silentProcesses = new List<string>();
        private List<string> _silentWhitelist = new List<string>();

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
            set
            {
                _language = Languages.Supported.FirstOrDefault(code =>
                    string.Equals(code, value, StringComparison.OrdinalIgnoreCase)) ?? value;
                OnPropertyChanged();
            }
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

        /// <summary>无边框但覆盖整块显示器（包括任务栏）的窗口也隐藏特效。</summary>
        public bool BorderlessFullscreenHide
        {
            get => _borderlessFullscreenHide;
            set { _borderlessFullscreenHide = value; OnPropertyChanged(); }
        }

        /// <summary>渲染帧率；0 表示自动跟随当前显示器刷新率。</summary>
        public int FrameRate
        {
            get => _frameRate;
            set { _frameRate = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 侧键 X1 的触发器；空 = 自动识别（Alt+← / 浏览器返回等），
        /// 键盘和弦表示重映射录制，X1/X2 表示原生侧键录制结果（用于区分物理顺序）。
        /// </summary>
        public string SideButton1Trigger
        {
            get => _sideButton1Trigger;
            set
            {
                var next = (value ?? "").Trim();
                if (_sideButton1Trigger == next) return;
                _sideButton1Trigger = next;
                OnPropertyChanged();
            }
        }

        /// <summary>侧键 X2 的触发器；空 = 自动识别（Alt+→ / 浏览器前进等）。</summary>
        public string SideButton2Trigger
        {
            get => _sideButton2Trigger;
            set
            {
                var next = (value ?? "").Trim();
                if (_sideButton2Trigger == next) return;
                _sideButton2Trigger = next;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 交换鼠标驱动直接上报的原生 XButton1/XButton2。部分鼠标的物理上下
        /// 顺序与 Windows 编号相反，录制原生侧键时自动更新此开关。
        /// </summary>
        public bool SideButtonSwapNative
        {
            get => _sideButtonSwapNative;
            set
            {
                if (_sideButtonSwapNative == value) return;
                _sideButtonSwapNative = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 交换自动识别的侧键顺序。多数鼠标物理布局为“上/前 = 前进 X2、下/后 = 后退 X1”；
        /// 开启后自动映射与原生侧键都按相反顺序输出，适合驱动与原生模式顺序不一致的鼠标。
        /// </summary>
        public bool SideButtonSwapOrder
        {
            get => _sideButtonSwapOrder;
            set
            {
                if (_sideButtonSwapOrder == value) return;
                _sideButtonSwapOrder = value;
                OnPropertyChanged();
            }
        }

        // Older profiles may record the opposite native button without setting the swap flag.
        internal bool SideButtonsSwapped => SideButtonSwapOrder || SideButtonSwapNative
            || string.Equals(SideButton1Trigger, "X2", StringComparison.OrdinalIgnoreCase)
            || string.Equals(SideButton2Trigger, "X1", StringComparison.OrdinalIgnoreCase);

        internal void ClearSideButton(int index)
        {
            if (index is not (1 or 2)) throw new ArgumentOutOfRangeException(nameof(index));
            // A native calibration describes the pair, but a recorded chord belongs to one key.
            if (index == 1 || MouseHook.SideButtonTrigger.IsNativeButton(SideButton1Trigger)) SideButton1Trigger = "";
            if (index == 2 || MouseHook.SideButtonTrigger.IsNativeButton(SideButton2Trigger)) SideButton2Trigger = "";
            SideButtonSwapNative = false;
            SideButtonSwapOrder = false;
        }

        internal void RecordSideButton(int index, string trigger)
        {
            if (index is not (1 or 2)) throw new ArgumentOutOfRangeException(nameof(index));
            if (MouseHook.SideButtonTrigger.IsNativeButton(trigger))
            {
                SideButtonSwapOrder = false;
                int physical = string.Equals(trigger, "X1", StringComparison.OrdinalIgnoreCase) ? 1 : 2;
                SideButtonSwapNative = index != physical;
                if (index == 1 && MouseHook.SideButtonTrigger.IsNativeButton(SideButton2Trigger))
                    SideButton2Trigger = SideButtonSwapNative ? "X1" : "";
                if (index == 2 && MouseHook.SideButtonTrigger.IsNativeButton(SideButton1Trigger))
                    SideButton1Trigger = SideButtonSwapNative ? "X2" : "";
            }
            if (index == 1) SideButton1Trigger = trigger;
            else SideButton2Trigger = trigger;
        }

        internal void SwapSideButtons()
        {
            var swapped = !SideButtonsSwapped;
            var native = MouseHook.SideButtonTrigger.IsNativeButton(SideButton1Trigger)
                || MouseHook.SideButtonTrigger.IsNativeButton(SideButton2Trigger);
            (SideButton1Trigger, SideButton2Trigger) = (SideButton2Trigger, SideButton1Trigger);
            SideButtonSwapNative = native && swapped;
            SideButtonSwapOrder = !native && swapped;
        }

        /// <summary>按前台程序保存的侧键组合规则；优先于全局和自动映射。</summary>
        public List<SideButtonRule> SideButtonRules
        {
            get => _sideButtonRules;
            set
            {
                _sideButtonRules = value ?? new List<SideButtonRule>();
                OnPropertyChanged();
            }
        }

        /// <summary>界面强调色预设键。</summary>
        public string AccentColor
        {
            get => _accentColor;
            set
            {
                _accentColor = string.Equals(value, AccentPalette.CustomKey, StringComparison.OrdinalIgnoreCase)
                    ? AccentPalette.CustomKey
                    : AccentPalette.All.FirstOrDefault(item =>
                        string.Equals(item.Key, value, StringComparison.OrdinalIgnoreCase))?.Key ?? value;
                OnPropertyChanged();
            }
        }

        /// <summary>自定义界面强调色（AccentColor = Custom 时使用）。</summary>
        public string CustomAccentColor
        {
            get => _customAccentColor;
            set
            {
                _customAccentColor = value;
                OnPropertyChanged();
            }
        }

        /// <summary>指定静默的程序（exe 名，前台时始终隐藏特效）</summary>
        public List<string> SilentProcesses
        {
            get => _silentProcesses;
            set { _silentProcesses = value; OnPropertyChanged(); }
        }

        /// <summary>静默例外（白名单）：即使全屏或位于静默列表中也保持特效。</summary>
        public List<string> SilentWhitelist
        {
            get => _silentWhitelist;
            set { _silentWhitelist = value ?? new List<string>(); OnPropertyChanged(); }
        }

        /// <summary>上次提醒的最新版本，避免重复提醒。</summary>
        public string LastNotifiedVersion { get; set; }

        /// <summary>上次关闭时普通窗口的宽度；0 表示尚未记录，使用首次打开尺寸。</summary>
        public double WindowWidth { get; set; }

        /// <summary>上次关闭时普通窗口的高度；0 表示尚未记录，使用首次打开尺寸。</summary>
        public double WindowHeight { get; set; }

        /// <summary>
        /// 首次开箱引导是否已经处理过。默认 true 以保护升级用户；
        /// 只有首次启动且完全没有配置文件时才显式设为 false。
        /// </summary>
        public bool OnboardingCompleted { get; set; } = true;

        /// <summary>深拷贝当前设置，供预设应用、撤销与引导草稿使用。</summary>
        public AppSetting Clone()
        {
            return new AppSetting
            {
                EnableNotifications = EnableNotifications,
                EnableGlow = EnableGlow,
                ShowEffectsInCapture = ShowEffectsInCapture,
                HighContrastFeedback = HighContrastFeedback,
                TargetDisplays = TargetDisplays.ToArray(),
                ToggleShortcut = ToggleShortcut,
                PresentationShortcut = PresentationShortcut,
                EnableFocusBeacon = EnableFocusBeacon,
                FocusFullScreenDim = FocusFullScreenDim,
                FocusActivation = FocusActivation,
                FocusShortcut = FocusShortcut,
                FocusColorMode = FocusColorMode,
                FocusColor = FocusColor,
                AppProfiles = AppProfiles.ToDictionary(pair => pair.Key, pair => pair.Value.Clone(),
                    StringComparer.OrdinalIgnoreCase),
                PresentationProfile = PresentationProfile?.Clone(),
                ProfileMode = ProfileMode,
                UiThemeMode = UiThemeMode,
                Language = Language,
                Light = Light.Clone(),
                Dark = Dark.Clone(),
                SilenceEnabled = SilenceEnabled,
                FullscreenHide = FullscreenHide,
                BorderlessFullscreenHide = BorderlessFullscreenHide,
                FrameRate = FrameRate,
                SideButton1Trigger = SideButton1Trigger,
                SideButton2Trigger = SideButton2Trigger,
                SideButtonSwapNative = SideButtonSwapNative,
                SideButtonSwapOrder = SideButtonSwapOrder,
                SideButtonRules = (SideButtonRules ?? new List<SideButtonRule>())
                    .Where(rule => rule != null)
                    .Select(rule => new SideButtonRule
                    {
                        Side = rule.Side,
                        Process = rule.Process ?? "",
                        Trigger = rule.Trigger ?? ""
                    })
                    .ToList(),
                AccentColor = AccentColor,
                CustomAccentColor = CustomAccentColor,
                SilentProcesses = (SilentProcesses ?? new List<string>()).ToList(),
                SilentWhitelist = (SilentWhitelist ?? new List<string>()).ToList(),
                LastNotifiedVersion = LastNotifiedVersion,
                WindowWidth = WindowWidth,
                WindowHeight = WindowHeight,
                OnboardingCompleted = OnboardingCompleted
            };
        }

        /// <summary>从旧版单套设置生成双套设置（两套取相同初值）。</summary>
        public static AppSetting FromSingleAppearance(AppearanceSetting appearance)
        {
            var setting = new AppSetting
            {
                EnableGlow = false,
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
