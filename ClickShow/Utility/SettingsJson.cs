using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows.Forms;
using ClickShow.Settings;

namespace ClickShow.Utility
{
    /// <summary>导入、启动和备份共用的格式识别与迁移。只有通过完整校验的配置才能返回。</summary>
    internal static class SettingsJson
    {
        internal static readonly JsonNodeOptions NodeOptions = new() { PropertyNameCaseInsensitive = true };
        private static readonly string[] AppearanceFields = typeof(AppearanceSetting).GetProperties()
            .Where(property => property.CanWrite)
            .Select(property => property.Name)
            .ToArray();

        internal static AppSetting Parse(string json)
        {
            try
            {
                if (JsonNode.Parse(json, NodeOptions) is not JsonObject root)
                {
                    throw new InvalidDataException("Expected a ClickShow settings object.");
                }

                if (root[nameof(AppSetting.AppProfiles)] is JsonObject profiles)
                {
                    foreach (var pair in profiles)
                        VisualProfile.ValidateJson(pair.Value);
                }
                if (root[nameof(AppSetting.PresentationProfile)] is { } presentation)
                    VisualProfile.ValidateJson(presentation);

                var setting = MyJsonConverter.Deserialize<AppSetting>(json);
                if (!root.ContainsKey(nameof(AppSetting.TargetDisplays)) && root.TryGetPropertyValue("TargetDisplay", out var oldDisplay))
                {
                    var name = oldDisplay?.GetValue<string>() ?? throw new InvalidDataException("Invalid TargetDisplay.");
                    if (name != "") setting.TargetDisplays = new[] { name };
                }
                if (!root.ContainsKey(nameof(AppSetting.FocusColorMode)) && !string.IsNullOrEmpty(setting.FocusColor))
                    setting.FocusColorMode = "Custom";
                // Only migrate the untouched preview trio, never individually edited or cleared keys.
                if (!root.ContainsKey(nameof(AppSetting.FocusColor))
                    && setting.ToggleShortcut == "Ctrl+Alt+F8" && setting.PresentationShortcut == "Ctrl+Alt+F9"
                    && setting.FocusShortcut == "Ctrl+Alt+F10")
                {
                    setting.ToggleShortcut = AppSetting.DefaultToggleShortcut;
                    setting.PresentationShortcut = AppSetting.DefaultPresentationShortcut;
                    setting.FocusShortcut = AppSetting.DefaultFocusShortcut;
                }
                // Upgrades and legacy imports keep the look they were saved with.
                if (!root.ContainsKey(nameof(AppSetting.EnableGlow))) setting.EnableGlow = false;
                if (root.ContainsKey("Light") || root.ContainsKey("Dark"))
                {
                    // 任一套出现即为 v2；不能让缺失的一套被属性初值掩盖，或降级成旧版。
                    MigrateAppearance(setting.Light, root["Light"] as JsonObject, "Light", setting.EnableGlow);
                    MigrateAppearance(setting.Dark, root["Dark"] as JsonObject, "Dark", setting.EnableGlow);
                }
                else
                {
                    MigrateSingleAppearance(setting, root);
                }

                SettingsStore.Validate(setting);
                return setting;
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException or InvalidOperationException
                                      or FormatException or OverflowException)
            {
                throw new InvalidDataException("Invalid ClickShow settings JSON. " + ex.Message, ex);
            }
        }

