using System;
using System.Collections.Generic;

namespace ClickShow.Utility
{
    public sealed class SettingsSearchEntry
    {
        public SettingsSearchEntry(
            string id, string page, string targetName, string titleKey,
            string[] keywordKeys, string[] aliases)
        {
            Id = id;
            Page = page;
            TargetName = targetName;
            TitleKey = titleKey;
            KeywordKeys = keywordKeys ?? Array.Empty<string>();
            Aliases = aliases ?? Array.Empty<string>();
        }

        public string Id { get; }
        public string Page { get; }
        public string TargetName { get; }
        public string TitleKey { get; }
        public string[] KeywordKeys { get; }
        public string[] Aliases { get; }
    }

    /// <summary>
    /// Language-neutral index of settings destinations. Localized labels and
    /// aliases are resolved by the window so switching languages needs no rebuild.
    /// </summary>
    public static class SettingsSearchCatalog
    {
        public static readonly IReadOnlyList<SettingsSearchEntry> Entries = new List<SettingsSearchEntry>
        {
            new SettingsSearchEntry("profile", "Appearance", "LayoutProfileCard", "secConfig",
                new[] { "followSystem", "alwaysLight", "alwaysDark", "editingLabel" },
                new[] { "profile", "light", "dark", "配置", "方案", "浅色", "深色", "跟随系统" }),
            new SettingsSearchEntry("effect-style", "Appearance", "EffectStyleGroup", "effectStyle",
                new[] { "effectClassic", "effectGlow" },
                new[] { "classic", "glow", "style", "经典", "凝光", "风格" }),
            new SettingsSearchEntry("ripple-size", "Appearance", "RippleSizeRow", "rippleSize",
                new[] { "rippleSizeFeelCompact", "rippleSizeFeelBalanced", "rippleSizeFeelBold" },
                new[] { "size", "px", "大小", "尺寸", "直径" }),
            new SettingsSearchEntry("ripple-duration", "Appearance", "RippleDurationRow", "rippleDuration",
                new[] { "rippleDurationFeelQuick", "rippleDurationFeelNatural", "rippleDurationFeelCalm", "rippleDurationFeelSlow" },
                new[] { "duration", "time", "speed", "ms", "时长", "时间", "速度" }),
            new SettingsSearchEntry("easing", "Appearance", "EasingRow", "easingStyle",
                new[] { "easingLinear", "easingDecel", "easingExpo", "easingBack", "easingElastic" },
                new[] { "easing", "curve", "缓动", "扩散", "曲线" }),
            new SettingsSearchEntry("hold", "Appearance", "HoldFeedbackRow", "holdFeedback",
                new[] { "holdBreathing", "holdInertia", "holdTextSelection", "holdFeedbackHint" },
                new[] { "hold", "press", "long", "按住", "长按", "呼吸", "惯性", "文字选择" }),
            new SettingsSearchEntry("theme-presets", "Appearance", "LayoutPresetCard", "presetTheme",
                new[] { "presetClassic", "presetNeon", "presetCandy", "presetOcean", "presetSunset", "presetForest", "presetBerry", "presetMacaron" },
                new[] { "palette", "colors", "主题", "预设", "配色", "颜色" }),
            new SettingsSearchEntry("colors", "Appearance", "LayoutColorCard", "layoutButtonColors",
                new[] { "tileLeft", "tileMiddle", "tileRight", "swatchLeftTip" },
                new[] { "color", "left", "middle", "right", "side", "颜色", "左键", "中键", "右键", "侧键" }),
            new SettingsSearchEntry("scroll", "Appearance", "LayoutScrollCard", "scrollFeedback",
                new[] { "scrollStylePush", "scrollStyleDoubleArc", "scrollUpStartDistance", "scrollDownStartDistance", "scrollTravelDistance", "scrollFeedbackColor", "scrollFeedbackHint" },
                new[] { "scroll", "wheel", "滚轮", "滚动", "提示", "轻推", "双弧" }),
            new SettingsSearchEntry("hover-dot", "Appearance", "LayoutDotCard", "secHoverDot",
                new[] { "hoverDotShape", "hoverDotEffect", "hoverDotSize", "hoverDotSolid", "hoverDotHollow" },
                new[] { "dot", "cursor", "pointer", "mouse", "浮标", "鼠标", "光效", "实心", "空心" }),
            new SettingsSearchEntry("trail", "Appearance", "LayoutTrailSection", "trailTitle",
                new[] { "trailMorph", "trailColor", "trailSpeed", "trailLength", "trailFadeMs", "trailPreviewHint" },
                new[] { "trail", "comet", "morph", "拖尾", "流光", "彗星", "变形" }),

            new SettingsSearchEntry("double-click", "Appearance", "DoubleEchoRow", "doubleEcho",
                new[] { "doubleEchoHint", "echoChase", "echoBloom", "echoLens" },
                new[] { "double click", "双击", "双击样式", "双击特效" }),
            new SettingsSearchEntry("adaptive-dot", "Appearance", "AdaptiveHoverRow", "adaptiveHover",
                new[] { "adaptiveHoverHint" }, new[] { "adaptive marker", "智能浮标" }),
            new SettingsSearchEntry("trail-shaping", "Appearance", "LayoutTrailSection", "trailShaping",
                new[] { "trailShapingHint", "trailTitle" }, new[] { "smoothing", "轨迹塑形", "曲线" }),
            new SettingsSearchEntry("desktop-effects", "Scenes", "SceneStatusCard", "allEffects",
                new[] { "sceneStatus", "statusDetails" }, new[] { "桌面特效", "全部特效", "总开关", "status", "master" }),
            new SettingsSearchEntry("capture", "Scenes", "CaptureRow", "showEffectsInCapture",
                new[] { "showEffectsInCaptureHint" }, new[] { "截图", "截屏", "录屏", "屏幕录制", "隐藏", "screenshot", "screen recording" }),
            new SettingsSearchEntry("presentation", "Scenes", "PresentationCard", "presentMode",
                new[] { "presentHint", "sceneSave" }, new[] { "演示", "操作提示", "按键显示", "badge" }),
            new SettingsSearchEntry("shortcuts", "Scenes", "SceneHotkeysCard", "globalKeys",
                new[] { "allEffects", "presentMode", "keyClear", "keyReset" }, new[] { "hotkey", "热键", "录制", "按键冲突" }),
            new SettingsSearchEntry("focus", "Scenes", "FocusRow", "focusBeacon",
                new[] { "focusActivation", "focusLeftCtrl", "focusRightCtrl", "focusShake", "focusCustomShortcut",
                    "focusFullScreenDim", "focusFullScreenHint",
                    "focusShortcutLabel", "focusCtrlHint", "focusShakeHint", "focusGestureHint", "focusHint", "focusColor", "focusSilver", "globalKeys" },
                new[] { "spotlight", "find my mouse", "double ctrl", "shake", "blackout", "找鼠标", "聚光", "凝光聚集", "凝聚环", "双击Ctrl", "双按Ctrl", "摇动鼠标", "摇鼠标", "增强聚焦", "全屏遮罩", "置黑" }),
            new SettingsSearchEntry("contrast", "Scenes", "ContrastRow", "contrastFeedback",
                new[] { "contrastHint" }, new[] { "无障碍", "色盲", "accessibility" }),
            new SettingsSearchEntry("app-scenes", "Scenes", "SceneAppsCard", "sceneApps",
                new[] { "sceneAppsHint" }, new[] { "指定程序", "per-app" }),
            new SettingsSearchEntry("monitors", "Scenes", "DisplayRow", "displayScope",
                new[] { "displayAll", "displayHint", "displayMissing" }, new[] { "多屏", "选屏", "显示器", "screen", "monitor" }),
            new SettingsSearchEntry("temporary-mute", "Scenes", "SceneMuteCard", "timedMute",
                new[] { "muteUntilExit", "muteResume" }, new[] { "定时", "暂停", "pause" }),
            new SettingsSearchEntry("visual-profile", "Scenes", "SceneShareCard", "sceneShare",
                new[] { "scenePrivacy", "visualExport", "visualImport" }, new[] { "配色分享", "share" }),
            new SettingsSearchEntry("silence", "Silence", "SilenceMasterCard", "enableSilence",
                new[] { "silenceMasterHint" },
                new[] { "silence", "mute", "hide", "静默", "隐藏", "关闭" }),
            new SettingsSearchEntry("fullscreen", "Silence", "FullscreenCard", "fullscreenHide",
                new[] { "fullscreenHideHint" },
                new[] { "fullscreen", "全屏" }),
            new SettingsSearchEntry("borderless", "Silence", "BorderlessCard", "borderlessFullscreenHide",
                new[] { "borderlessFullscreenHideHint" },
                new[] { "borderless", "game", "无边框", "游戏" }),
            new SettingsSearchEntry("silent-apps", "Silence", "ProcessSilenceCard", "processSilence",
                new[] { "processSilenceHint" },
                new[] { "process", "app", "program", "程序", "应用", "名单", "列表", "anti-cheat", "anticheat", "反作弊" }),
            new SettingsSearchEntry("whitelist", "Silence", "ProcessWhitelistCard", "processWhitelist",
                new[] { "processWhitelistHint", "processWhitelistEmpty" },
                new[] { "whitelist", "exception", "例外", "白名单" }),

            new SettingsSearchEntry("update", "General", "UpdateCard", "updateCheck",
                new[] { "updateAvailable", "updateFound", "updateLatest" },
                new[] { "update", "version", "check", "更新", "升级", "版本" }),
            new SettingsSearchEntry("autostart", "General", "GeneralPrefsCard", "autoStartLabel",
                new[] { "autoStartHint" },
                new[] { "startup", "auto", "开机", "自启", "启动" }),
            new SettingsSearchEntry("language", "General", "LanguageRow", "languageLabel",
                new[] { "languageHint" },
                new[] { "language", "i18n", "语言" }),
            new SettingsSearchEntry("ui-theme", "General", "UiThemeBar", "uiTheme",
                new[] { "themeSystem", "themeLight", "themeDark" },
                new[] { "theme", "system", "light", "dark", "界面", "主题", "深色", "浅色", "跟随系统" }),
            new SettingsSearchEntry("accent", "General", "AccentSwatches", "accentColor",
                new[] { "accentTechBlue", "accentCustom" },
                new[] { "accent", "color", "主题色", "强调色", "颜色" }),
            new SettingsSearchEntry("frame-rate", "General", "FrameRateCombo", "frameRate",
                new[] { "frameRateAuto" },
                new[] { "fps", "frame", "rate", "hz", "帧率", "刷新率", "帧数" }),
            new SettingsSearchEntry("notifications", "General", "NotificationsSwitch", "notificationsLabel",
                new[] { "notificationsHint" },
                new[] { "notification", "toast", "通知", "弹窗", "提示" }),
            new SettingsSearchEntry("export", "General", "ConfigCard", "exportButton",
                Array.Empty<string>(),
                new[] { "export", "save", "导出", "保存", "备份" }),
            new SettingsSearchEntry("import", "General", "ConfigCard", "importButton",
                Array.Empty<string>(),
                new[] { "import", "load", "导入", "恢复" }),
            new SettingsSearchEntry("reset", "General", "ConfigCard", "resetButton",
                Array.Empty<string>(),
                new[] { "reset", "default", "恢复默认", "重置" }),
            new SettingsSearchEntry("onboarding", "General", "ReplayOnboardingButton", "onboardingReplay",
                Array.Empty<string>(),
                new[] { "onboarding", "guide", "wizard", "引导", "新手", "教程" }),
            new SettingsSearchEntry("side-buttons", "General", "SideButtonCard", "sideButtonsTitle",
                new[] { "sideButtonsHint", "sideButtonX1", "sideButtonX2", "sideButtonSwap", "sideButtonRulesTitle" },
                new[] { "side", "button", "x1", "x2", "mouse", "侧键", "鼠标宏", "映射" }),
            new SettingsSearchEntry("diagnostics", "General", "DiagnosticsCard", "diagnosisTitle",
                new[] { "diagnosisRecord", "diagnosisExport", "diagnosisOpen", "diagnosisHint" },
                new[] { "logs", "report", "troubleshooting", "crash", "performance", "日志", "报错", "卡顿", "闪退", "崩溃", "性能" })
        };

        /// <summary>All whitespace-separated tokens must appear in the haystack.</summary>
        public static bool Matches(string query, string haystack)
        {
            if (string.IsNullOrWhiteSpace(query) || string.IsNullOrEmpty(haystack))
            {
                return false;
            }
            var tokens = query.Split(new[] { ' ', '\t', '\r', '\n', '　' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length == 0)
            {
                return false;
            }
            foreach (var token in tokens)
            {
                if (haystack.IndexOf(token, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
