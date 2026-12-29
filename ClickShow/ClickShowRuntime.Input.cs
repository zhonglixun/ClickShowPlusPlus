using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using ClickShow.Settings;
using ClickShow.Utility;

namespace ClickShow
{
    public sealed partial class ClickShowRuntime
    {
        public sealed class SideButtonCapturedEventArgs : EventArgs
        {
            public SideButtonCapturedEventArgs(int index, string trigger)
            {
                Index = index;
                Trigger = trigger;
            }

            public int Index { get; }
            public string Trigger { get; }
        }

        public sealed class UnknownSideButtonChord
        {
            public UnknownSideButtonChord(string trigger, string process)
            {
                Trigger = trigger;
                Process = process;
            }

            public string Trigger { get; }
            public string Process { get; }
        }

        private MessageThread _input;
        private MouseHook.RawSideButtonMonitor _rawSideButtons;
        private volatile bool _swapSideButtons;
        private volatile bool _captureArmed;
        private MouseHook.MouseHook _mouseHook;
        // Zero = up, otherwise a raw chord or the physical X button that started the press.
        private const int RawChord = 1;
        private readonly int[] _sideButtonDownSource = new int[2];
        private readonly object _sideButtonGate = new object();
        private UnknownSideButtonChord _pendingUnknownChord;
        private readonly HashSet<string> _ignoredUnknownChords = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _notifiedUnknownChords = new(StringComparer.OrdinalIgnoreCase);

        public bool HookStarted => _mouseHook?.IsStarted == true;
        internal bool RawInputRegistered => _rawSideButtons?.Registered == true;

        public bool CaptureArmed
        {
            get => _captureArmed;
            set
            {
                _captureArmed = value;
                if (value) CancelInput();
            }
        }

        public event EventHandler<SideButtonCapturedEventArgs> SideButtonCaptured;
        public event EventHandler UnknownSideButtonChordChanged;

        public UnknownSideButtonChord PendingUnknownChord
        {
            get
            {
                lock (_sideButtonGate)
                {
                    return _pendingUnknownChord;
                }
            }
        }

        private void StartInput()
        {
            _input = new MessageThread("ClickShow input");
            _input.Invoke(() =>
            {
                _rawSideButtons = new MouseHook.RawSideButtonMonitor();
                _rawSideButtons.ButtonEvent += RawSideButtonMonitor_ButtonEvent;
                _rawSideButtons.Captured += RawSideButtonMonitor_Captured;
                _rawSideButtons.UnknownChord += RawSideButtonMonitor_UnknownChord;
                _rawSideButtons.Configure(
                    _setting?.SideButton1Trigger,
                    _setting?.SideButton2Trigger,
                    ContextRulesSnapshot(),
                    _swapSideButtons);

                _mouseHook = new MouseHook.MouseHook();
                ConfigureFocusInput();
                _mouseHook.MouseDown += MouseHookOnMouseDown;
                _mouseHook.MouseMove += MouseHookOnMouseMove;
                _mouseHook.MouseUp += MouseHookOnMouseUp;
                _mouseHook.MouseWheel += MouseHookOnMouseWheel;
                _mouseHook.MouseHWheel += MouseHookOnMouseHWheel;
                _mouseHook.Start();
            });
        }

        private void StopInput()
        {
            if (_input != null)
            {
                _input.Invoke(() =>
                {
                    _rawSideButtons?.Dispose();
                    _rawSideButtons = null;
                    _mouseHook?.Stop();
                });
                _input.Dispose();
                _mouseHook = null;
            }
        }

        private List<(int Side, string Process, string Trigger)> ContextRulesSnapshot()
        {
            var result = new List<(int Side, string Process, string Trigger)>();
            if (_setting?.SideButtonRules == null)
            {
                return result;
            }
            foreach (var rule in _setting.SideButtonRules)
            {
                if (rule != null) result.Add((rule.Side, rule.Process ?? "", rule.Trigger ?? ""));
            }
            return result;
        }

        internal MouseButtons MapNativeButton(MouseButtons button) =>
            MouseHook.RawSideButtonMonitor.MapNativeButton(button, _swapSideButtons);

        internal MouseButtons PhysicalButtonForHold(MouseButtons button)
        {
            if (button is not (MouseButtons.XButton1 or MouseButtons.XButton2)) return button;
            var source = (MouseButtons)Volatile.Read(ref _sideButtonDownSource[button == MouseButtons.XButton1 ? 0 : 1]);
            // Changing the mapping mid-press must not redirect the watchdog or the release.
            return source is MouseButtons.XButton1 or MouseButtons.XButton2 ? source : MapNativeButton(button);
        }

        private void MouseHookOnMouseDown(object sender, MouseEventArgs e)
        {
            InterruptGestures();
            if (HandleTrayPress(e.Location)) return;
            if (e.Button is MouseButtons.XButton1 or MouseButtons.XButton2)
            {
                if (_rawSideButtons?.IsCapturing == true)
                {
                    _rawSideButtons.CaptureNative(e.Button);
                    return;
                }
                ApplyNativeSideButton(e.Button, e.Location, true);
                return;
            }
            if (!CaptureArmed) _effects.Button(e.Button, e.Location, true);
        }

        private void MouseHookOnMouseMove(int x, int y)
        {
            if (_menuOpen || CaptureArmed) return;
            if (_effects.WantsMotionEvents) _effects.Move(x, y);
            // Only query button/modifier state on a completed shake, never at mouse polling rate.
            if (_shake != null && !InputBlocked && _shake.Move(x, y, Environment.TickCount64)
                && !MouseHeld && CursorHelper.Modifiers() == Keys.None) _effects.Focus();
        }

