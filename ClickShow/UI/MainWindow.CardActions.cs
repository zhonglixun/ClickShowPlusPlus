using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using ClickShow.Settings;
using ClickShow.Utility;

namespace ClickShow
{
    public partial class MainWindow
    {
        private void RestoreSnapshot(AppSetting snapshot)
        {
            if (snapshot == null)
            {
                return;
            }
            try
            {
                ReplaceSetting(snapshot.Clone());
            }
            catch (Exception ex)
            {
                ShowInlineNotice(NoticeSeverity.Error, L("saveError") + ex.Message);
            }
        }

        private void RippleCardReset_Click(object sender, RoutedEventArgs e)
        {
            if (Editing == null) return;
            var defaults = new AppearanceSetting();
            Editing.EnableClickCircle = defaults.EnableClickCircle;
            Editing.DoubleClickEcho = defaults.DoubleClickEcho;
            Editing.DoubleClickStyle = defaults.DoubleClickStyle;
            Editing.IndicatorSize = defaults.IndicatorSize;
            Editing.RippleDurationMs = defaults.RippleDurationMs;
            Editing.RippleEasing = defaults.RippleEasing;
            Editing.EnableHoldFeedback = defaults.EnableHoldFeedback;
            Editing.EnableHoldBreathing = defaults.EnableHoldBreathing;
            Editing.EnableHoldInertia = defaults.EnableHoldInertia;
            Editing.SuppressHoldOnTextSelection = defaults.SuppressHoldOnTextSelection;
            SetEasingSelection();
            SaveSettings();
            RefreshPreview(true);
            UpdateModifiedLinks();
        }

        private void ColorsCardReset_Click(object sender, RoutedEventArgs e)
        {
            if (Editing == null) return;
            var defaults = new AppearanceSetting();
            foreach (var pair in defaults.MouseButtonSettings)
            {
                if (Editing.MouseButtonSettings.TryGetValue(pair.Key, out var target))
                {
                    target.IsEnabled = pair.Value.IsEnabled;
                    target.Color = pair.Value.Color;
                }
            }
            Editing.RipplePreset = "Classic";
            SetPresetSelection();
            SyncAllHexBoxes();
            SaveSettings();
            RefreshPreview(true);
            UpdateModifiedLinks();
        }

        private void ScrollCardReset_Click(object sender, RoutedEventArgs e)
        {
            if (Editing == null) return;
            var defaults = new AppearanceSetting();
            Editing.EnableScrollFeedback = defaults.EnableScrollFeedback;
            Editing.ScrollStyle = defaults.ScrollStyle;
            Editing.ScrollUpStartDistance = defaults.ScrollUpStartDistance;
            Editing.ScrollDownStartDistance = defaults.ScrollDownStartDistance;
            Editing.ScrollTravelDistance = defaults.ScrollTravelDistance;
            Editing.ScrollFeedbackColorMode = defaults.ScrollFeedbackColorMode;
            Editing.ScrollFeedbackColor = defaults.ScrollFeedbackColor;
            RefreshScrollColorModeOptions();
            OnPropertyChanged(nameof(ScrollFeedbackBrush));
            SaveSettings();
            RefreshPreview(true);
            UpdateModifiedLinks();
        }

        private void DotCardReset_Click(object sender, RoutedEventArgs e)
        {
            if (Editing == null) return;
            var defaults = new AppearanceSetting();
            Editing.EnableHoverDot = defaults.EnableHoverDot;
            Editing.AdaptiveHover = defaults.AdaptiveHover;
            Editing.HoverDotShape = defaults.HoverDotShape;
            Editing.HoverDotEffect = defaults.HoverDotEffect;
            Editing.HoverDotSize = defaults.HoverDotSize;
            Editing.HoverDotFill = defaults.HoverDotFill;
            SyncAllHexBoxes();
            SaveSettings();
            RefreshPreview(true);
            UpdateModifiedLinks();
        }

        private void SilenceMasterReset_Click(object sender, RoutedEventArgs e)
        {
            if (Setting == null) return;
            Setting.SilenceEnabled = new AppSetting().SilenceEnabled;
            SaveSettings();
            UpdateModifiedLinks();
        }