        private static void MigrateAppearance(AppearanceSetting appearance, JsonObject source, string path, bool glow)
        {
            if (appearance == null || source == null
                || !(AppearanceFields.Any(source.ContainsKey)
                    || source.ContainsKey("ScrollUpDistance") || source.ContainsKey("ScrollDownDistance")))
            {
                throw new InvalidDataException($"Missing or empty ClickShow appearance: {path}.");
            }

            // Before fill and light were independent, an active Glow dot was hollow.
            // Preserve that choice for existing users. Newly enabled dots start solid.
            if (glow && appearance.EnableHoverDot && !source.ContainsKey(nameof(AppearanceSetting.HoverDotShape)))
                appearance.HoverDotShape = HoverDotShape.Hollow;

            // The original trail preview stored 110 even when the slider was untouched.
            // Never remap explicit settings exported by a morph-capable build.
            if (!source.ContainsKey(nameof(AppearanceSetting.EnableTrailMorph))
                && appearance.TrailLength == 110 && appearance.TrailSpeed == 1000
                && appearance.TrailFadeMs == 180 && appearance.TrailColorMode == "Auto")
            {
                appearance.TrailLength = (int)AppearanceSetting.DefaultTrailLength;
            }

            if (!source.ContainsKey("ScrollTravelDistance"))
            {
                if (source.TryGetPropertyValue("ScrollDownDistance", out var down))
                {
                    appearance.ScrollTravelDistance = down?.GetValue<int>()
                        ?? throw new InvalidDataException($"Invalid {path}.ScrollDownDistance.");
                }
                else if (source.TryGetPropertyValue("ScrollUpDistance", out var up))
                {
                    appearance.ScrollTravelDistance = up?.GetValue<int>()
                        ?? throw new InvalidDataException($"Invalid {path}.ScrollUpDistance.");
                }
            }

            // 2.5.0 之前没有滚轮反馈；早期版本的按键颜色没有预设名。
            if (!source.ContainsKey("EnableScrollFeedback"))
            {
                appearance.EnableScrollFeedback = false;
            }
            if (!source.ContainsKey("RipplePreset"))
            {
                appearance.RipplePreset = "Custom";
            }
        }

        private static void MigrateSingleAppearance(AppSetting setting, JsonObject root)
        {
            if (!root.ContainsKey("EnableClickCircle") && !root.ContainsKey("EnableHoverDot")
                && !root.ContainsKey("IndicatorSize") && !root.ContainsKey("HoverDotSize")
                && !root.ContainsKey("HoverDotFill") && !root.ContainsKey("MouseButtonSettings"))
            {
                throw new InvalidDataException("Unrecognized ClickShow settings format.");
            }

            // 旧版先后使用过 DataContract 的 Key/Value 数组和 System.Text.Json 的字典对象。
            // 两者都在五键初值上合并，且保留单套时期已存在的全局静默设置。
            var hasButtons = root.TryGetPropertyValue("MouseButtonSettings", out var buttons);
            var appearance = new AppearanceSetting();
            if (hasButtons)
            {
                ApplyLegacyButtons(appearance, buttons);
                root.Remove("MouseButtonSettings");
            }

            if (AppearanceFields.Any(root.ContainsKey))
            {
                var fields = MyJsonConverter.Deserialize<AppearanceSetting>(root.ToJsonString());
                fields.MouseButtonSettings = appearance.MouseButtonSettings;
                appearance = fields;
            }
            appearance.EnableScrollFeedback = false;
            appearance.RipplePreset = "Custom";
            setting.Light = appearance;
            setting.Dark = appearance.Clone();
        }

        private static void ApplyLegacyButtons(AppearanceSetting appearance, JsonNode buttons)
        {
            var seen = new HashSet<MouseButtons>();
            if (buttons is JsonArray { Count: > 0 } array)
            {
                foreach (var item in array)
                {
                    Apply(item?["Key"]?.ToString(), item?["Value"] as JsonObject);
                }
            }
            else if (buttons is JsonObject { Count: > 0 } map)
            {
                foreach (var pair in map)
                {
                    Apply(pair.Key, pair.Value as JsonObject);
                }
            }
            else
            {
                throw new InvalidDataException("Invalid legacy MouseButtonSettings.");
            }

            void Apply(string key, JsonObject value)
            {
                if (!Enum.TryParse<MouseButtons>(key, true, out var button)
                    || !appearance.MouseButtonSettings.TryGetValue(button, out var target)
                    || !seen.Add(button) || value == null
                    || (!value.ContainsKey("Color") && !value.ContainsKey("IsEnabled")))
                {
                    throw new InvalidDataException("Invalid legacy mouse button entry.");
                }
                if (value.TryGetPropertyValue("Color", out var color))
                {
                    target.Color = color?.GetValue<string>();
                }
                if (value.TryGetPropertyValue("IsEnabled", out var enabled))
                {
                    target.IsEnabled = enabled?.GetValue<bool>()
                        ?? throw new InvalidDataException("Invalid legacy IsEnabled.");
                }
            }
        }
    }
}
