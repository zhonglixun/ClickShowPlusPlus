using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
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
        private readonly FrameSchedule _schedule = new();
        private readonly FrameClock _timer;
        private readonly Action _frame;
        private HoverDotOverlay _dot;
        private HoverDotOverlay _previewDot;
        private bool _scrolling, _paused, _stopped;
        private volatile EffectScene _scene;
        internal EffectScene Configured { get; private set; }
        internal DiagnosticMonitor Diagnostics { get; } = new();
        private volatile string _lastSuppression;
        internal string LastSuppression => _lastSuppression;
        private readonly DoubleTap _desktopTaps = new(), _previewTaps = new();
        private FocusBeacon _beacon;
        private ActionBadge _badge;
        private bool _badgePreview;
        private MouseButtons _badgeDown;
        private readonly Dictionary<MouseButtons, Rectangle> _badgeTaps = new();
        private double _checkBadge;
        private int _focusKey;
        private volatile bool _wantsMotionEvents;
        private volatile bool _holdTracking;
        private volatile DragPointer _drag;
        private WindowHelper.ForegroundMoveTracker _moveTracker;
        private EffectStyle _style, _preview;
        private Rectangle _bounds;
        private IntPtr _previewWindow, _monitor;
        private int _frameRate, _moveQueued;
        private volatile bool _tracksMovement;
        private double _dpi = 1, _nextMonitorCheck, _nextWatchdog;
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
            var wanted = _drag != null || _trackTrail || _style?.Hover == true || _preview?.Hover == true
                || _scene is { Active: true, AppHover: true };
            if (_wantsMotionEvents == wanted) return;
            _wantsMotionEvents = wanted;
            MotionTrackingChanged?.Invoke(wanted);
        }

        public void Configure(AppSetting setting, bool paused, bool enabled = true, bool presenting = false, bool muted = false)
        {
            int fps = setting.FrameRate;
            bool showInCapture = setting.ShowEffectsInCapture;
            var scene = _previewOnly ? null : new EffectScene(setting, enabled, presenting, muted);
            Configured = scene;
            _lastSuppression = null;
            Post(() =>
            {
                NativeLayeredWindow.SetCaptureVisibility(showInCapture);
                _frameRate = fps;
                _nextMonitorCheck = 0;
                // SetPreview owns the clipped style. Never prewarm desktop overlays in a settings-only host.
                if (scene == null) return;
                if (!scene.Active || !scene.SameDisplays(_scene) || _scene.Presenting != presenting)
                    Clear();
                _scene = scene;
                _paused = paused;
                if (!scene.Badges) ClearBadge();
                if (scene.FocusMode == null) _beacon?.Clear();
                ApplyStyle(scene.Active ? scene.ForWindow(SilenceChecker.GetForegroundWindowHandle()) : null);
                Wake();
            });
        }

        private void ApplyStyle(EffectStyle style)
        {
            if (_style?.Glow != style?.Glow || _style?.AdaptiveHover != style?.AdaptiveHover)
            {
                _desktopLight.Reset();
                StopRings(false);
            }
            if (_style?.Trail != style?.Trail && _trail?.Previewing == false) _trail.Clear();
            _style = style;
            UpdateTrailTracking();
            if (style != null && _rings.Count == 0) _rings.Add(new NativeClickIndicator());
            if (style?.Scroll == true) _wheel.Prewarm();
            if (!_wheel.Clip.HasValue && (_paused || style?.Scroll != true || _wheel.ScrollStyle != style.ScrollStyle))
                StopScroll();
            if (style?.Hover == true)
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
            foreach (var key in Buttons)
            {
                if (_presses.TryGetValue(key, out var press) && !press.Clip.HasValue
                    && (_paused || style == null || !style.TryColor(key, out _) || (press.Style.Hold && !style.Hold)))
                    Cancel(key);
            }
            if (_paused || style == null) StopRings(false);
        }

        private void SelectScene(IntPtr foreground)
        {
            if (_scene is not { Active: true }) return;
            var style = _scene.ForWindow(foreground);
            if (style == _style) return;
            StopRings(false);
            if (!_wheel.Clip.HasValue) StopScroll();
            if (!_badgePreview) ClearBadge();
            _desktopLight.Reset();
            ApplyStyle(style);
        }

        internal void Focus(int hotKey = 0) => Post(() =>
        {
            if (_previewOnly || _scene?.FocusMode == null) return;
            _focusKey = hotKey;
            (_beacon ??= new FocusBeacon()).Trigger(Now, followUntilIdle: hotKey == 0);
            Wake();
        });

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
            bool appTrail = _scene is { Active: true, AppTrail: true };
            _trackTrail = _style?.Trail.Enabled == true || _preview?.Trail.Enabled == true || appTrail;
            RefreshMotionTracking();
            if (_trackTrail)
            {
                if (_trail == null && _frameRate == 0) _trailPacer = TrailFramePacer.Read();
                _trail ??= new TrailOverlay();
                _trail.SetMorphEnabled(_style?.Trail.Morph == true || _preview?.Trail.Morph == true
                    || (appTrail && _scene.AppMorph),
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
            var modifiers = down && _scene is { Badges: true, Active: true } ? CursorHelper.Modifiers() : Keys.None;
            Post(() =>
            {
                Diagnostics.Active?.Input(Now - time);
                SelectScene(foreground);
                if (down) Press(key, point, time, foreground, textCursor, modifiers);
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
            var modifiers = _scene is { Badges: true, Active: true } ? CursorHelper.Modifiers() : Keys.None;
            Post(() =>
            {
                Diagnostics.Active?.Input(Now - time);
                SelectScene(foreground);
                if (_trail?.HasLanding == true) _trail.ReturnPointer(time);
                bool preview = AtPreview(point);
                var style = preview ? _preview : _style;
                if ((!preview && BlockedInput(foreground, point)) || style == null
                    || !MonitorHelper.IsPointInWorkArea(point.X, point.Y)
                    || WindowHelper.IsTaskbarPoint(point.X, point.Y)) return;
                if (_scene?.Badges == true)
                {
                    Badge(preview).Wheel(direction, modifiers, time);
                    Wake();
                }
                if (!style.Scroll || (!preview && _paused)) return;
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

        private bool BlockedInput(IntPtr foreground, Point point)
        {
            string reason = _scene?.BlockReason(foreground, point);
            // Only remember context restrictions outside settings, never a stale master/mute state.
            if (reason != "statusEditing")
            {
                string last = reason is "statusDisplay" or "statusApp" or "statusFull" ? reason : null;
                if (last != null && last != _lastSuppression)
                    AppLog.Info(new(last switch
                    {
                        "statusDisplay" => LogEvent.SuppressedDisplay,
                        "statusFull" => LogEvent.SuppressedFullscreen,
                        _ => LogEvent.SuppressedApp
                    }));
                _lastSuppression = last;
            }
            return reason != null;
        }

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
            byte opacity = style.HoverGlow || style.AdaptiveHover
                ? (preview ? _previewLight : _desktopLight).Dot(point, _dpi, now, TrailLight(preview), out changing,
                    style.AdaptiveHover, _presses.Count != 0)
                : (byte)255;
            if (opacity == 0) dot.Hide();
            else dot.MoveTo(point.X, point.Y, preview ? _bounds : _scene?.DisplayClip(point), opacity, _dpi);
            return changing;
        }

        private ActionBadge Badge(bool preview)
        {
            if (_badgePreview != preview) ClearBadge();
            _badgePreview = preview;
            return _badge ??= new ActionBadge();
        }

        private void ClearBadge()
        {
            _badgeDown = MouseButtons.None;
            _badgeTaps.Clear();
            _badge?.Clear();
        }

        private bool RenderCues(Point point, bool preview, string blocked, double now)
        {
            if (_badge?.Active != true && _beacon?.Active != true) return false;
            if (_badgePreview != preview || (!preview && blocked != null)) ClearBadge();
            // Deliberately locating the pointer also works over our settings, never over a silenced app.
            if (blocked != null && blocked != "statusEditing") _beacon?.Clear();
            if (!MonitorHelper.TryGetMonitorBoundsForPoint(point.X, point.Y,
                    out var x, out var y, out var width, out var height, includeTaskbar: true))
            {
                ClearBadge();
                _beacon?.Clear();
                return false;
            }
            var area = new Rectangle(x, y, width, height);
            int accent = _style?.Accent ?? Color.DodgerBlue.ToArgb();
            bool active = _beacon?.Active == true &&
                _beacon.Render(point, _dpi, _style?.FocusColor ?? accent, now, CursorHelper.KeyDown(_focusKey),
                    area, _scene?.FocusFullScreenDim == true);
            if (_badge?.Active == true)
            {
                if (_badgeDown != MouseButtons.None)
                {
                    bool check = now >= _checkBadge;
                    if (check) _checkBadge = now + .1;
                    foreach (var button in Buttons)
                    {
                        if ((_badgeDown & button) == 0) continue;
                        if (check && !_isButtonDown(button))
                        {
                            (preview ? _previewTaps : _desktopTaps).Clear();
                            ReleaseBadge(button, now);
                        }
                        else if (_badgeTaps.TryGetValue(button, out var areaAtPress) && !areaAtPress.Contains(point))
                        {
                            _badgeTaps.Remove(button);
                            (preview ? _previewTaps : _desktopTaps).Clear();
                            _badge.Drag(button);
                        }
                    }
                }
                active |= _badge.Render(point, _dpi, accent, now,
                    preview ? Rectangle.Intersect(area, _bounds) : area, _scene.Contrast);
            }
            return active;
        }

        private void ReleaseBadge(MouseButtons key, double now)
        {
            if ((_badgeDown & key) == 0) return;
            _badgeDown &= ~key;
            _badgeTaps.Remove(key);
            _badge.Button(key, false, false, Keys.None, now);
            Wake();
        }

        internal static bool SuppressesHoldAtPress(bool preview, bool suppressText, bool textAtPress) =>
            !preview && suppressText && textAtPress;

        private void Press(MouseButtons key, Point point, double time, IntPtr foreground,
            bool textAtPress, Keys modifiers)
        {
            bool dismissedFocus = _beacon?.DismissOnClick(point, time) == true;
            Cancel(key);
            bool preview = AtPreview(point);
            var taps = preview ? _previewTaps : _desktopTaps;
            if (dismissedFocus) taps.Clear();
            _textSelection.Press(key, textAtPress, preview);
            float incoming = TrailLight(preview);
            _trail?.ReturnPointer(time);
            if (!preview && BlockedInput(foreground, point)) return;
            var style = preview ? _preview : _style;
            if (style == null) return;
            double firstDown = taps.FirstDown;
            bool twice = !dismissedFocus && (style.DoubleClickEcho || _scene?.Badges == true)
                && taps.Press(key, point, foreground, time);
            if (_scene?.Badges == true)
            {
                Badge(preview).Button(key, true, twice, modifiers, time);
                _badgeDown |= key;
                _badgeTaps[key] = DoubleTap.DragBounds(point);
                _checkBadge = time + .1;
                Wake();
            }
            // The focus wave replaces just this tap. A sustained press can still become a hold.
            if ((dismissedFocus && !style.Hold) || (!preview && _paused) || !style.TryColor(key, out int color)) return;
            UpdateMonitor(point, time);
            DoubleClickMotion motion = null;
            if (twice && style.DoubleClickEcho)
            {
                motion = new DoubleClickMotion(style.DoubleClickStyle, time, style.Duration);
                // A pooled surface may already have been reused by another press or preview.
                foreach (var ring in _rings)
                {
                    if (ring.IsIdle || ring.IsPreview != preview || ring.TapStart != firstDown) continue;
                    ring.PairFirst(motion, time);
                    break;
                }
            }
            var state = new MouseButtonState
            {
                Origin = point, Started = time, Dpi = _dpi, Style = style,
                Motion = motion, HoldOnly = dismissedFocus,
                Clip = preview ? _bounds : null, Color = color,
                TextSelection = SuppressesHoldAtPress(preview, style.SuppressText, textAtPress),
                Handoff = !dismissedFocus && (style.Glow || style.HoverGlow || style.AdaptiveHover) ? (preview ? _previewLight : _desktopLight)
                    .Contact(point, _dpi, time, incoming) : 0
            };
            _presses[key] = state;
            if (!style.Hold)
            {
                var ring = StartRing(state, point, time, false);
                if (motion != null) ring.PairSecond(motion, time);
            }
            else if (!state.HoldOnly && style.Glow && !state.TextSelection)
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
            ReleaseBadge(key, time);
            bool hasPress = _presses.Remove(key, out var state);
            bool preview = hasPress ? state.Clip.HasValue : AtPreview(point);
            (preview ? _previewTaps : _desktopTaps).Release(key, point, time);
            if (!hasPress || (state.HoldOnly && state.Ring == null)) return;
            if (!preview && (_paused || _scene?.BlockReason(foreground, point) != null))
            {
                state.Ring?.Stop(time);
                return;
            }
            UpdateMonitor(point, time);
            state.WantsHold(point, time);
            bool tap = !state.Dragged && time - state.Started < MouseButtonState.HoldSeconds;
            var released = state.Ring;
            if (state.Ring != null)
            {
                state.Ring.ReleaseAt(point, _dpi, state.Style.Size, time, _scene?.DisplayClip(point));
            }
            else if (!state.Style.Hold)
            {
                if (state.NeedsSecondary(point, time)) StartRing(state, point, time, false, true);
            }
            else
            {
                if (!state.Dragged || !state.TextSelection)
                    released = StartRing(state, point, time, false);
            }
            if (tap && state.Motion != null) released?.PairSecond(state.Motion, time);
            Wake();
        }

        private NativeClickIndicator StartRing(MouseButtonState state, Point point, double now, bool hold,
            bool secondary = false, bool pressed = false)
        {
            var ring = _rings.Find(r => r.IsIdle);
            if (ring == null)
            {
                ring = new NativeClickIndicator();
                _rings.Add(ring);
            }
            ring.Begin(point, _dpi, state.Style, state.Color, now, hold, state.Clip, secondary, pressed,
                secondary ? 0 : state.Handoff, _scene?.DisplayClip(point));
            if (!secondary) ring.TapStart = state.Started;
            if (hold || pressed) state.Ring = ring;
            return ring;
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
            (preview ? _previewTaps : _desktopTaps).Clear();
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
            double previousDpi = _dpi;
            var previousMonitor = _monitor;
            _monitor = handle;
            _nextMonitorCheck = now + .5;
            _dpi = MonitorHelper.GetDpiScaleForMonitor(handle);
            if (previousMonitor != IntPtr.Zero)
                Diagnostics.Active?.MonitorChanged(handle != previousMonitor, previousDpi != _dpi);
            int refresh = _frameRate > 0 ? 0 : MonitorHelper.GetRefreshRateForMonitor(handle);
            _schedule.Period = FrameSchedule.FramePeriod(_frameRate, refresh);
        }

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
                    (state.Clip.HasValue ? _previewTaps : _desktopTaps).Clear();
                    if (state.Ring == null) Cancel(key);
                    else Release(key, point, now, foreground);
                    continue;
                }
                bool hold = state.WantsHold(point, now);
                if (state.Dragged) (state.Clip.HasValue ? _previewTaps : _desktopTaps).Clear();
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
                    state.Ring.MoveHold(point, _dpi, state.Style.Size, now, _scene?.DisplayClip(point));
                }
            }
        }

        private void Wake()
        {
            if (_stopped) return;
            var now = Now;
            if (_schedule.Request(now)) ArmTimer(_schedule.Due > now);
        }

        private void IdleUntil(double due)
        {
            _schedule.Due = due;
            ArmTimer(false);
        }

        private void ArmTimer(bool animating)
        {
            if (_schedule.Due == 0) _timer.Idle();
            else _timer.Arm(_schedule.Due - Now, _schedule.Period, animating);
        }

        private bool TickRings(double now, out double deadline)
        {
            deadline = double.PositiveInfinity;
            bool animating = false;
            for (int i = _rings.Count - 1; i >= 0; i--)
            {
                var ring = _rings[i];
                ring.Tick(now);
                animating |= ring.NeedsFrame;
                if (!ring.IsIdle) continue;
                if (now - ring.LastUse < 5)
                    deadline = Math.Min(deadline, ring.LastUse + 5);
                else if (_rings.Count > 1)
                {
                    // Keep one transparent surface warm to avoid showing a new window over a game.
                    ring.Dispose();
                    _rings.RemoveAt(i);
                }
            }
            return animating;
        }

        private double NextCheck(double now, double deadline)
        {
            if (_trail?.RestorePending == true) deadline = Math.Min(deadline, now + .04);
            bool appHover = _scene is { Active: true, AppHover: true };
            _tracksMovement = _previewDot != null || _dot != null || appHover;
            // Recheck stationary pointers without keeping an animation timer alive.
            if (_trail?.HasLanding == true || appHover || (_dot != null && _scene?.WatchForeground == true))
                deadline = Math.Min(deadline, now + .1);
            _holdTracking = _presses.Count != 0;
            if (!_holdTracking) return deadline;
            deadline = Math.Min(deadline, _nextWatchdog);
            foreach (var press in _presses.Values)
                if (press.Style.Hold && (press.Ring == null || press.Ring.IsPress) && !press.TextSelection)
                    deadline = Math.Min(deadline, press.Started + MouseButtonState.HoldSeconds);
            return deadline;
        }

        private void OnFrame()
        {
            var now = Now;
            if (_stopped || _schedule.Due == 0) return;
            if (!_schedule.TryBegin(now, out double scheduled))
            {
                ArmTimer(scheduled - now <= _schedule.Period);
                return;
            }
            Interlocked.Exchange(ref _moveQueued, 0);
            var sample = Diagnostics.Active;
            var start = now;
            try
            {
                var foreground = SilenceChecker.GetForegroundWindowHandle();
                SelectScene(foreground);
                if (_previewWindow != IntPtr.Zero && foreground != _previewWindow)
                    StopRings(true);
                TrackWindowDrag(foreground, now);

                // Drain the hook before reading the tip. Events newer than the snapshot
                // belong to the next frame, never to a path with an older tip.
                Span<TrailSample> samples = stackalloc TrailSample[TrailSamples.Capacity];
                int count = _trackTrail ? _samples.Take(samples) : 0;
                if (count > 0 && sample != null) sample.Input(Now - samples[count - 1].Time);
                var drag = _drag;
                if ((drag == null || !drag.TryTake(Now, out var point)) && !GetCursorPos(out point))
                {
                    Clear();
                    IdleUntil(_trail?.RestorePending == true ? now + .04 : _dot != null ? now + .25 : 0);
                    return;
                }
                bool preview = foreground == _previewWindow && AtPreview(point);
                string blocked = _scene?.BlockReason(foreground, point);
                bool silent = blocked != null;
                if (silent) StopRings(false);
                if (_scrolling && (_wheel.Clip.HasValue != preview || (!preview && silent))) StopScroll();
                UpdateMonitor(point, now);
                if (drag != null || _trackTrail) now = Now;
                ProcessPresses(point, foreground, now, drag != null);
                if (_scrolling)
                {
                    _wheel.DisplayClip = preview ? null : _scene?.DisplayClip(point);
                    _scrolling = _wheel.RenderFrame(point.X, point.Y, now);
                }
                bool trailActive = RenderTrail(samples[..count], point, preview, silent, now, foreground);
                bool animate = trailActive || _scrolling;
                animate |= RenderDot(point, preview, silent, now);
                animate |= RenderCues(point, preview, blocked, now);
                bool ringsActive = TickRings(now, out double cleanup);
                double deadline = NextCheck(now, cleanup);
                animate |= ringsActive;
                bool syncTrail = trailActive && _frameRate == 0 && !_scrolling && !ringsActive
                    && _presses.Count == 0 && drag == null;
                if (syncTrail && now >= _nextTrailSync)
                {
                    _trailPacer = TrailFramePacer.Read();
                    _nextTrailSync = now + .5;
                }
                double end = Now;
                _schedule.Finish(scheduled, end, deadline, animate, _presses.Count != 0,
                    syncTrail ? _trailPacer : default);
                ArmTimer(animate);
                sample?.Frame(start, end, scheduled, _schedule.Period, animate);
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
            _beacon?.Clear();
            ClearBadge();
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
            AppLog.Error(LogEvent.EffectFailure, ex);
            Clear();
            IdleUntil(_trail?.RestorePending == true ? Now + .04 : 0);
            _tracksMovement = _dot != null || _previewDot != null;
        }

        public void Dispose()
        {
            Diagnostics.Dispose();
            _owner.Invoke(() =>
            {
                _stopped = true;
                _trail?.Clear();
                _timer.Dispose();
                IdleUntil(0);
                _wheel.Dispose();
                _beacon?.Dispose();
                _badge?.Dispose();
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