        private void FullscreenReset_Click(object sender, RoutedEventArgs e)
        {
            if (Setting == null) return;
            Setting.FullscreenHide = new AppSetting().FullscreenHide;
            SaveSettings();
            UpdateModifiedLinks();
        }

        private void BorderlessReset_Click(object sender, RoutedEventArgs e)
        {
            if (Setting == null) return;
            Setting.BorderlessFullscreenHide = new AppSetting().BorderlessFullscreenHide;
            SaveSettings();
            UpdateModifiedLinks();
        }

        private void ProcessSilenceReset_Click(object sender, RoutedEventArgs e) => ResetProcesses(false);

        private void ProcessWhitelistReset_Click(object sender, RoutedEventArgs e) => ResetProcesses(true);

        private void ResetProcesses(bool whitelist)
        {
            if (Setting == null) return;
            var list = whitelist ? Setting.SilentWhitelist : Setting.SilentProcesses;
            var previous = list.ToArray();
            list.Clear();
            if (!_runtime.SaveSettings())
            {
                list.AddRange(previous);
                return;
            }
            (whitelist ? WhitelistList : ProcessList).Clear();
            _runtime.ApplySettings();
            UpdateModifiedLinks();
        }

        private void GeneralPrefsReset_Click(object sender, RoutedEventArgs e)
        {
            if (Setting == null) return;
            var defaults = new AppSetting();
            Setting.UiThemeMode = defaults.UiThemeMode;
            Setting.AccentColor = defaults.AccentColor;
            Setting.CustomAccentColor = defaults.CustomAccentColor;
            Setting.FrameRate = defaults.FrameRate;
            Setting.EnableNotifications = defaults.EnableNotifications;
            App.ApplyUiThemeMode(Setting.UiThemeMode);
            App.ApplyAccentPreset(Setting.AccentColor, App.IsCurrentThemeLight, Setting.CustomAccentColor);
            SetUiThemeSelection();
            SetAccentSelection();
            OnPropertyChanged(nameof(Setting));
            SaveSettings();
            UpdateModifiedLinks();
        }

        private void ReplayOnboarding_Click(object sender, RoutedEventArgs e)
        {
            if (Setting == null) return;
            var window = new ClickShow.UI.OnboardingWindow(Setting, false)
            {
                Owner = this
            };
            if (window.ShowDialog() == true && window.ResultSetting != null)
            {
                var next = window.ResultSetting;
                next.Language = Setting.Language;
                next.OnboardingCompleted = true;
                try
                {
                    ReplaceSetting(next);
                    ShowInlineNotice(NoticeSeverity.Success, L("onboardingReplayDoneNotice"));
                }
                catch (Exception ex)
                {
                    ShowInlineNotice(NoticeSeverity.Error, L("saveError") + ex.Message);
                }
            }
        }

        private void SideButtonReset_Click(object sender, RoutedEventArgs e)
        {
            if (Setting == null) return;
            Setting.SideButton1Trigger = "";
            Setting.SideButton2Trigger = "";
            Setting.SideButtonSwapNative = false;
            Setting.SideButtonSwapOrder = false;
            Setting.SideButtonRules = new System.Collections.Generic.List<SideButtonRule>();
            RefreshSideButtonUi();
            SaveSettings();
            UpdateModifiedLinks();
        }

