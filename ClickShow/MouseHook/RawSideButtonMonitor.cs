using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Interop;
using ClickShow.Utility;

namespace ClickShow.MouseHook
{
    /// <summary>
    /// Watches Raw Input from mouse keyboard collections. Many gaming mice expose
    /// remapped side buttons as keyboard chords from a sibling HID collection;
    /// the low-level mouse hook never sees those. Matching is restricted to the
    /// mouse's keyboard collection. For pointer location a real keyboard only
    /// reports the Ctrl side or an interruption, never the other key's identity.
    /// </summary>
    internal sealed class RawSideButtonMonitor : IDisposable
    {
        private const int WM_INPUT = 0x00FF;
        private const int WM_INPUT_DEVICE_CHANGE = 0x00FE;
        private const uint RID_INPUT = 0x10000003;
        private const uint RID_HEADER = 0x10000005;
        private const uint RIDI_DEVICENAME = 0x20000007;
        private const uint RIDEV_REMOVE = 0x00000001;
        private const uint RIDEV_INPUTSINK = 0x00000100;
        private const uint RIDEV_DEVNOTIFY = 0x00002000;
        private const uint RI_KEY_BREAK = 0x01;
        private const uint RI_KEY_E0 = 0x02;
        private const uint RI_KEY_E1 = 0x04;

