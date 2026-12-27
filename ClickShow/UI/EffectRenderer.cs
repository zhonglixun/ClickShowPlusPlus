using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using ClickShow.Settings;
using ClickShow.Utility;
using MouseButtonState = ClickShow.Entities.MouseButtonState;

namespace ClickShow
{
    // One owner for every visual, including the clipped settings preview.
    // The input thread posts edges in order. Moves never enqueue individual frames.
    internal sealed class EffectRenderer : IDisposable
    {
        private static readonly MouseButtons[] Buttons =
            { MouseButtons.Left, MouseButtons.Middle, MouseButtons.Right, MouseButtons.XButton1, MouseButtons.XButton2 };
        private readonly MessageThread _owner = new("ClickShow effects");
        private readonly bool _previewOnly;
        private readonly Dictionary<MouseButtons, MouseButtonState> _presses = new();
        private readonly List<NativeClickIndicator> _rings = new();
        private readonly ScrollFeedbackOverlay _wheel = new();
        private readonly TrailSamples _samples = new();
        private readonly TextSelectionGesture _textSelection = new();
        private readonly GlowInteraction _desktopLight = new(), _previewLight = new();
        private TrailOverlay _trail;
        private TrailFramePacer _trailPacer;
        private double _nextTrailSync;
        private volatile bool _trackTrail;
        private readonly Action _wake;
        private readonly FrameClock _timer;
        private readonly Action _frame;
        private HoverDotOverlay _dot;
        private HoverDotOverlay _previewDot;
        private bool _scrolling, _paused, _stopped;
        private bool _silence, _fullscreen, _borderlessFullscreen;
        private volatile bool _wantsMotionEvents;
        private volatile bool _holdTracking;
        private volatile DragPointer _drag;
        private WindowHelper.ForegroundMoveTracker _moveTracker;
        private HashSet<string> _silentApps = new(StringComparer.OrdinalIgnoreCase);
        private HashSet<string> _silentWhitelist = new(StringComparer.OrdinalIgnoreCase);
        private EffectStyle _style, _preview;
        private Rectangle _bounds;
        private IntPtr _previewWindow, _monitor;
        private int _frameRate, _moveQueued;
        private volatile bool _tracksMovement;
        private double _dpi = 1, _period = 1.0 / 60, _nextFrame, _scheduled, _nextMonitorCheck, _nextWatchdog;
        private volatile Func<MouseButtons, bool> _isButtonDown = CursorHelper.IsMouseButtonDown;

        private static double Now => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
        [DllImport("user32.dll")] private static extern bool GetCursorPos(out Point point);

        public EffectRenderer(bool previewOnly = false)
        {
            _previewOnly = previewOnly;
            _wake = Wake;
            _frame = OnFrame;
            _timer = new FrameClock(() => _owner.Post(_frame));
        }

        public void SetButtonDownProvider(Func<MouseButtons, bool> provider)
        {
            _isButtonDown = provider ?? CursorHelper.IsMouseButtonDown;
        }

        public bool WantsMotionEvents => _wantsMotionEvents;

        public event Action<bool> MotionTrackingChanged;

        private void RefreshMotionTracking()
        {
            var wanted = _drag != null || _trackTrail || _style?.Hover == true || _preview?.Hover == true;
            if (_wantsMotionEvents == wanted) return;
            _wantsMotionEvents = wanted;
            MotionTrackingChanged?.Invoke(wanted);
        }

