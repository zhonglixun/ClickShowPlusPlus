using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ClickShow.MouseHook;
using ClickShow.Settings;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class SideButtonTriggerTests
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct InputRegistration
        {
            public ushort Page, Usage;
            public uint Flags;
            public IntPtr Window;
        }

        [DllImport("user32.dll")]
        private static extern uint GetRegisteredRawInputDevices(
            [Out] InputRegistration[] devices, ref uint count, uint entrySize);

        private static bool KeyboardRegistered()
        {
            var devices = new InputRegistration[16];
            uint count = (uint)devices.Length;
            uint copied = GetRegisteredRawInputDevices(devices, ref count, (uint)Marshal.SizeOf<InputRegistration>());
            Assert.NotEqual(uint.MaxValue, copied);
            return Array.Exists(devices, d => d.Page == 1 && d.Usage == 6);
        }

        [Fact]
        public void KeyboardRegistrationStopsWhenIdleAndCaptureTemporarilyRestoresIt()
        {
            using var owner = new MessageThread("Raw input registration test");
            // Check the OS registration in this test process, without pumping any keystrokes.
            owner.Invoke(() =>
            {
                Assert.False(KeyboardRegistered());
                using var monitor = new RawSideButtonMonitor();
                Assert.False(KeyboardRegistered());
                monitor.SetEnabled(true);
                Assert.True(KeyboardRegistered());
                monitor.SetEnabled(false);
                Assert.False(KeyboardRegistered());
                monitor.BeginCapture(1);
                Assert.True(KeyboardRegistered());
                monitor.CaptureNative(MouseButtons.XButton1);
                Assert.False(KeyboardRegistered());
                monitor.BeginCapture(2);
                monitor.CancelCapture();
                Assert.False(KeyboardRegistered());
                monitor.SetEnabled(true);
                monitor.BeginCapture(2);
                monitor.CancelCapture();
                Assert.True(KeyboardRegistered());
                monitor.Dispose();
                Assert.False(KeyboardRegistered());
            });
        }

        [Fact]
        public void AutoMapping_CoversCommonBackAndForwardRemaps()
        {
            Assert.Equal(MouseButtons.XButton1, SideButtonTrigger.MatchAuto(new[] { 0x12, 0x25 }));
            Assert.Equal(MouseButtons.XButton2, SideButtonTrigger.MatchAuto(new[] { 0x12, 0x27 }));
            Assert.Equal(MouseButtons.XButton1, SideButtonTrigger.MatchAuto(new[] { 0xA6 }));
            Assert.Equal(MouseButtons.XButton2, SideButtonTrigger.MatchAuto(new[] { 0xA7 }));
            Assert.Equal(MouseButtons.XButton1, SideButtonTrigger.MatchAuto(new[] { 0xA4, 0x25 }));
            Assert.Null(SideButtonTrigger.MatchAuto(new[] { 0x25 }));
            Assert.Null(SideButtonTrigger.MatchAuto(new[] { 0x11, 0x12, 0x25 }));
        }

        [Fact]
        public void CustomRecording_OverridesOnlyItsOwnSideButton()
        {
            const string ctrlK = "11+4B";
            Assert.Equal(MouseButtons.XButton1, SideButtonTrigger.Resolve(ctrlK, "", new[] { 0x11, 0x4B }));
            Assert.Equal(MouseButtons.XButton2, SideButtonTrigger.Resolve("", ctrlK, new[] { 0x11, 0x4B }));
            Assert.Null(SideButtonTrigger.Resolve(ctrlK, "", new[] { 0x12, 0x25 }));
            Assert.Equal(MouseButtons.XButton2, SideButtonTrigger.Resolve(ctrlK, "", new[] { 0x12, 0x27 }));
        }

        [Fact]
        public void Spec_RoundTripsAndFormatsForDisplay()
        {
            Assert.True(SideButtonTrigger.TryFromKeys(new[] { 0x4B, 0x11, 0x4B }, out var spec));
            Assert.Equal("11+4B", spec);
            Assert.True(SideButtonTrigger.TryFromKeys(new[] { 0xA2, 0x4B }, out var normalized));
            Assert.Equal("11+4B", normalized);
            Assert.True(SideButtonTrigger.TryParse(spec, out var keys));
            Assert.Equal(new[] { 0x11, 0x4B }, keys);
            Assert.Equal("Ctrl + K", SideButtonTrigger.FormatDisplay(spec));
            Assert.Equal("Alt + ←", SideButtonTrigger.FormatDisplay("12+25"));
            Assert.Equal("X1", SideButtonTrigger.FormatDisplay("x1"));
            Assert.Equal("X2", SideButtonTrigger.FormatDisplay("X2"));
            Assert.True(SideButtonTrigger.IsValidStored(""));
            Assert.True(SideButtonTrigger.IsValidStored("X1"));
            Assert.True(SideButtonTrigger.IsValidStored("X2"));
            Assert.False(SideButtonTrigger.IsValidStored("X3"));
            Assert.False(SideButtonTrigger.IsValidStored("not-a-key"));
            Assert.False(SideButtonTrigger.TryFromKeys(new[] { 0x11, 0x12 }, out _));
        }

        [Fact]
        public void ContextRules_TakePriorityForMatchingForegroundApp()
        {
            var rules = new[]
            {
                (Side: 2, Trigger: "12+25"),
                (Side: 1, Trigger: "11+4B")
            };
            Assert.Equal(MouseButtons.XButton2, SideButtonTrigger.ResolveContext(rules, new[] { 0x12, 0x25 }));
            Assert.Equal(MouseButtons.XButton1, SideButtonTrigger.ResolveContext(rules, new[] { 0x11, 0x4B }));
            Assert.Null(SideButtonTrigger.ResolveContext(rules, new[] { 0x12, 0x27 }));
        }

        [Fact]
        public void AutoOrderSwap_FlipsBackAndForwardWithoutChangingRecordedTriggers()
        {
            Assert.Equal(MouseButtons.XButton2,
                SideButtonTrigger.Resolve("", "", new[] { 0x12, 0x25 }, swapAuto: true));
            Assert.Equal(MouseButtons.XButton1,
                SideButtonTrigger.Resolve("", "", new[] { 0x12, 0x27 }, swapAuto: true));
            Assert.Equal(MouseButtons.XButton1,
                SideButtonTrigger.Resolve("11+4B", "", new[] { 0x11, 0x4B }, swapAuto: true));
        }

        [Theory]
        [InlineData("", "")]
        [InlineData("X1", "X2")]
        [InlineData("X1", "")]
        [InlineData("11+4B", "")]
        [InlineData("11+4B", "X2")]
        [InlineData("11+4B", "11+51")]
        public void SwapSurvivesReloadAndMovesTriggersNotColours(string first, string second)
        {
            var setting = new AppSetting { SideButton1Trigger = first, SideButton2Trigger = second };
            setting.Light.MouseButtonSettings[MouseButtons.XButton1].Color = "#FF123456";
            setting.Dark.MouseButtonSettings[MouseButtons.XButton2].IsEnabled = false;
            setting.SideButtonRules.Add(new SideButtonRule { Side = 1, Process = "game.exe", Trigger = "11+50" });
            setting.SwapSideButtons();
            var loaded = SettingsJson.Parse(MyJsonConverter.Serialize(setting));
            Assert.True(loaded.SideButtonsSwapped);
            Assert.Equal((second, first), (loaded.SideButton1Trigger, loaded.SideButton2Trigger));
            Assert.Equal("#FF123456", loaded.Light.MouseButtonSettings[MouseButtons.XButton1].Color);
            Assert.False(loaded.Dark.MouseButtonSettings[MouseButtons.XButton2].IsEnabled);
            Assert.Equal(1, Assert.Single(loaded.SideButtonRules).Side);
            loaded.SwapSideButtons();
            Assert.False(loaded.SideButtonsSwapped);
            Assert.Equal((first, second), (loaded.SideButton1Trigger, loaded.SideButton2Trigger));
        }

        [Fact]
        public void SwappedAutoMappingChecksTheDestinationForAnExplicitRecording()
        {
            var setting = new AppSetting { SideButton1Trigger = "11+4B" };
            setting.SwapSideButtons();
            MouseButtons? Resolve(params int[] keys) => SideButtonTrigger.Resolve(
                setting.SideButton1Trigger, setting.SideButton2Trigger, keys, setting.SideButtonsSwapped);
            Assert.Equal(MouseButtons.XButton2, Resolve(0x11, 0x4B));
            Assert.Equal(MouseButtons.XButton1, Resolve(0x12, 0x27));
            Assert.Null(Resolve(0x12, 0x25));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void SameSideButtonSignalChangesRippleColorExactlyOncePerSwap(bool glow)
        {
            const int green = unchecked((int)0xFFB9FBC0), purple = unchecked((int)0xFFCDB4DB);
            var setting = new AppSetting { EnableGlow = glow };
            setting.Light.MouseButtonSettings[MouseButtons.XButton1].Color = "#FFB9FBC0";
            setting.Light.MouseButtonSettings[MouseButtons.XButton2].Color = "#FFCDB4DB";
            using var runtime = new ClickShowRuntime();

            void Check(int backColor, int forwardColor)
            {
                runtime.ReplaceSetting(SettingsJson.Parse(MyJsonConverter.Serialize(setting)));
                runtime.ApplySettings();
                var style = new EffectStyle(runtime.Setting.Light, runtime.Setting.EnableGlow);
                // Hold the device signals fixed. Never derive them from the swapped diagram.
                foreach (var (source, arrow, browser, expected) in new[]
                {
                    (MouseButtons.XButton1, 0x25, 0xA6, backColor),
                    (MouseButtons.XButton2, 0x27, 0xA7, forwardColor)
                })
                {
                    var slot = runtime.MapNativeButton(source);
                    Assert.Equal(slot, SideButtonTrigger.Resolve("", "", new[] { 0x12, arrow }, runtime.Setting.SideButtonsSwapped));
                    Assert.Equal(slot, SideButtonTrigger.Resolve("", "", new[] { browser }, runtime.Setting.SideButtonsSwapped));
                    Assert.Equal(source, runtime.PhysicalButtonForHold(slot));
                    Assert.True(style.TryColor(slot, out var color));
                    Assert.Equal(expected, color);
                }
            }

            Check(green, purple);
            setting.SwapSideButtons();
            Check(purple, green);
            setting.SwapSideButtons();
            Check(green, purple);
        }

        [Theory]
        [InlineData(MouseButtons.XButton1, MouseButtons.XButton2)]
        [InlineData(MouseButtons.XButton2, MouseButtons.XButton1)]
        public void NativeHoldUsesOriginalPhysicalButtonUntilRelease(MouseButtons physical, MouseButtons logical)
        {
            using var runtime = new ClickShowRuntime();
            // Older profiles could contain an opposite recording with both flags unset.
            runtime.ReplaceSetting(new AppSetting { SideButton1Trigger = "X2" });
            runtime.ApplySettings();
            Assert.Equal(logical, runtime.MapNativeButton(physical));
            Assert.Equal(physical, runtime.PhysicalButtonForHold(logical));
            runtime.ApplyNativeSideButton(physical, default, true);
            runtime.ReplaceSetting(new AppSetting());
            runtime.ApplySettings();
            Assert.Equal(physical, runtime.PhysicalButtonForHold(logical));
            runtime.ApplyNativeSideButton(physical, default, false);
            Assert.Equal(logical, runtime.PhysicalButtonForHold(logical));
        }

        [Fact]
        public void NativeSwap_MapsPhysicalSideButtonsToSelectedLogicalSides()
        {
            Assert.Equal(MouseButtons.XButton1,
                RawSideButtonMonitor.MapNativeButton(MouseButtons.XButton1, false));
            Assert.Equal(MouseButtons.XButton2,
                RawSideButtonMonitor.MapNativeButton(MouseButtons.XButton2, false));
            Assert.Equal(MouseButtons.XButton2,
                RawSideButtonMonitor.MapNativeButton(MouseButtons.XButton1, true));
            Assert.Equal(MouseButtons.XButton1,
                RawSideButtonMonitor.MapNativeButton(MouseButtons.XButton2, true));
            Assert.Equal(MouseButtons.Left,
                RawSideButtonMonitor.MapNativeButton(MouseButtons.Left, true));
        }

        [Fact]
        public void MouseKeyboardCollection_IsDistinguishedFromKeyboardWithTouchpad()
        {
            const string mouse =
                @"\\?\HID#VID_3837&PID_100C&MI_00#7&6F0DE20&0&0000#{378DE44C-56EF-11D1-BC8C-00A0C91405DD}";
            const string mouseKeyboard =
                @"\\?\HID#VID_3837&PID_100C&MI_01&COL01#7&1A20FA5E&0&0000#{884B96C3-56EF-11D1-BC8C-00A0C91405DD}";
            const string appleMouse =
                @"\\?\HID#VID_05AC&PID_024F&MI_01&COL04#8&36C67BE3&0&0003#{378DE44C-56EF-11D1-BC8C-00A0C91405DD}";
            const string appleKeyboard =
                @"\\?\HID#VID_05AC&PID_024F&MI_00#8&1F02EF9E&0&0000#{884B96C3-56EF-11D1-BC8C-00A0C91405DD}";

            Assert.True(RawSideButtonMonitor.IsMouseKeyboardCollection(mouseKeyboard, new[] { mouse }));
            Assert.False(RawSideButtonMonitor.IsMouseKeyboardCollection(appleKeyboard, new[] { appleMouse }));
        }

        [Fact]
        public void Settings_AcceptOnlyValidSideButtonTriggers()
        {
            var setting = new AppSetting();
            Assert.Equal("", setting.SideButton1Trigger);
            Assert.Equal("", setting.SideButton2Trigger);
            SettingsStore.Validate(setting);

            setting.SideButton1Trigger = "12+25";
            SettingsStore.Validate(setting);

            setting.SideButton2Trigger = "not-a-trigger";
            Assert.Throws<System.IO.InvalidDataException>(() => SettingsStore.Validate(setting));
        }

        [Fact]
        public void Settings_ValidateAndRoundTripSideButtonRulesAndNativeSwap()
        {
            var directory = TestPaths.TempDirectory(nameof(Settings_ValidateAndRoundTripSideButtonRulesAndNativeSwap));
            try
            {
                var path = System.IO.Path.Combine(directory, "setting.json");
                var setting = new AppSetting
                {
                    SideButtonSwapNative = true,
                    SideButtonSwapOrder = true,
                    SideButtonRules = new System.Collections.Generic.List<SideButtonRule>
                    {
                        new SideButtonRule { Side = 2, Process = "game.exe", Trigger = "11+4B" }
                    }
                };

                SettingsStore.SaveToPath(setting, path);
                var loaded = SettingsStore.LoadFromPath(path, null, out var notice);

                Assert.Null(notice);
                Assert.True(loaded.SideButtonSwapNative);
                Assert.True(loaded.SideButtonSwapOrder);
                Assert.Single(loaded.SideButtonRules);
                Assert.Equal(2, loaded.SideButtonRules[0].Side);
                Assert.Equal("game.exe", loaded.SideButtonRules[0].Process);
                Assert.Equal("11+4B", loaded.SideButtonRules[0].Trigger);

                setting.SideButton1Trigger = "X2";
                SettingsStore.SaveToPath(setting, path);
                loaded = SettingsStore.LoadFromPath(path, null, out notice);
                Assert.Equal("X2", loaded.SideButton1Trigger);
                Assert.True(loaded.SideButtonSwapNative);

                setting.SideButtonRules[0].Side = 3;
                Assert.Throws<System.IO.InvalidDataException>(() => SettingsStore.Validate(setting));
                setting.SideButtonRules[0].Side = 1;
                setting.SideButtonRules[0].Process = @"..\bad.exe";
                Assert.Throws<System.IO.InvalidDataException>(() => SettingsStore.Validate(setting));
                setting.SideButtonRules[0].Process = "game.exe";
                setting.SideButtonRules[0].Trigger = "not-a-trigger";
                Assert.Throws<System.IO.InvalidDataException>(() => SettingsStore.Validate(setting));
            }
            finally
            {
                System.IO.Directory.Delete(directory, recursive: true);
            }
        }
    }
}
