using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using ClickShow.MouseHook;
using ClickShow.Settings;

namespace ClickShow.Utility
{
    /// <summary>
    /// 配置读写：v2 存 %APPDATA%\ClickShow\setting.json；
    /// 首次运行自动从旧版 我的文档\ClickShow.setting 迁移（双套取相同初值）。
    /// </summary>
    public static class SettingsStore
    {
        /// <summary>测试/体验用的隔离目录：设置 CLICKSHOW_DATA_DIR 后配置与更新通知状态不会读写正式目录。</summary>
        public static string DataDirectoryOverride =>
            Environment.GetEnvironmentVariable("CLICKSHOW_DATA_DIR");

        public static bool IsIsolatedDataDirectory =>
            !string.IsNullOrWhiteSpace(DataDirectoryOverride);

        public static string DataDirectory
        {
            get
            {
                var overridden = DataDirectoryOverride;
                if (!string.IsNullOrWhiteSpace(overridden))
                {
                    return Path.GetFullPath(overridden);
                }
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "ClickShow");
            }
        }

        /// <summary>隔离目录使用独立的单实例名，允许与正式安装版同时运行。</summary>
        public static string InstanceSuffix
        {
            get
            {
                if (!IsIsolatedDataDirectory)
                {
                    return "";
                }
                var text = DataDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    .ToLowerInvariant();
                ulong hash = 14695981039346656037UL;
                foreach (var ch in text)
                {
                    hash ^= ch;
                    hash *= 1099511628211UL;
                }
                return "." + hash.ToString("x16");
            }
        }

        public static string NewPath
        {
            get
            {
                return Path.Combine(DataDirectory, "setting.json");
            }
        }