        public void Configure(AppSetting setting, bool paused)
        {
            int fps = setting.FrameRate;
            if (_previewOnly)
            {
                // SetPreview owns the clipped style. Never create a desktop
                // style or prewarm desktop overlays in a settings-only host.
                Post(() => { _frameRate = fps; _nextMonitorCheck = 0; });
                return;
            }
            var style = EffectStyle.Capture(setting.ActiveAppearance, setting);
            bool silence = setting.SilenceEnabled, fullscreen = setting.FullscreenHide,
                borderless = setting.BorderlessFullscreenHide;
            var apps = new HashSet<string>(setting.SilentProcesses.Select(s => s.Trim()), StringComparer.OrdinalIgnoreCase);
            var whitelist = new HashSet<string>(
                setting.SilentWhitelist.Select(s => s.Trim()), StringComparer.OrdinalIgnoreCase);
            Post(() =>
            {
                if (_style != null && _style.Glow != style.Glow)
                {
                    _desktopLight.Reset();
                    _previewLight.Reset();
                    StopRings(true);
                    StopRings(false);
                    StopScroll();
                }
                if (_style?.Trail != style.Trail) _trail?.Clear();
                _style = style;
                if (_rings.Count == 0) _rings.Add(new NativeClickIndicator());
                if (style.Scroll) _wheel.Prewarm();
                _frameRate = fps;
                UpdateTrailTracking();
                if (!_wheel.Clip.HasValue && _wheel.ScrollStyle != style.ScrollStyle) StopScroll();
                _paused = paused;
                _silence = silence;
                _fullscreen = fullscreen;
                _borderlessFullscreen = borderless;
                _silentApps = apps;
                _silentWhitelist = whitelist;
                _nextMonitorCheck = 0;
                if (style.Hover)
                {
                    _dot ??= new HoverDotOverlay();
                    _dot.SetAppearance(style.HoverColor, style.HoverSize, style.HoverGlow, style.HoverShape);
                    _dot.Prepare();
                }
                else
                {
                    _dot?.Dispose();
                    _dot = null;
                    _desktopLight.Reset();
                }
                if (!_wheel.Clip.HasValue && (paused || !style.Scroll)) StopScroll();
                foreach (var key in Buttons)
                {
                    if (_presses.TryGetValue(key, out var press) && !press.Clip.HasValue
                        && (paused || !style.TryColor(key, out _) || (press.Style.Hold && !style.Hold)))
                        Cancel(key);
                }
                if (paused) StopRings(false);
                Wake();
            });
        }

        public void SetPreview(IntPtr window, Rectangle bounds, EffectStyle style)
        {
            Post(() =>
            {
                if (window != _previewWindow || bounds != _bounds || style == null
                    || style.Glow != _preview?.Glow)
                {
                    _previewLight.Reset();
                    StopRings(true);
                    if (_wheel.Clip.HasValue) StopScroll();
                    _trail?.Clear();
                }
                else if (style.Trail != _preview.Trail && _trail?.Previewing == true)
                    _trail.Clear();
                if (_wheel.Clip.HasValue && (style == null || !style.Scroll || style.ScrollStyle != _wheel.ScrollStyle))
                    StopScroll();
                _previewWindow = window;
                _bounds = bounds;
                _preview = style;
                if (style?.Hover == true)
                {
                    _previewDot ??= new HoverDotOverlay();
                    _previewDot.SetAppearance(style.HoverColor, style.HoverSize, style.HoverGlow, style.HoverShape);
                    _previewDot.Prepare();
                    _tracksMovement = true;
                }
                else
                {
                    _previewDot?.Dispose();
                    _previewDot = null;
                }
                UpdateTrailTracking();
                Wake();
            });
        }

        private void UpdateTrailTracking()
        {
            _trackTrail = _style?.Trail.Enabled == true || _preview?.Trail.Enabled == true;
            RefreshMotionTracking();
            if (_trackTrail)
            {
                if (_trail == null && _frameRate == 0) _trailPacer = TrailFramePacer.Read();
                _trail ??= new TrailOverlay();
                _trail.SetMorphEnabled(_style?.Trail.Morph == true || _preview?.Trail.Morph == true,
                    (_style ?? _preview).Glow);
                _trail.Prewarm();
            }
            if (!_trackTrail && _trail != null)
            {
                _trail.Dispose();
                _trail = null;
                _samples.Discard();
            }
        }

        public void Move(int x, int y)
        {
            var drag = _drag;
            var trail = _trackTrail;
            if (drag != null || trail)
            {
                var time = Now;
                drag?.Publish(x, y, time);
                if (trail) _samples.Add(new Point(x, y), time);
            }
            if ((trail || _tracksMovement) && !_holdTracking
                && Interlocked.Exchange(ref _moveQueued, 1) == 0)
                _owner.Post(_wake);
        }

        // A hookless window receives no further moves after the pointer leaves.
        // Retire transient preview effects without cancelling a captured press.
        public void LeavePreview()
        {
            _samples.Discard();
            Post(() =>
            {
                _previewDot?.Hide();
                if (_wheel.Clip.HasValue) StopScroll();
                if (_trail?.Previewing == true) _trail.Clear();
                if (_trail?.RestorePending == true) Wake();
            });
        }

