using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows.Forms;
using System.Windows.Media;
using ClickShow.Settings;
using System.Windows;

namespace ClickShow.Utility
{
    /// <summary>
    /// 配置读写：v2 存 %APPDATA%\ClickShow\setting.json；
    /// 首次运行自动从旧版 我的文档\ClickShow.setting 迁移（双套取相同初值）。
    /// </summary>
    public static class SettingsStore
    {
        public static string NewPath
        {
            get
            {
                var dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "ClickShow");
                return Path.Combine(dir, "setting.json");
            }
        }

        private static string LegacyPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "ClickShow.setting"); }
        }

        public static AppSetting Load(out string notice)
        {
            return LoadFromPath(NewPath, LegacyPath, out notice);
        }

        internal static AppSetting LoadFromPath(
            string settingsPath,
            string legacyPath,
            out string notice)
        {
            notice = null;

            if (File.Exists(settingsPath))
            {
                try
                {
                    return DeserializeSetting(File.ReadAllText(settingsPath));
                }
                catch (Exception ex)
                {
                    AppLog.Error("Failed to load settings file.", ex);
                    if (TryLoadBackup(settingsPath, out var backup, out var backupError))
                    {
                        notice = Res(
                            "configCorrupt",
                            "Settings file is corrupted; the previous backup was restored. ");
                        try
                        {
                            SaveToPath(backup, settingsPath);
                        }
                        catch (Exception saveError)
                        {
                            AppLog.Error("Failed to restore settings backup.", saveError);
                        }
                        return backup;
                    }

                    notice = Res("configCorrupt", "Settings file is corrupted; defaults restored. ")
                        + ex.Message;
                    if (backupError != null)
                    {
                        AppLog.Error("Settings backup could not be loaded.", backupError);
                    }
                    return new AppSetting();
                }
            }

            if (TryLoadBackup(settingsPath, out var recoveredBackup, out _))
            {
                notice = Res(
                    "configCorrupt",
                    "Settings file was missing; the previous backup was restored. ");
                try
                {
                    SaveToPath(recoveredBackup, settingsPath);
                }
                catch (Exception restoreError)
                {
                    AppLog.Error("Failed to restore the missing settings file.", restoreError);
                }
                return recoveredBackup;
            }

            if (!string.IsNullOrEmpty(legacyPath) && File.Exists(legacyPath))
            {
                try
                {
                    var appearance = ParseLegacy(File.ReadAllText(legacyPath));
                    var setting = AppSetting.FromSingleAppearance(appearance);
                    SaveToPath(setting, settingsPath);
                    return setting;
                }
                catch (Exception ex)
                {
                    notice = Res("migrateFail", "Failed to migrate legacy settings; defaults are in use. ") + ex.Message;
                    return new AppSetting();
                }
            }

            return new AppSetting();
        }

        /// <summary>
        /// 轻量读取已保存的语言代码（未保存过返回 null，交由 Languages.Resolve 按系统语言决定）。
        /// </summary>
        public static string ReadLanguageCode()
        {
            try
            {
                if (!File.Exists(NewPath))
                {
                    return null;
                }
                using var doc = JsonDocument.Parse(File.ReadAllText(NewPath));
                if (doc.RootElement.TryGetProperty("Language", out var el) && el.ValueKind == JsonValueKind.String)
                {
                    return el.GetString();
                }
            }
            catch
            {
            }
            return null;
        }

        /// <summary>读取已保存的强调色预设；缺失或无效时使用默认科技蓝。</summary>
        public static string ReadAccentCode()
        {
            try
            {
                if (!File.Exists(NewPath))
                {
                    return AccentPalette.DefaultKey;
                }
                using var doc = JsonDocument.Parse(File.ReadAllText(NewPath));
                if (doc.RootElement.TryGetProperty("AccentColor", out var el)
                    && el.ValueKind == JsonValueKind.String
                    && AccentPalette.IsKnown(el.GetString()))
                {
                    return el.GetString();
                }
            }
            catch
            {
            }
            return AccentPalette.DefaultKey;
        }

        /// <summary>读取自定义界面强调色；缺失或无效时使用默认色。</summary>
        public static string ReadAccentCustomColor()
        {
            try
            {
                if (!File.Exists(NewPath))
                {
                    return "#FF3B82F6";
                }

                using var doc = JsonDocument.Parse(File.ReadAllText(NewPath));
                if (doc.RootElement.TryGetProperty("CustomAccentColor", out var el)
                    && el.ValueKind == JsonValueKind.String
                    && !string.IsNullOrWhiteSpace(el.GetString()))
                {
                    return el.GetString();
                }
            }
            catch
            {
            }

            return "#FF3B82F6";
        }

        /// <summary>读取界面主题模式；缺失或无效时跟随系统。</summary>
        public static UiThemeMode ReadUiThemeMode()
        {
            try
            {
                if (!File.Exists(NewPath))
                {
                    return UiThemeMode.System;
                }
                using var doc = JsonDocument.Parse(File.ReadAllText(NewPath));
                if (doc.RootElement.TryGetProperty("UiThemeMode", out var el)
                    && el.ValueKind == JsonValueKind.String
                    && Enum.TryParse<UiThemeMode>(el.GetString(), true, out var mode))
                {
                    return mode;
                }
            }
            catch
            {
            }
            return UiThemeMode.System;
        }

        public static void Save(AppSetting setting)
        {
            SaveToPath(setting, NewPath);
        }

        internal static void SaveToPath(AppSetting setting, string settingsPath)
        {
            if (setting == null)
            {
                throw new ArgumentNullException(nameof(setting));
            }

            if (string.IsNullOrWhiteSpace(settingsPath))
            {
                throw new ArgumentException("A settings path is required.", nameof(settingsPath));
            }

            var directory = Path.GetDirectoryName(settingsPath);
            if (string.IsNullOrEmpty(directory))
            {
                directory = Directory.GetCurrentDirectory();
            }
            Directory.CreateDirectory(directory);
            var temporaryPath = settingsPath + ".tmp";
            var backupPath = settingsPath + ".bak";
            try
            {
                var json = MyJsonConverter.Serialize(setting);
                using (var stream = new FileStream(
                           temporaryPath,
                           FileMode.Create,
                           FileAccess.Write,
                           FileShare.None,
                           4096,
                           FileOptions.WriteThrough))
                using (var writer = new StreamWriter(
                           stream,
                           new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
                {
                    writer.Write(json);
                    writer.Flush();
                    stream.Flush(flushToDisk: true);
                }

                if (File.Exists(settingsPath))
                {
                    try
                    {
                        File.Replace(temporaryPath, settingsPath, backupPath, ignoreMetadataErrors: true);
                    }
                    catch (PlatformNotSupportedException)
                    {
                        File.Move(temporaryPath, settingsPath, overwrite: true);
                    }
                    catch (IOException)
                    {
                        File.Move(temporaryPath, settingsPath, overwrite: true);
                    }
                }
                else
                {
                    File.Move(temporaryPath, settingsPath);
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("Failed to save settings.", ex);
                throw;
            }
            finally
            {
                try
                {
                    if (File.Exists(temporaryPath))
                    {
                        File.Delete(temporaryPath);
                    }
                }
                catch
                {
                }
            }
        }

        /// <summary>
        /// 从文件导入配置：兼容 v2 json 与旧版单套配置。
        /// </summary>
        public static AppSetting ImportFrom(string path)
        {
            var text = File.ReadAllText(path);
            using (var doc = JsonDocument.Parse(text))
            {
                if (doc.RootElement.TryGetProperty("Light", out _))
                {
                    return DeserializeSetting(text);
                }
            }
            return AppSetting.FromSingleAppearance(ParseLegacy(text));
        }

        private static AppSetting DeserializeSetting(string json)
        {
            var setting = MyJsonConverter.Deserialize<AppSetting>(json);
            if (setting == null)
            {
                throw new InvalidDataException("The settings file did not contain a settings object.");
            }

            MigrateLegacyScrollTravel(setting, json);
            MigrateLegacyScrollFeedbackDefault(setting, json);
            if (!json.Contains("\"RipplePreset\""))
            {
                // 旧 v2 配置没有预设字段：颜色是用户自定义的，不能标成预设
                setting.Light.RipplePreset = "Custom";
                setting.Dark.RipplePreset = "Custom";
            }
            return setting;
        }

        private static bool TryLoadBackup(
            string settingsPath,
            out AppSetting setting,
            out Exception error)
        {
            setting = null;
            error = null;
            var backupPath = settingsPath + ".bak";
            if (!File.Exists(backupPath))
            {
                return false;
            }

            try
            {
                setting = DeserializeSetting(File.ReadAllText(backupPath));
                return true;
            }
            catch (Exception ex)
            {
                error = ex;
                return false;
            }
        }

        /// <summary>
        /// 解析旧版 DataContractJsonSerializer 生成的配置。
        /// 字典序列化为 [{"Key":1048576,"Value":{"Color":"...","IsEnabled":true}}, ...]
        /// </summary>
        private static string Res(string key, string fallback)
        {
            return System.Windows.Application.Current?.TryFindResource(key) as string ?? fallback;
        }

        private static void MigrateLegacyScrollTravel(AppSetting setting, string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (!doc.RootElement.TryGetProperty("Light", out var light))
                {
                    return;
                }

                MigrateAppearanceScrollTravel(setting.Light, light);
                if (doc.RootElement.TryGetProperty("Dark", out var dark))
                {
                    MigrateAppearanceScrollTravel(setting.Dark, dark);
                }
            }
            catch
            {
            }
        }

        /// <summary>
        /// 2.5.0 之前没有“滚轮反馈”字段。升级时保持旧用户原来的关闭状态；
        /// 只有全新配置才使用开启的首次体验默认值。
        /// </summary>
        private static void MigrateLegacyScrollFeedbackDefault(AppSetting setting, string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("Light", out var light)
                    && !light.TryGetProperty("EnableScrollFeedback", out _))
                {
                    setting.Light.EnableScrollFeedback = false;
                }
                if (doc.RootElement.TryGetProperty("Dark", out var dark)
                    && !dark.TryGetProperty("EnableScrollFeedback", out _))
                {
                    setting.Dark.EnableScrollFeedback = false;
                }
            }
            catch
            {
            }
        }

        private static void MigrateAppearanceScrollTravel(
            AppearanceSetting appearance,
            JsonElement json)
        {
            if (json.TryGetProperty("ScrollTravelDistance", out _))
            {
                return;
            }

            if (json.TryGetProperty("ScrollDownDistance", out var down)
                && down.TryGetInt32(out var downValue))
            {
                appearance.ScrollTravelDistance = downValue;
            }
            else if (json.TryGetProperty("ScrollUpDistance", out var up)
                     && up.TryGetInt32(out var upValue))
            {
                appearance.ScrollTravelDistance = upValue;
            }
        }

        private static AppearanceSetting ParseLegacy(string json)
        {
            var appearance = new AppearanceSetting();
            // 旧配置颜色是用户自定义的，不能标成预设
            appearance.RipplePreset = "Custom";
            // 旧版没有滚轮反馈，升级时不主动改变用户原有体验
            appearance.EnableScrollFeedback = false;
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.TryGetProperty("EnableClickCircle", out var v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                appearance.EnableClickCircle = v.GetBoolean();
            }
            if (root.TryGetProperty("EnableHoverDot", out v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                appearance.EnableHoverDot = v.GetBoolean();
            }
            if (root.TryGetProperty("IndicatorSize", out v) && v.ValueKind == JsonValueKind.Number)
            {
                appearance.IndicatorSize = v.GetDouble();
            }
            if (root.TryGetProperty("HoverDotSize", out v) && v.ValueKind == JsonValueKind.Number)
            {
                appearance.HoverDotSize = v.GetDouble();
            }
            if (root.TryGetProperty("HoverDotFill", out v) && v.ValueKind == JsonValueKind.String)
            {
                appearance.HoverDotFill = v.GetString();
            }
            if (root.TryGetProperty("MouseButtonSettings", out v) && v.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in v.EnumerateArray())
                {
                    if (!item.TryGetProperty("Key", out var keyEl))
                    {
                        continue;
                    }

                    MouseButtons button;
                    if (keyEl.ValueKind == JsonValueKind.Number)
                    {
                        button = (MouseButtons)keyEl.GetInt32();
                    }
                    else if (keyEl.ValueKind == JsonValueKind.String && Enum.TryParse(keyEl.GetString(), out MouseButtons named))
                    {
                        button = named;
                    }
                    else
                    {
                        continue;
                    }

                    if (!appearance.MouseButtonSettings.TryGetValue(button, out var bs))
                    {
                        bs = new ButtonSetting();
                        appearance.MouseButtonSettings[button] = bs;
                    }

                    if (item.TryGetProperty("Value", out var valueEl))
                    {
                        if (valueEl.TryGetProperty("Color", out var colorEl) && colorEl.ValueKind == JsonValueKind.String)
                        {
                            bs.Color = colorEl.GetString();
                        }
                        if (valueEl.TryGetProperty("IsEnabled", out var enabledEl) && enabledEl.ValueKind is JsonValueKind.True or JsonValueKind.False)
                        {
                            bs.IsEnabled = enabledEl.GetBoolean();
                        }
                    }
                }
            }

            return appearance;
        }
    }
}
