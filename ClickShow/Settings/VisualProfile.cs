using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using ClickShow.Utility;

namespace ClickShow.Settings
{
    public sealed class VisualProfile : INotifyPropertyChanged
    {
        private AppearanceSetting _appearance = new();
        private bool _enableGlow;

        public AppearanceSetting Appearance
        {
            get => _appearance;
            set
            {
                if (_appearance == value) return;
                _appearance = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Appearance)));
            }
        }

        public bool EnableGlow
        {
            get => _enableGlow;
            set
            {
                if (_enableGlow == value) return;
                _enableGlow = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EnableGlow)));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public static VisualProfile Capture(AppearanceSetting appearance, bool glow)
        {
            ArgumentNullException.ThrowIfNull(appearance);
            return new VisualProfile { Appearance = appearance.Clone(), EnableGlow = glow };
        }

        public VisualProfile Clone() => Capture(Appearance, EnableGlow);

        public string Export()
        {
            SettingsStore.ValidateAppearance(Appearance, nameof(Appearance));
            var json = MyJsonConverter.Serialize(this);
            // 新增模型属性不能自动扩大可分享的数据范围。
            ValidateJson(JsonNode.Parse(json));
            return json;
        }

        public static VisualProfile Import(string json)
        {
            try
            {
                ValidateJson(JsonNode.Parse(json, SettingsJson.NodeOptions));
                var profile = MyJsonConverter.Deserialize<VisualProfile>(json);
                SettingsStore.ValidateAppearance(profile.Appearance, nameof(Appearance));
                return profile;
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException or InvalidOperationException
                                      or FormatException or OverflowException)
            {
                throw new InvalidDataException("Invalid ClickShow visual profile JSON. " + ex.Message, ex);
            }
        }

        internal static void ValidateJson(JsonNode node)
        {
            var root = RequireFields(node, nameof(Appearance), nameof(EnableGlow));
            // Accept both trial formats without relaxing validation for unknown styles.
            if (root[nameof(Appearance)] is JsonObject legacy &&
                (!legacy.TryGetPropertyValue("DoubleClickStyle", out var style) ||
                 style is JsonValue value && value.TryGetValue<string>(out var name) &&
                 string.Equals(name, "Layered", StringComparison.OrdinalIgnoreCase)))
                legacy["DoubleClickStyle"] = nameof(DoubleClickStyle.Chase);
            var appearance = RequireFields(root[nameof(Appearance)],
                "EnableClickCircle", "DoubleClickEcho", "DoubleClickStyle", "EnableHoverDot", "AdaptiveHover",
                "HoverDotShape", "HoverDotEffect", "HoverDotSize", "HoverDotFill",
                "EnableTrail", "EnableTrailMorph", "EnableTrailShaping", "TrailColorMode", "TrailColor",
                "TrailSpeed", "TrailLength", "TrailFadeMs", "EnableHoldFeedback", "EnableHoldBreathing",
                "EnableHoldInertia", "SuppressHoldOnTextSelection", "EnableScrollFeedback", "ScrollStyle",
                "ScrollUpStartDistance", "ScrollDownStartDistance", "ScrollTravelDistance",
                "ScrollFeedbackColorMode", "ScrollFeedbackColor", "MouseButtonSettings",
                "IndicatorSize", "RippleDurationMs", "RippleEasing", "RipplePreset");

            // 主配置可回退未知样式；分享的方案必须在转换器回退之前拒绝坏值。
            RequireChoice<HoverDotShape>("HoverDotShape");
            RequireChoice<HoverDotEffect>("HoverDotEffect");
            RequireChoice<ScrollFeedbackStyle>("ScrollStyle");
            RequireChoice<DoubleClickStyle>("DoubleClickStyle");
            var buttons = RequireFields(appearance["MouseButtonSettings"],
                "Left", "Middle", "Right", "XButton1", "XButton2");
            foreach (var button in buttons)
                RequireFields(button.Value, "IsEnabled", "Color");

            void RequireChoice<T>(string field) where T : struct, Enum
            {
                if (appearance[field] is not JsonValue value || !value.TryGetValue<string>(out var name)
                    || !Enum.GetNames<T>().Contains(name, StringComparer.OrdinalIgnoreCase))
                    throw new InvalidDataException($"Invalid ClickShow visual profile: Appearance.{field}.");
            }
        }

        private static JsonObject RequireFields(JsonNode node, params string[] fields)
        {
            if (node is not JsonObject obj || obj.Count != fields.Length || !fields.All(obj.ContainsKey))
                throw new InvalidDataException($"Invalid ClickShow visual profile fields at {node?.GetPath() ?? "$"}.");
            return obj;
        }
    }
}