        public void Button(MouseButtons key, Point point, bool down)
        {
            var time = Now;
            var foreground = SilenceChecker.GetForegroundWindowHandle();
            // Snapshot the cursor at the physical press. Reading it on the
            // renderer later would let a drag that crosses text cancel itself.
            bool textCursor = down && CursorHelper.IsTextCursor();
            Post(() =>
            {
                if (down) Press(key, point, time, foreground, textCursor);
                else Release(key, point, time, foreground);
            });
        }

        internal static ScrollDirection WheelDirection(bool vertical, int delta) => vertical
            ? (delta > 0 ? ScrollDirection.Up : ScrollDirection.Down)
            : (delta > 0 ? ScrollDirection.Right : ScrollDirection.Left);

        public void Scroll(bool vertical, Point point, int delta)
        {
            if (delta == 0) return;
            var direction = WheelDirection(vertical, delta);
            var time = Now;
            var foreground = SilenceChecker.GetForegroundWindowHandle();
            Post(() =>
            {
                if (_trail?.HasLanding == true) _trail.ReturnPointer(time);
                bool preview = AtPreview(point);
                var style = preview ? _preview : _style;
                if (style?.Scroll != true || (!preview && (_paused || IsSilent(foreground)))
                    || !MonitorHelper.IsPointInWorkArea(point.X, point.Y)
                    || WindowHelper.IsTaskbarPoint(point.X, point.Y)) return;
                Rectangle? clip = preview ? _bounds : null;
                if (_wheel.Clip != clip || _wheel.Glow != style.Glow || _wheel.ScrollStyle != style.ScrollStyle)
                    StopScroll();
                _wheel.Glow = style.Glow;
                _wheel.ScrollStyle = style.ScrollStyle;
                _wheel.Clip = clip;
                var start = direction switch
                {
                    ScrollDirection.Up => style.UpStart,
                    ScrollDirection.Down => style.DownStart,
                    _ => 28
                };
                _wheel.AddImpulse(style.ScrollColor, direction, delta, style.Travel, start, time);
                _scrolling = true;
                Wake();
            });
        }

        public void CancelInput() => Post(() =>
        {
            Clear();
            if (_trail?.RestorePending == true) Wake();
        });

        private bool AtPreview(Point point) => _preview != null && _bounds.Contains(point)
            && WindowHelper.IsRootAtPoint(_previewWindow, point.X, point.Y);

        private bool RenderTrail(ReadOnlySpan<TrailSample> samples, Point point, bool preview, bool silent, double now,
            IntPtr foreground)
        {
            if (!_trackTrail) return false;
            var style = preview ? _preview : _style;
            if (style == null || !style.Trail.Enabled || (!preview && silent))
            {
                _trail?.Clear();
                return false;
            }
            bool holding = false;
            if (_presses.Count > 0 && style.Trail.Glow)
            {
                foreach (var state in _presses.Values)
                {
                    if (state.Clip.HasValue != preview || state.Ring == null) continue;
                    holding = true;
                    break;
                }
            }
            return _trail.RenderFrame(samples, point, now, _dpi, style.Trail, preview ? _bounds : null,
                holding, foreground, suppressTextSelection: !preview && _textSelection.Active);
        }

        private float TrailLight(bool preview) =>
            _trail != null && _trail.Previewing == preview ? _trail.VisibleEnergy : 0;

        private bool RenderDot(Point point, bool preview, bool silent, double now)
        {
            if (preview || silent) _dot?.Hide();
            if (!preview) _previewDot?.Hide();
            var dot = preview ? _previewDot : _dot;
            if (dot == null || (!preview && silent)) return false;
            bool changing = false;
            var style = preview ? _preview : _style;
            byte opacity = style.HoverGlow
                ? (preview ? _previewLight : _desktopLight).Dot(point, _dpi, now, TrailLight(preview), out changing)
                : (byte)255;
            dot.MoveTo(point.X, point.Y, preview ? _bounds : null, opacity, _dpi);
            return changing;
        }

        private bool IsSilent(IntPtr foreground) => _silence &&
            SilenceChecker.ShouldSuppress(
                foreground, _fullscreen, _borderlessFullscreen, _silentApps, _silentWhitelist);