        private void MouseHookOnMouseUp(object sender, MouseEventArgs e)
        {
            InterruptGestures();
            if (e.Button is MouseButtons.XButton1 or MouseButtons.XButton2)
            {
                ApplyNativeSideButton(e.Button, e.Location, false);
                return;
            }
            if (!_menuOpen && !CaptureArmed) _effects.Button(e.Button, e.Location, false);
        }

        internal void ApplyNativeSideButton(MouseButtons physical, Point point, bool down)
        {
            var target = MapNativeButton(physical);
            if (!down)
            {
                if (_sideButtonDownSource[0] == (int)physical) target = MouseButtons.XButton1;
                else if (_sideButtonDownSource[1] == (int)physical) target = MouseButtons.XButton2;
                else return;
            }
            ApplySideButtonEvent(target, point, down, (int)physical);
        }

        private void ApplySideButtonEvent(MouseButtons button, Point point, bool down, int source)
        {
            if (button is not (MouseButtons.XButton1 or MouseButtons.XButton2))
            {
                return;
            }
            var index = button == MouseButtons.XButton1 ? 0 : 1;
            if (down)
            {
                if (HandleTrayPress(point) || CaptureArmed || _sideButtonDownSource[index] != 0)
                {
                    return;
                }
                Volatile.Write(ref _sideButtonDownSource[index], source);
                _effects?.Button(button, point, true);
            }
            else
            {
                if (_sideButtonDownSource[index] != source)
                {
                    return;
                }
                Volatile.Write(ref _sideButtonDownSource[index], 0);
                _effects?.Button(button, point, false);
            }
        }

        public void BeginSideButtonCapture(int index)
        {
            if (_disposed) return;
            _input?.Invoke(() =>
            {
                InterruptGestures();
                _rawSideButtons?.BeginCapture(index);
            });
        }

        public void CancelSideButtonCapture()
        {
            if (_disposed) return;
            _input?.Invoke(() => _rawSideButtons?.CancelCapture());
        }

        private void RawSideButtonMonitor_ButtonEvent(MouseButtons button, bool down, int x, int y)
        {
            InterruptGestures();
            ApplySideButtonEvent(button, new Point(x, y), down, RawChord);
        }

        private void RawSideButtonMonitor_Captured(int index, string trigger)
        {
            SideButtonCaptured?.Invoke(this, new SideButtonCapturedEventArgs(index, trigger));
        }

        private void RawSideButtonMonitor_UnknownChord(string spec, string process)
        {
            if (string.IsNullOrEmpty(spec) || string.IsNullOrEmpty(process))
            {
                return;
            }
            var key = process + "|" + spec;
            lock (_sideButtonGate)
            {
                if (_ignoredUnknownChords.Contains(key))
                {
                    return;
                }
                _pendingUnknownChord = new UnknownSideButtonChord(spec, process);
            }
            _ui.InvokeAsync(() =>
            {
                if (_disposed)
                {
                    return;
                }
                UnknownSideButtonChordChanged?.Invoke(this, EventArgs.Empty);
                if (_notifiedUnknownChords.Add(key))
                {
                    var display = MouseHook.SideButtonTrigger.FormatDisplay(spec);
                    RaiseNotice(new AppNotice
                    {
                        Severity = NoticeSeverity.Info,
                        Title = L("noticeTitleSideButton"),
                        Body = string.Format(L("sideButtonUnknownDetected"), display, process),
                        ActionLabel = L("trayOpenSettings"),
                        Action = () => ShowSettingsRequested?.Invoke(this, EventArgs.Empty),
                        DedupeKey = "side-button:" + key
                    });
                }
            });
        }

        public void BindPendingUnknownChord(int side)
        {
            UnknownSideButtonChord pending;
            lock (_sideButtonGate)
            {
                pending = _pendingUnknownChord;
            }
            if (pending == null || _setting == null || side is not (1 or 2))
            {
                return;
            }
            var rules = (_setting.SideButtonRules ?? new List<SideButtonRule>())
                .Where(rule => rule != null
                    && !((rule.Side == side
                            || string.Equals(rule.Trigger, pending.Trigger, StringComparison.OrdinalIgnoreCase))
                        && string.Equals(rule.Process, pending.Process, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            rules.Add(new SideButtonRule
            {
                Side = side,
                Process = pending.Process,
                Trigger = pending.Trigger
            });
            _setting.SideButtonRules = rules;
            lock (_sideButtonGate)
            {
                _pendingUnknownChord = null;
            }
            UnknownSideButtonChordChanged?.Invoke(this, EventArgs.Empty);
        }

        public void IgnorePendingUnknownChord()
        {
            lock (_sideButtonGate)
            {
                if (_pendingUnknownChord != null)
                {
                    _ignoredUnknownChords.Add(
                        _pendingUnknownChord.Process + "|" + _pendingUnknownChord.Trigger);
                }
                _pendingUnknownChord = null;
            }
            UnknownSideButtonChordChanged?.Invoke(this, EventArgs.Empty);
        }

        private void MouseHookOnMouseWheel(object sender, MouseEventArgs e) => Scroll(e, true);
        private void MouseHookOnMouseHWheel(object sender, MouseEventArgs e) => Scroll(e, false);

        private void Scroll(MouseEventArgs e, bool vertical)
        {
            InterruptGestures();
            if (!_menuOpen && !CaptureArmed) _effects.Scroll(vertical, e.Location, e.Delta);
        }
    }
}