        private static readonly Regex VidPidRegex = new(
            @"VID_[0-9A-F]{4}&PID_[0-9A-F]{4}",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly Regex MiRegex = new(
            @"&MI_([0-9A-F]{2})",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        [StructLayout(LayoutKind.Sequential)]
        private struct RAWINPUTDEVICELIST
        {
            public IntPtr hDevice;
            public uint dwType;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RAWINPUTHEADER
        {
            public uint dwType;
            public uint dwSize;
            public IntPtr hDevice;
            public IntPtr wParam;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RAWKEYBOARD
        {
            public ushort MakeCode;
            public ushort Flags;
            public ushort Reserved;
            public ushort VKey;
            public uint Message;
            public uint ExtraInformation;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RAWINPUTDEVICE
        {
            public ushort usUsagePage;
            public ushort usUsage;
            public uint dwFlags;
            public IntPtr hwndTarget;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        private sealed class DeviceState
        {
            public readonly HashSet<int> Keys = new();
            public bool ActiveX1;
            public bool ActiveX2;
            public MouseButtons? LatchedTarget;
            public bool SuppressUntilRelease;
            public bool HadMatch;
            public bool UnknownReported;
            public string UnmatchedSpec = "";
            public string UnmatchedProcess = "";
        }

        private readonly HwndSource _source;
        private readonly IntPtr _hwnd;
        private readonly HwndSourceHook _hook;
        private readonly Dictionary<IntPtr, bool> _mouseKeyboards = new();
        private readonly Dictionary<IntPtr, DeviceState> _states = new();
        private readonly Dictionary<string, List<(int Side, string Trigger)>> _contextRules =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly string _ownProcessName = Process.GetCurrentProcess().ProcessName + ".exe";
        private string _trigger1 = "";
        private string _trigger2 = "";
        private bool _swapOrder;
        private int _captureButton;
        private int _down1;
        private int _down2;
        private bool _enabled;
        private volatile bool _registered;
        internal bool Registered => _registered;
        private bool _disposed;

        public event Action<MouseButtons, bool, int, int> ButtonEvent;
        public event Action<int, string> Captured;
        public event Action<string, string> UnknownChord;
        internal Action<Keys, bool, IntPtr> ControlInput { get; set; }

        public RawSideButtonMonitor()
        {
            _hook = WndProc;
            var parameters = new HwndSourceParameters("ClickShowRawSideButtons")
            {
                Width = 0,
                Height = 0,
                WindowStyle = 0,
                ExtendedWindowStyle = 0
            };
            _source = new HwndSource(parameters);
            _hwnd = _source.Handle;
            _source.AddHook(_hook);
        }

        internal void SetEnabled(bool enabled)
        {
            _enabled = enabled;
            RefreshRegistration();
        }

        private void RefreshRegistration()
        {
            bool wanted = !_disposed && (_enabled || IsCapturing);
            if (wanted == _registered) return;
            if (!wanted)
            {
                ReleaseAllActive();
                _states.Clear();
                _mouseKeyboards.Clear();
            }

            var devices = new[]
            {
                new RAWINPUTDEVICE
                {
                    usUsagePage = 0x01,
                    usUsage = 0x06,
                    dwFlags = wanted ? RIDEV_INPUTSINK | RIDEV_DEVNOTIFY : RIDEV_REMOVE,
                    hwndTarget = wanted ? _hwnd : IntPtr.Zero
                }
            };
            if (!RegisterRawInputDevices(devices, (uint)devices.Length, (uint)Marshal.SizeOf<RAWINPUTDEVICE>()))
            {
                AppLog.Warn(wanted ? LogEvent.RawInputRegister : LogEvent.RawInputUnregister,
                    win32: Marshal.GetLastWin32Error());
                return;
            }
            _registered = wanted;
            AppLog.Info(new(wanted ? LogEvent.RawInputEnabled : LogEvent.RawInputDisabled));
            if (wanted) RefreshDevices();
        }

        public bool IsDown(MouseButtons button) => button switch
        {
            MouseButtons.XButton1 => Volatile.Read(ref _down1) > 0,
            MouseButtons.XButton2 => Volatile.Read(ref _down2) > 0,
            _ => false
        };

        public bool IsCapturing => _captureButton != 0;

        public void Configure(
            string trigger1,
            string trigger2,
            IEnumerable<(int Side, string Process, string Trigger)> rules = null,
            bool swapOrder = false)
        {
            ReleaseAllActive();
            trigger1 = (trigger1 ?? "").Trim();
            trigger2 = (trigger2 ?? "").Trim();
            _trigger1 = SideButtonTrigger.TryParse(trigger1, out _) ? trigger1 : "";
            _trigger2 = SideButtonTrigger.TryParse(trigger2, out _) ? trigger2 : "";
            _swapOrder = swapOrder;
            _contextRules.Clear();
            if (rules != null)
            {
                foreach (var rule in rules)
                {
                    var process = (rule.Process ?? "").Trim();
                    if (rule.Side is not (1 or 2)
                        || process.Length == 0
                        || !SideButtonTrigger.TryParse(rule.Trigger, out _))
                    {
                        continue;
                    }
                    if (!_contextRules.TryGetValue(process, out var list))
                    {
                        list = new List<(int Side, string Trigger)>();
                        _contextRules[process] = list;
                    }
                    list.Add((rule.Side, rule.Trigger));
                }
            }
        }

        internal static MouseButtons MapNativeButton(MouseButtons physical, bool swap) =>
            swap
                ? physical == MouseButtons.XButton1
                    ? MouseButtons.XButton2
                    : physical == MouseButtons.XButton2
                        ? MouseButtons.XButton1
                        : physical
                : physical;

        public void BeginCapture(int button)
        {
            ReleaseAllActive();
            _captureButton = button is 1 or 2 ? button : 0;
            _states.Clear();
            RefreshRegistration();
        }

        public void CancelCapture()
        {
            _captureButton = 0;
            RefreshRegistration();
        }

        /// <summary>
        /// Completes capture for a button delivered by the low-level mouse hook.
        /// Native X1/X2 never come through the keyboard raw-input collection.
        /// </summary>
        public void CaptureNative(MouseButtons physical)
        {
            if (_captureButton == 0
                || physical is not (MouseButtons.XButton1 or MouseButtons.XButton2))
            {
                return;
            }
            var capture = _captureButton;
            CancelCapture();
            Captured?.Invoke(
                capture,
                physical == MouseButtons.XButton1 ? "X1" : "X2");
        }

        private void RefreshDevices()
        {
            _mouseKeyboards.Clear();
            uint count = 0;
            uint size = (uint)Marshal.SizeOf<RAWINPUTDEVICELIST>();
            GetRawInputDeviceList(IntPtr.Zero, ref count, size);
            if (count == 0 || count > 4096)
            {
                return;
            }

            var list = new RAWINPUTDEVICELIST[count];
            if (GetRawInputDeviceList(list, ref count, size) == uint.MaxValue)
            {
                return;
            }

            var mousePaths = new List<string>();
            var keyboards = new List<(IntPtr Handle, string Path)>();
            for (var i = 0; i < count; i++)
            {
                var entry = list[i];
                var path = DevicePath(entry.hDevice);
                if (string.IsNullOrEmpty(path))
                {
                    continue;
                }
                var id = ParseHardwareId(path);
                if (id.HardwareId.Length == 0)
                {
                    continue;
                }
                if (entry.dwType == 0)
                {
                    mousePaths.Add(path);
                }
                else if (entry.dwType == 1)
                {
                    keyboards.Add((entry.hDevice, path));
                }
            }

            foreach (var keyboard in keyboards)
            {
                _mouseKeyboards[keyboard.Handle] = IsMouseKeyboardCollection(keyboard.Path, mousePaths);
            }
        }

        internal static bool IsMouseKeyboardCollection(string keyboardPath, IEnumerable<string> mousePaths)
        {
            var keyboard = ParseHardwareId(keyboardPath);
            if (keyboard.HardwareId.Length == 0 || keyboard.Mi < 0)
            {
                return false;
            }
            return mousePaths.Any(path =>
            {
                var mouse = ParseHardwareId(path);
                return string.Equals(mouse.HardwareId, keyboard.HardwareId, StringComparison.OrdinalIgnoreCase)
                    && mouse.Mi >= 0 && keyboard.Mi > mouse.Mi;
            });
        }

        internal static (string HardwareId, int Mi) ParseHardwareId(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return ("", -1);
            }
            var upper = path.ToUpperInvariant();
            var idMatch = VidPidRegex.Match(upper);
            if (!idMatch.Success)
            {
                return ("", -1);
            }
            var miMatch = MiRegex.Match(upper);
            var mi = -1;
            if (miMatch.Success
                && int.TryParse(miMatch.Groups[1].Value, System.Globalization.NumberStyles.HexNumber,
                    System.Globalization.CultureInfo.InvariantCulture, out var parsed))
            {
                mi = parsed;
            }
            return (idMatch.Value, mi);
        }

        private string DevicePath(IntPtr device)
        {
            uint size = 0;
            GetRawInputDeviceInfo(device, RIDI_DEVICENAME, IntPtr.Zero, ref size);
            if (size == 0)
            {
                return "";
            }
            var buffer = Marshal.AllocHGlobal((int)(size * sizeof(char)));
            try
            {
                var result = GetRawInputDeviceInfo(device, RIDI_DEVICENAME, buffer, ref size);
                return result == uint.MaxValue ? "" : Marshal.PtrToStringUni(buffer) ?? "";
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        private bool IsMouseKeyboard(IntPtr device)
        {
            if (!_mouseKeyboards.TryGetValue(device, out var result))
            {
                RefreshDevices();
                _mouseKeyboards.TryGetValue(device, out result);
                // Built-in keyboards without a USB ID shouldn't force a device scan on every key.
                _mouseKeyboards[device] = result;
            }
            return result;
        }

        // Only Ctrl needs an identity. All other keys merely interrupt a pending double tap.
        internal static Keys ControlKey(Keys key, ushort flags) => (flags & RI_KEY_E1) != 0 ? Keys.None : key switch
        {
            Keys.ControlKey => (flags & RI_KEY_E0) == 0 ? Keys.LControlKey : Keys.RControlKey,
            Keys.LControlKey or Keys.RControlKey => key,
            _ => Keys.None
        };

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (_disposed || (!_enabled && !IsCapturing)) return IntPtr.Zero;
            if (msg == WM_INPUT_DEVICE_CHANGE)
            {
                ControlInput?.Invoke(Keys.None, false, IntPtr.Zero);
                RefreshDevices();
                handled = true;
                return IntPtr.Zero;
            }
            if (msg != WM_INPUT)
            {
                return IntPtr.Zero;
            }

            handled = true;
            // Filter by source before asking Windows for any keys from a regular keyboard.
            var headerSize = (uint)Marshal.SizeOf<RAWINPUTHEADER>();
            uint size = headerSize;
            if (GetRawInputData(lParam, RID_HEADER, out var header, ref size, headerSize) != headerSize
                || header.dwType != 1 || header.dwSize < headerSize + Marshal.SizeOf<RAWKEYBOARD>()
                || header.dwSize > int.MaxValue) return IntPtr.Zero;
            bool mouse = IsMouseKeyboard(header.hDevice);
            if (!mouse && (ControlInput == null || IsCapturing)) return IntPtr.Zero;

            var buffer = Marshal.AllocHGlobal((int)header.dwSize);
            try
            {
                size = header.dwSize;
                if (GetRawInputData(lParam, RID_INPUT, buffer, ref size, headerSize) != header.dwSize) return IntPtr.Zero;
                var keyboard = Marshal.PtrToStructure<RAWKEYBOARD>(IntPtr.Add(buffer, (int)headerSize));
                bool down = (keyboard.Flags & RI_KEY_BREAK) == 0;
                ControlInput?.Invoke(mouse ? Keys.None : ControlKey((Keys)keyboard.VKey, keyboard.Flags), down, header.hDevice);
                if (!mouse) return IntPtr.Zero;
                var vk = SideButtonTrigger.NormalizeKey(keyboard.VKey);
                if (vk <= 0 || vk > 0xFE)
                {
                    return IntPtr.Zero;
                }
                if (!down)
                {
                    OnKeyUp(header.hDevice, vk);
                }
                else
                {
                    OnKeyDown(header.hDevice, vk);
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
            return IntPtr.Zero;
        }

        private DeviceState StateFor(IntPtr device)
        {
            if (!_states.TryGetValue(device, out var state))
            {
                state = new DeviceState();
                _states[device] = state;
            }
            return state;
        }

        private void OnKeyDown(IntPtr device, int vk)
        {
            var state = StateFor(device);
            if (state.LatchedTarget != null)
            {
                return;
            }
            if (!state.Keys.Add(vk))
            {
                return;
            }
            if (state.SuppressUntilRelease)
            {
                return;
            }
            if (_captureButton != 0)
            {
                if (state.Keys.Any(key => !SideButtonTrigger.IsModifier(key))
                    && SideButtonTrigger.TryFromKeys(state.Keys, out var spec))
                {
                    var button = _captureButton;
                    state.SuppressUntilRelease = true;
                    CancelCapture();
                    Captured?.Invoke(button, spec);
                }
                return;
            }
            ResolveActive(device, state);
        }

        private void OnKeyUp(IntPtr device, int vk)
        {
            if (!_states.TryGetValue(device, out var state))
            {
                return;
            }
            state.Keys.Remove(vk);
            if (state.Keys.Count == 0)
            {
                ReportUnmatched(state);
                ReleaseActive(state);
                _states.Remove(device);
                return;
            }
            if (!state.SuppressUntilRelease && state.LatchedTarget == null)
            {
                ResolveActive(device, state);
            }
        }

        private void ResolveActive(IntPtr device, DeviceState state)
        {
            if (state.LatchedTarget != null)
            {
                SetActive(state, MouseButtons.XButton1, state.LatchedTarget == MouseButtons.XButton1);
                SetActive(state, MouseButtons.XButton2, state.LatchedTarget == MouseButtons.XButton2);
                return;
            }
            var process = ForegroundProcessName();
            MouseButtons? target = null;
            if (_contextRules.TryGetValue(process, out var rules))
            {
                target = SideButtonTrigger.ResolveContext(rules.Select(rule => (rule.Side, rule.Trigger)), state.Keys);
            }
            target ??= SideButtonTrigger.Resolve(_trigger1, _trigger2, state.Keys, _swapOrder);
            if (target != null)
            {
                state.HadMatch = true;
                state.LatchedTarget = target;
                state.UnmatchedSpec = "";
                state.UnmatchedProcess = "";
            }
            SetActive(state, MouseButtons.XButton1, target == MouseButtons.XButton1);
            SetActive(state, MouseButtons.XButton2, target == MouseButtons.XButton2);
            if (target == null
                && !state.HadMatch
                && !state.UnknownReported
                && !string.Equals(process, _ownProcessName, StringComparison.OrdinalIgnoreCase)
                && state.Keys.Any(key => !SideButtonTrigger.IsModifier(key))
                && SideButtonTrigger.TryFromKeys(state.Keys, out var spec))
            {
                state.UnmatchedSpec = spec;
                state.UnmatchedProcess = process;
            }
        }

        private void ReportUnmatched(DeviceState state)
        {
            if (state.SuppressUntilRelease
                || state.HadMatch
                || state.UnknownReported
                || state.UnmatchedSpec.Length == 0
                || state.UnmatchedProcess.Length == 0)
            {
                return;
            }
            state.UnknownReported = true;
            UnknownChord?.Invoke(state.UnmatchedSpec, state.UnmatchedProcess);
        }

        private void SetActive(DeviceState state, MouseButtons button, bool down)
        {
            if (button == MouseButtons.XButton1)
            {
                if (state.ActiveX1 == down) return;
                state.ActiveX1 = down;
                if (down) Interlocked.Increment(ref _down1);
                else Interlocked.Decrement(ref _down1);
            }
            else
            {
                if (state.ActiveX2 == down) return;
                state.ActiveX2 = down;
                if (down) Interlocked.Increment(ref _down2);
                else Interlocked.Decrement(ref _down2);
            }
            GetCursorPos(out var point);
            ButtonEvent?.Invoke(button, down, point.X, point.Y);
        }

        private void ReleaseActive(DeviceState state)
        {
            SetActive(state, MouseButtons.XButton1, false);
            SetActive(state, MouseButtons.XButton2, false);
        }

        private void ReleaseAllActive()
        {
            foreach (var state in _states.Values)
            {
                ReleaseActive(state);
            }
        }

        private static string ForegroundProcessName()
        {
            try
            {
                var window = GetForegroundWindow();
                if (window == IntPtr.Zero)
                {
                    return "";
                }
                GetWindowThreadProcessId(window, out var pid);
                if (pid == 0)
                {
                    return "";
                }
                using var process = Process.GetProcessById((int)pid);
                return process.ProcessName + ".exe";
            }
            catch
            {
                return "";
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            CancelCapture();
            _source.RemoveHook(_hook);
            _source.Dispose();
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetRawInputDeviceList(
            [Out] RAWINPUTDEVICELIST[] pRawInputDeviceList, ref uint puiNumDevices, uint cbSize);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetRawInputDeviceList(IntPtr pRawInputDeviceList, ref uint puiNumDevices, uint cbSize);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern uint GetRawInputDeviceInfo(IntPtr hDevice, uint uiCommand, IntPtr pData, ref uint pcbSize);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterRawInputDevices(
            [In] RAWINPUTDEVICE[] pRawInputDevices, uint uiNumDevices, uint cbSize);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetRawInputData(
            IntPtr hRawInput, uint uiCommand, out RAWINPUTHEADER header, ref uint pcbSize, uint cbSizeHeader);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetRawInputData(
            IntPtr hRawInput, uint uiCommand, IntPtr pData, ref uint pcbSize, uint cbSizeHeader);

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
    }
}