        private static string LegacyPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "ClickShow.setting"); }
        }

        public static AppSetting Load(out string notice)
        {
            return LoadFromPath(NewPath, IsIsolatedDataDirectory ? null : LegacyPath, out notice);
        }

        private static readonly object SaveGate = new();
        private static readonly MouseButtons[] RequiredButtons =
        {
            MouseButtons.Left, MouseButtons.Middle, MouseButtons.Right, MouseButtons.XButton1, MouseButtons.XButton2
        };
        private static readonly char[] InvalidFileNameChars = Path.GetInvalidFileNameChars();

        internal static AppSetting LoadFromPath(string settingsPath, string legacyPath, out string notice)
        {
            notice = null;
            var current = TryRead(settingsPath, out var error);
            if (current != null)
            {
                return current;
            }
            if (error != null)
            {
                AppLog.Error("Failed to load settings file.", error);
            }

            var backup = TryRead(settingsPath + ".bak", out var backupError);
            if (backup != null)
            {
                notice = Res("configBackupRestored", Languages.Resolve(backup.Language) == "zh-CN"
                    ? "已使用上一次的设置备份。"
                    : "Using the previous settings backup. ");
                try
                {
                    SaveToPath(backup, settingsPath);
                }
                catch (Exception ex)
                {
                    AppLog.Error("Failed to restore settings backup.", ex);
                    notice += ex.Message;
                }
                return backup;
            }
            if (backupError != null)
            {
                AppLog.Error("Settings backup could not be loaded.", backupError);
            }

            if (error == null && !string.IsNullOrEmpty(legacyPath) && File.Exists(legacyPath))
            {
                try
                {
                    var migrated = ImportFrom(legacyPath);
                    SaveToPath(migrated, settingsPath);
                    return migrated;
                }
                catch (Exception ex)
                {
                    notice = Res("migrateFail", "Failed to migrate legacy settings. ") + ex.Message;
                    return new AppSetting();
                }
            }

            if (error != null || backupError != null)
            {
                notice = Res("configCorrupt", "Using default settings. ") + (error ?? backupError).Message;
                return new AppSetting();
            }
            // 完全没有配置文件且没有历史/备份：视为首次开箱，稍后显示引导。
            return new AppSetting { OnboardingCompleted = false };
        }

        private static string Res(string key, string fallback)
        {
            return System.Windows.Application.Current?.TryFindResource(key) as string ?? fallback;
        }

        private static AppSetting TryRead(string path, out Exception error)
        {
            error = null;
            try
            {
                return File.Exists(path) ? ImportFrom(path) : null;
            }
            catch (Exception ex)
            {
                error = ex;
                return null;
            }
        }

        // App 在单实例检查前就读取主题。这里只读，不能修复文件或提前写入迁移结果。
        internal static AppSetting ReadStartupSetting(string path)
        {
            return TryRead(path, out _) ?? TryRead(path + ".bak", out _);
        }

        public static string ReadLanguageCode() => ReadStartupSetting(NewPath)?.Language;

        public static string ReadAccentCode() => ReadStartupSetting(NewPath)?.AccentColor ?? AccentPalette.DefaultKey;

        public static string ReadAccentCustomColor() => ReadStartupSetting(NewPath)?.CustomAccentColor ?? "#FF3B82F6";

        public static UiThemeMode ReadUiThemeMode() => ReadStartupSetting(NewPath)?.UiThemeMode ?? UiThemeMode.System;

        public static AppSetting ImportFrom(string path) => SettingsJson.Parse(File.ReadAllText(path));

        /// <summary>在换入或保存前完整检查设置及所有外观，不修改对象，也不触发变更事件。</summary>
        internal static void Validate(AppSetting setting)
        {
            ArgumentNullException.ThrowIfNull(setting);
            Require(Enum.IsDefined(setting.ProfileMode), nameof(setting.ProfileMode));
            Require(Enum.IsDefined(setting.UiThemeMode), nameof(setting.UiThemeMode));
            Require(setting.Language == "" || Languages.Supported.Contains(setting.Language), nameof(setting.Language));
            Require(AccentPalette.IsKnown(setting.AccentColor), nameof(setting.AccentColor));
            ValidateColor(setting.CustomAccentColor, nameof(setting.CustomAccentColor));
            Require(Enum.IsDefined(setting.FocusActivation), nameof(setting.FocusActivation));
            Require(AppSetting.FocusColorModes.Contains(setting.FocusColorMode), nameof(setting.FocusColorMode));
            if (setting.FocusColor != "" || setting.FocusColorMode == "Custom")
                ValidateColor(setting.FocusColor, nameof(setting.FocusColor));
            Require(setting.FrameRate is 0 or (>= 30 and <= 120), nameof(setting.FrameRate));

            const string displayPrefix = @"\\.\DISPLAY";
            var displays = setting.TargetDisplays;
            Require(displays is { Length: <= 64 }
                && displays.Distinct(StringComparer.OrdinalIgnoreCase).Count() == displays.Length,
                nameof(setting.TargetDisplays));
            foreach (var display in displays)
                Require(display is { Length: < 32 } && display.Length > displayPrefix.Length
                    && display.StartsWith(displayPrefix, StringComparison.OrdinalIgnoreCase)
                    && display.AsSpan(displayPrefix.Length).IndexOfAnyExcept("0123456789".AsSpan()) < 0,
                    nameof(setting.TargetDisplays));

            // 空串禁用；快捷键语法由注册端解析。
            const int maxShortcutLength = 64;
            Require(setting.ToggleShortcut is { Length: <= maxShortcutLength }, nameof(setting.ToggleShortcut));
            Require(setting.PresentationShortcut is { Length: <= maxShortcutLength }, nameof(setting.PresentationShortcut));
            Require(setting.FocusShortcut is { Length: <= maxShortcutLength }, nameof(setting.FocusShortcut));

            Require(SideButtonTrigger.IsValidStored(setting.SideButton1Trigger), nameof(setting.SideButton1Trigger));
            Require(SideButtonTrigger.IsValidStored(setting.SideButton2Trigger), nameof(setting.SideButton2Trigger));
            Require(setting.SideButtonRules != null && setting.SideButtonRules.Count <= 64,
                nameof(setting.SideButtonRules));
            foreach (var rule in setting.SideButtonRules)
            {
                Require(rule != null && rule.Side is 1 or 2, nameof(setting.SideButtonRules));
                Require(rule.Process is { Length: > 0 and <= 255 }
                    && rule.Process.IndexOfAny(InvalidFileNameChars) < 0,
                    nameof(setting.SideButtonRules));
                Require(SideButtonTrigger.TryParse(rule.Trigger, out _), nameof(setting.SideButtonRules));
            }
            // 未保存过窗口大小时为 0。允许多屏和高分屏，不把当前屏幕大小当成配置上限。
            Require(setting.WindowWidth is >= 0 and <= 65535, nameof(setting.WindowWidth));
            Require(setting.WindowHeight is >= 0 and <= 65535, nameof(setting.WindowHeight));

            Require(setting.SilentProcesses != null, nameof(setting.SilentProcesses));
            for (var i = 0; i < setting.SilentProcesses.Count; i++)
            {
                // 兼容旧版不带 .exe 的进程名。图标解析器会拼接路径，不能传入目录或空文件名。
                var name = setting.SilentProcesses[i];
                Require(name is { Length: > 0 and <= 255 }
                    && name.IndexOfAny(InvalidFileNameChars) < 0
                    && !name.EndsWith('.')
                    && !string.IsNullOrWhiteSpace(Path.GetFileNameWithoutExtension(name)),
                    $"SilentProcesses[{i}]");
            }
            Require(setting.SilentWhitelist != null, nameof(setting.SilentWhitelist));
            for (var i = 0; i < setting.SilentWhitelist.Count; i++)
            {
                var name = setting.SilentWhitelist[i];
                Require(name is { Length: > 0 and <= 255 }
                    && name.IndexOfAny(InvalidFileNameChars) < 0
                    && !name.EndsWith('.')
                    && !string.IsNullOrWhiteSpace(Path.GetFileNameWithoutExtension(name)),
                    $"SilentWhitelist[{i}]");
            }

            ValidateAppearance(setting.Light, nameof(setting.Light));
            ValidateAppearance(setting.Dark, nameof(setting.Dark));
            Require(setting.AppProfiles != null, nameof(setting.AppProfiles));
            foreach (var (name, profile) in setting.AppProfiles)
            {
                Require(name is { Length: > 4 and <= 255 }
                    && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                    && name.IndexOfAny(InvalidFileNameChars) < 0
                    && !string.IsNullOrWhiteSpace(Path.GetFileNameWithoutExtension(name)),
                    nameof(setting.AppProfiles));
                ValidateAppearance(profile?.Appearance, $"AppProfiles[{name}].Appearance");
            }
            if (setting.PresentationProfile != null)
                ValidateAppearance(setting.PresentationProfile.Appearance, "PresentationProfile.Appearance");
        }

        internal static void ValidateAppearance(AppearanceSetting appearance, string path)
        {
            Require(appearance != null, path);
            // 早期版本允许 10 px 浮标和 100–800 ms 波纹；范围比较也会拒绝 NaN 和无穷大。
            Require(appearance.IndicatorSize is >= 50 and <= 400, path + ".IndicatorSize");
            Require(appearance.HoverDotSize is >= 10 and <= 200, path + ".HoverDotSize");
            Require(appearance.RippleDurationMs is >= 100 and <= 800, path + ".RippleDurationMs");
            Require(Enum.IsDefined(appearance.DoubleClickStyle), path + ".DoubleClickStyle");
            Require(appearance.ScrollUpStartDistance is >= 8 and <= 36, path + ".ScrollUpStartDistance");
            Require(appearance.ScrollDownStartDistance is >= 8 and <= 36, path + ".ScrollDownStartDistance");
            Require(appearance.ScrollTravelDistance is >= 4 and <= 30, path + ".ScrollTravelDistance");
            Require(RippleEasingFactory.Supported.Contains(appearance.RippleEasing), path + ".RippleEasing");
            Require(appearance.RipplePreset == "Custom" || RippleThemePresets.Ids.Contains(appearance.RipplePreset),
                path + ".RipplePreset");
            Require(IsButtonOrCustom(appearance.ScrollFeedbackColorMode), path + ".ScrollFeedbackColorMode");
            ValidateColor(appearance.ScrollFeedbackColor, path + ".ScrollFeedbackColor");
            Require(AppearanceSetting.TrailColorModes.Contains(appearance.TrailColorMode), path + ".TrailColorMode");
            ValidateColor(appearance.TrailColor, path + ".TrailColor");
            Require(appearance.TrailSpeed is >= 300 and <= 2400 && appearance.TrailSpeed % 50 == 0,
                path + ".TrailSpeed");
            Require(appearance.TrailLength is >= 30 and <= 240 && appearance.TrailLength % 5 == 0,
                path + ".TrailLength");
            Require(appearance.TrailFadeMs is >= 80 and <= 400 && appearance.TrailFadeMs % 10 == 0,
                path + ".TrailFadeMs");
            ValidateColor(appearance.HoverDotFill, path + ".HoverDotFill");

            var buttons = appearance.MouseButtonSettings;
            Require(buttons?.Count == RequiredButtons.Length, path + ".MouseButtonSettings");
            foreach (var key in RequiredButtons)
            {
                var field = $"{path}.MouseButtonSettings.{key}";
                Require(buttons.TryGetValue(key, out var button) && button != null, field);
                ValidateColor(button.Color, field + ".Color");
            }
        }

        private static bool IsButtonOrCustom(string mode) =>
            mode is "Left" or "Middle" or "Right" or "XButton1" or "XButton2" or "Custom";

        // WPF 画刷和原生效果均支持 #RRGGBB / #AARRGGBB。
        internal static bool IsValidColor(string color) =>
            color is { Length: 7 or 9 } && color[0] == '#'
            && color.AsSpan(1).IndexOfAnyExcept("0123456789abcdefABCDEF".AsSpan()) < 0;

        private static void ValidateColor(string color, string path) => Require(IsValidColor(color), path);

        private static void Require(bool valid, string path)
        {
            if (!valid)
            {
                throw new InvalidDataException($"Invalid ClickShow setting: {path}.");
            }
        }

        public static void Save(AppSetting setting)
        {
            SaveToPath(setting, NewPath);
        }

        internal static void SaveToPath(AppSetting setting, string settingsPath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(settingsPath);
            lock (SaveGate)
            {
                Validate(setting);
                var json = MyJsonConverter.Serialize(setting);
                var backup = false;
                if (File.Exists(settingsPath))
                {
                    var previous = File.ReadAllText(settingsPath);
                    if (previous == json)
                    {
                        return;
                    }

                    try
                    {
                        var current = SettingsJson.Parse(previous);
                        if (MyJsonConverter.Serialize(current) == json)
                        {
                            return;
                        }
                        backup = true;
                    }
                    catch (InvalidDataException)
                    {
                        // 恢复或覆盖损坏的主文件时，绝不能把它轮换进 .bak。
                    }
                }

                WriteAtomically(settingsPath, json, backup);
            }
        }

        private static void WriteAtomically(string settingsPath, string json, bool backup)
        {
            var directory = Path.GetDirectoryName(settingsPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }
            var temporaryPath = settingsPath + ".tmp";
            try
            {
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

                if (backup)
                {
                    // 无法建立备份时让调用方看到错误，不能退化为无备份覆盖。
                    File.Replace(temporaryPath, settingsPath, settingsPath + ".bak", ignoreMetadataErrors: true);
                }
                else
                {
                    File.Move(temporaryPath, settingsPath, overwrite: true);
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
                    File.Delete(temporaryPath);
                }
                catch
                {
                }
            }
        }
    }
}