        internal static bool SuppressesHoldAtPress(bool preview, bool suppressText, bool textAtPress) =>
            !preview && suppressText && textAtPress;

        private void Press(MouseButtons key, Point point, double time, IntPtr foreground,
            bool textAtPress)
        {
            Cancel(key);
            bool preview = AtPreview(point);
            _textSelection.Press(key, textAtPress, preview);
            float incoming = TrailLight(preview);
            _trail?.ReturnPointer(time);
            if (!preview && (_paused || IsSilent(foreground))) return;
            var style = preview ? _preview : _style;
            if (style == null || !style.TryColor(key, out int color)) return;
            UpdateMonitor(point, time);
            var state = new MouseButtonState
            {
                Origin = point, Started = time, Dpi = _dpi, Style = style,
                Clip = preview ? _bounds : null, Color = color,
                TextSelection = SuppressesHoldAtPress(preview, style.SuppressText, textAtPress),
                Handoff = style.Glow || style.HoverGlow ? (preview ? _previewLight : _desktopLight)
                    .Contact(point, _dpi, time, incoming) : 0
            };
            _presses[key] = state;
            if (!style.Hold) StartRing(state, point, time, false);
            else if (style.Glow && !state.TextSelection)
                StartRing(state, point, time, false, pressed: true);
            Wake();
        }

        private void Release(MouseButtons key, Point point, double time, IntPtr foreground)
        {
            if (key == MouseButtons.Left)
            {
                EndWindowDrag();
                _textSelection.Release(key);
            }
            if (!_presses.Remove(key, out var state)) return;
            if (!state.Clip.HasValue && (_paused || IsSilent(foreground)))
            {
                state.Ring?.Stop(time);
                return;
            }
            UpdateMonitor(point, time);
            if (state.Ring != null)
            {
                state.Ring.ReleaseAt(point, _dpi, state.Style.Size, time);
            }
            else if (!state.Style.Hold)
            {
                if (state.NeedsSecondary(point, time)) StartRing(state, point, time, false, true);
            }
            else
            {
                state.WantsHold(point, time);
                if (!state.Dragged || !state.TextSelection)
                    StartRing(state, point, time, false);
            }
            Wake();
        }

        private void StartRing(MouseButtonState state, Point point, double now, bool hold,
            bool secondary = false, bool pressed = false)
        {
            var ring = _rings.Find(r => r.IsIdle);
            if (ring == null)
            {
                ring = new NativeClickIndicator();
                _rings.Add(ring);
            }
            ring.Begin(point, _dpi, state.Style, state.Color, now, hold, state.Clip, secondary, pressed,
                secondary ? 0 : state.Handoff);
            if (hold || pressed) state.Ring = ring;
        }

        private void Cancel(MouseButtons button)
        {
            if (button == MouseButtons.Left) EndWindowDrag();
            if (!_presses.Remove(button, out var state)) return;
            state.Ring?.Stop(Now);
            if (button == MouseButtons.Left) _textSelection.Release(button);
        }

        private void StopRings(bool preview)
        {
            foreach (var key in Buttons)
                if (_presses.TryGetValue(key, out var state) && state.Clip.HasValue == preview) Cancel(key);
            foreach (var ring in _rings)
                if (ring.IsPreview == preview) ring.Stop(Now);
        }

        private void StopScroll()
        {
            if (!_scrolling) return;
            _wheel.Stop();
            _scrolling = false;
        }

        private void EndWindowDrag()
        {
            _moveTracker = default;
            if (_drag == null) return;
            _drag = null;
            RefreshMotionTracking();
        }

        private void TrackWindowDrag(IntPtr foreground, double now)
        {
            if (_drag != null)
            {
                if (_drag.Window != foreground) EndWindowDrag();
                // Once confirmed, recheck capture alongside the lost-up watchdog,
                // not on every frame. A new foreground or mouse-up takes effect now.
                else if (now < _nextWatchdog) return;
            }
            if (foreground == IntPtr.Zero || !_presses.TryGetValue(MouseButtons.Left, out var left)
                || !left.Style.Hold || left.Clip.HasValue || left.TextSelection)
            {
                EndWindowDrag();
                return;
            }
            if (!_moveTracker.IsActive())
            {
                // Keep the first capture sample: a custom title bar needs two
                // different window positions before it qualifies as a move.
                if (_drag != null) EndWindowDrag();
                return;
            }
            if (_drag != null) return;
            _drag = new DragPointer(foreground);
            RefreshMotionTracking();
        }