        /// <summary>
        /// Shows a quiet text-only "restore this card" action only while the card
        /// actually differs from defaults. No dots or badges are used.
        /// </summary>
        private void UpdateModifiedLinks()
        {
            if (RippleResetLink == null)
            {
                return;
            }
            var editing = Editing;
            var defaults = new AppearanceSetting();
            if (editing != null)
            {
                RippleResetLink.Visibility = Changed(
                    editing.EnableClickCircle != defaults.EnableClickCircle
                    || editing.DoubleClickEcho != defaults.DoubleClickEcho
                    || editing.DoubleClickStyle != defaults.DoubleClickStyle
                    || editing.IndicatorSize != defaults.IndicatorSize
                    || editing.RippleDurationMs != defaults.RippleDurationMs
                    || !string.Equals(editing.RippleEasing, defaults.RippleEasing, StringComparison.OrdinalIgnoreCase)
                    || editing.EnableHoldFeedback != defaults.EnableHoldFeedback
                    || editing.EnableHoldBreathing != defaults.EnableHoldBreathing
                    || editing.EnableHoldInertia != defaults.EnableHoldInertia
                    || editing.SuppressHoldOnTextSelection != defaults.SuppressHoldOnTextSelection);

                var colorsChanged = !string.Equals(editing.RipplePreset, defaults.RipplePreset, StringComparison.OrdinalIgnoreCase);
                foreach (var pair in defaults.MouseButtonSettings)
                {
                    if (!editing.MouseButtonSettings.TryGetValue(pair.Key, out var actual)
                        || actual.IsEnabled != pair.Value.IsEnabled
                        || !string.Equals(actual.Color, pair.Value.Color, StringComparison.OrdinalIgnoreCase))
                    {
                        colorsChanged = true;
                    }
                }
                ColorsResetLink.Visibility = Changed(colorsChanged);

                ScrollResetLink.Visibility = Changed(
                    editing.EnableScrollFeedback != defaults.EnableScrollFeedback
                    || editing.ScrollStyle != defaults.ScrollStyle
                    || editing.ScrollUpStartDistance != defaults.ScrollUpStartDistance
                    || editing.ScrollDownStartDistance != defaults.ScrollDownStartDistance
                    || editing.ScrollTravelDistance != defaults.ScrollTravelDistance
                    || !string.Equals(editing.ScrollFeedbackColorMode, defaults.ScrollFeedbackColorMode, StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(editing.ScrollFeedbackColor, defaults.ScrollFeedbackColor, StringComparison.OrdinalIgnoreCase));

                DotResetLink.Visibility = Changed(
                    editing.EnableHoverDot != defaults.EnableHoverDot
                    || editing.AdaptiveHover != defaults.AdaptiveHover
                    || editing.HoverDotShape != defaults.HoverDotShape
                    || editing.HoverDotEffect != defaults.HoverDotEffect
                    || editing.HoverDotSize != defaults.HoverDotSize
                    || !string.Equals(editing.HoverDotFill, defaults.HoverDotFill, StringComparison.OrdinalIgnoreCase));
            }

            var setting = Setting;
            if (setting != null)
            {
                if (SilenceMasterResetLink != null)
                {
                    SilenceMasterResetLink.Visibility = Changed(setting.SilenceEnabled != true);
                    FullscreenResetLink.Visibility = Changed(setting.FullscreenHide != true);
                    BorderlessResetLink.Visibility = Changed(setting.BorderlessFullscreenHide != true);
                    ProcessSilenceResetLink.Visibility = Changed(setting.SilentProcesses != null && setting.SilentProcesses.Count > 0);
                    ProcessWhitelistResetLink.Visibility = Changed(setting.SilentWhitelist != null && setting.SilentWhitelist.Count > 0);
                    GeneralPrefsResetLink.Visibility = Changed(
                        setting.UiThemeMode != UiThemeMode.System
                        || !string.Equals(setting.AccentColor, AccentPalette.DefaultKey, StringComparison.OrdinalIgnoreCase)
                        || !string.Equals(setting.CustomAccentColor, "#FF3B82F6", StringComparison.OrdinalIgnoreCase)
                        || setting.FrameRate != 0
                        || !setting.EnableNotifications);
                    if (SideButtonResetLink != null)
                    {
                        SideButtonResetLink.Visibility = Changed(
                            !string.IsNullOrEmpty(setting.SideButton1Trigger)
                            || !string.IsNullOrEmpty(setting.SideButton2Trigger)
                            || setting.SideButtonSwapNative
                            || setting.SideButtonSwapOrder
                            || (setting.SideButtonRules != null && setting.SideButtonRules.Count > 0));
                    }
                }
            }
        }

        private static Visibility Changed(bool modified) => modified ? Visibility.Visible : Visibility.Collapsed;
    }
}