        private void UpdateMonitor(Point point, double now)
        {
            var handle = MonitorHelper.GetMonitorHandleForPoint(point.X, point.Y);
            // Re-enumerating display settings mid-drag can block the next frame.
            // A real monitor crossing still updates DPI and cadence immediately.
            if (handle == _monitor && (_drag != null || now < _nextMonitorCheck)) return;
            if (handle != _monitor) _nextTrailSync = 0;
            _monitor = handle;
            _nextMonitorCheck = now + .5;
            _dpi = MonitorHelper.GetDpiScaleForMonitor(handle);
            int refresh = _frameRate > 0 ? 0 : MonitorHelper.GetRefreshRateForMonitor(handle);
            _period = FramePeriod(_frameRate, refresh);
        }

        internal static double FramePeriod(int configured, int refresh) =>
            1d / (configured > 0 ? Math.Clamp(configured, 30, 120)
                                : Math.Clamp(refresh > 1 ? refresh : 60, 30, 240));

        private void ProcessPresses(Point point, IntPtr foreground, double now, bool movingWindow)
        {
            // Recover a lost MouseUp for the trail gesture even when the
            // primary button has no ripple state of its own.
            if (_textSelection.Active && !_isButtonDown(MouseButtons.Left))
                _textSelection.Release(MouseButtons.Left);
            bool watchdog = now >= _nextWatchdog;
            if (watchdog) _nextWatchdog = now + .1;
            foreach (var key in Buttons)
            {
                if (!_presses.TryGetValue(key, out var state)) continue;
                if (watchdog && now - state.Started >= .1 && !_isButtonDown(key))
                {
                    if (state.Ring == null) Cancel(key);
                    else Release(key, point, now, foreground);
                    continue;
                }
                bool hold = state.WantsHold(point, now);
                if (hold && state.Ring == null)
                {
                    StartRing(state, point, now, true);
                }
                if (state.Ring != null)
                {
                    // Begin resets pooled rings. Apply the mode to the actual held
                    // ring, including classic rings created after the move began.
                    state.Ring.SetWindowMoveMode(movingWindow && !state.Clip.HasValue);
                    if (hold) state.Ring.Promote(now);
                    state.Ring.MoveHold(point, _dpi, state.Style.Size, now);
                }
            }
        }

        private void Wake()
        {
            if (_stopped) return;
            var now = Now;
            if (_nextFrame < now) _nextFrame = now;
            if (_scheduled == 0 || _scheduled > _nextFrame)
                Schedule(_nextFrame, _nextFrame > now);
        }

        private void Schedule(double due, bool animating = false)
        {
            _scheduled = due;
            if (due != 0) _timer.Arm(due - Now, _period, animating);
            else _timer.Idle();
        }

        internal static double NextDeadline(double deadline, double period, double now) =>
            deadline + Math.Max(1, Math.Floor((now - deadline) / period) + 1) * period;

        private void OnFrame()
        {
            var now = Now;
            if (_stopped || _scheduled == 0) return;
            // A callback from an earlier deadline can still be in the dispatcher queue.
            if (_scheduled - now > .0006)
            {
                Schedule(_scheduled, _scheduled - now <= _period);
                return;
            }
            var scheduled = _scheduled;
            _scheduled = 0;
            Interlocked.Exchange(ref _moveQueued, 0);
            try
            {
                var foreground = SilenceChecker.GetForegroundWindowHandle();
                bool silent = IsSilent(foreground);
                if (silent) StopRings(false);
                if (_previewWindow != IntPtr.Zero && foreground != _previewWindow)
                    StopRings(true);
                TrackWindowDrag(foreground, now);

                // Drain the hook before reading the tip. Events newer than the snapshot
                // belong to the next frame, never to a path with an older tip.
                Span<TrailSample> samples = stackalloc TrailSample[TrailSamples.Capacity];
                int count = _trackTrail ? _samples.Take(samples) : 0;
                var drag = _drag;
                if ((drag == null || !drag.TryTake(Now, out var point)) && !GetCursorPos(out point))
                {
                    Clear();
                    Schedule(_trail?.RestorePending == true ? now + .04 : _dot != null ? now + .25 : 0);
                    return;
                }
                bool preview = foreground == _previewWindow && AtPreview(point);
                if (_scrolling && (_wheel.Clip.HasValue != preview || (!preview && silent))) StopScroll();
                UpdateMonitor(point, now);
                if (drag != null || _trackTrail) now = Now;
                ProcessPresses(point, foreground, now, drag != null);
                if (_scrolling) _scrolling = _wheel.RenderFrame(point.X, point.Y, now);
                bool trailActive = RenderTrail(samples[..count], point, preview, silent, now, foreground);
                bool animate = trailActive || _scrolling;
                bool syncTrail = trailActive && _frameRate == 0 && !_scrolling && _presses.Count == 0 && drag == null;
                animate |= RenderDot(point, preview, silent, now);
                double deadline = _trail?.RestorePending == true ? now + .04 : double.PositiveInfinity;
                // One cheap state check while stationary. No redraw, polling of
                // desktop pixels, or frame-rate timer for an unchanged pointer.
                if (_trail?.HasLanding == true) deadline = Math.Min(deadline, now + .1);
                for (int i = _rings.Count - 1; i >= 0; i--)
                {
                    var ring = _rings[i];
                    ring.Tick(now);
                    animate |= ring.NeedsFrame;
                    syncTrail &= !ring.NeedsFrame;
                    if (!ring.IsIdle) continue;
                    if (now - ring.LastUse >= 5)
                    {
                        // Keep one transparent surface warm so the next effect never
                        // has to show a hidden layered window over a fullscreen game.
                        if (_rings.Count == 1) continue;
                        ring.Dispose();
                        _rings.RemoveAt(i);
                    }
                    else deadline = Math.Min(deadline, ring.LastUse + 5);
                }

                _holdTracking = _presses.Count != 0;
                _tracksMovement = _previewDot != null || (_dot != null && !silent);
                if (_presses.Count != 0)
                {
                    deadline = Math.Min(deadline, _nextWatchdog);
                    foreach (var press in _presses.Values)
                        if (press.Style.Hold && (press.Ring == null || press.Ring.IsPress) && !press.TextSelection)
                            deadline = Math.Min(deadline, press.Started + MouseButtonState.HoldSeconds);
                }
                if (_dot != null && _silence) deadline = Math.Min(deadline, now + .1);
                if (syncTrail && now >= _nextTrailSync)
                {
                    _trailPacer = TrailFramePacer.Read();
                    _nextTrailSync = now + .5;
                }
                var end = Now;
                _nextFrame = NextDeadline(scheduled, _period, end);
                if (syncTrail) _nextFrame = _trailPacer.Align(_nextFrame, end, _period);
                if (_presses.Count != 0) deadline = Math.Min(deadline, _nextFrame);
                if (animate)
                {
                    Schedule(_nextFrame, true);
                }
                else
                {
                    Schedule(double.IsInfinity(deadline) ? 0 : deadline);
                }
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }

        private void Post(Action action) => _owner.Post(() =>
        {
            if (_stopped) return;
            try { action(); }
            catch (Exception ex) { Fail(ex); }
        });

        private void Clear()
        {
            _holdTracking = false;
            EndWindowDrag();
            _textSelection.Reset();
            _samples.Discard();
            _trail?.Clear();
            StopRings(true);
            StopRings(false);
            StopScroll();
            _dot?.Hide();
            _previewDot?.Hide();
            _desktopLight.Reset();
            _previewLight.Reset();
        }

        private void Fail(Exception ex)
        {
            AppLog.Error("Effect processing failed.", ex);
            Clear();
            Schedule(_trail?.RestorePending == true ? Now + .04 : 0);
            _tracksMovement = _dot != null || _previewDot != null;
        }

        public void Dispose()
        {
            _owner.Invoke(() =>
            {
                _stopped = true;
                _trail?.Clear();
                _timer.Dispose();
                Schedule(0);
                _wheel.Dispose();
                _trail?.Dispose();
                _dot?.Dispose();
                _previewDot?.Dispose();
                foreach (var ring in _rings) ring.Dispose();
                _rings.Clear();
                _presses.Clear();
            });
            _owner.Dispose();
        }
    }
}
