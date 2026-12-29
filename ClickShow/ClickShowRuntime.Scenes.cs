using System;
using System.Diagnostics;
using System.Windows.Threading;
using ClickShow.MouseHook;
using ClickShow.Settings;
using ClickShow.Utility;
using Cursor = System.Windows.Forms.Cursor;
using Keys = System.Windows.Forms.Keys;
using MouseButtons = System.Windows.Forms.MouseButtons;

namespace ClickShow
{
    public sealed partial class ClickShowRuntime
    {
        private SceneShortcuts _shortcuts;
        private ControlDoubleTap _controlTaps;
        private MouseShake _shake;
        private volatile bool _recordingShortcut;
        private DispatcherTimer _muteTimer;
        private Process _muteTarget;
        private bool _desktopEnabled = true, _presenting;
        private bool _previewUsesSideButtons;

        // These are session overrides, not edits to the user's saved preferences.
        internal bool Muted => _muteTimer != null;
        internal string ShortcutIssue(SceneShortcuts.Command command) => _shortcuts?.Issue(command);
        internal void RetryShortcut(SceneShortcuts.Command command) => _shortcuts?.Apply(_setting, command);
        internal event EventHandler SceneChanged;
        internal bool DesktopEnabled
        {
            get => _desktopEnabled;
            set
            {
                if (_desktopEnabled == value) return;
                _desktopEnabled = value;
                UpdateScene();
            }
        }

        internal bool Presenting
        {
            get => _presenting;
            set
            {
                if (_presenting == value) return;
                _presenting = value;
                UpdateScene();
            }
        }

        internal string SceneStatus => !DesktopEnabled ? "statusOff" : !HookStarted ? "statusHook"
            : Muted ? "statusMuted" : _effects.Configured?.Describe(
                SilenceChecker.GetForegroundWindowHandle(), Cursor.Position, TrayPauseRipples) ?? "statusReady";

        private void ConfigureEffects() =>
            _effects?.Configure(_setting, TrayPauseRipples, DesktopEnabled, Presenting, Muted);

        // The settings preview still works with desktop effects off. Only a visible
        // preview that can show a side-button ripple needs remapped mouse chords.
        internal void SetPreview(IntPtr window, System.Drawing.Rectangle bounds, EffectStyle style)
        {
            if (_disposed) return;
            _effects?.SetPreview(window, bounds, style);
            bool needed = style != null && (style.TryColor(MouseButtons.XButton1, out _)
                || style.TryColor(MouseButtons.XButton2, out _));
            if (needed == _previewUsesSideButtons) return;
            _previewUsesSideButtons = needed;
            if (_effects?.Configured is { Active: false }) _input?.Invoke(RefreshRawInput);
        }

        private void RefreshRawInput() =>
            _rawSideButtons?.SetEnabled(_effects.Configured?.Active == true || _previewUsesSideButtons);

        private void UpdateScene()
        {
            if (_disposed) return;
            ConfigureEffects();
            _input?.Invoke(ConfigureFocusInput);
            RefreshTrayTooltip();
            if (_menuOpen) RefreshTrayMenuState();
            SceneChanged?.Invoke(this, EventArgs.Empty);
        }

        // Both gesture detectors live on the input thread, not on the UI or render thread.
        private void ConfigureFocusInput()
        {
            var mode = _effects.Configured?.FocusMode;
            _controlTaps = mode switch
            {
                FocusActivation.LeftCtrl => new(Keys.LControlKey),
                FocusActivation.RightCtrl => new(Keys.RControlKey),
                _ => null
            };
            _rawSideButtons.ControlInput = _controlTaps == null ? null : OnControlInput;
            RefreshRawInput();
            _shake = mode == FocusActivation.Shake ? new MouseShake() : null;
            RefreshMouseTracking();
        }

        private void RefreshMouseTracking()
        {
            if (_mouseHook != null) _mouseHook.TrackMouseMove = _shake != null || _effects.WantsMotionEvents;
        }

        private void InterruptGestures()
        {
            _controlTaps?.Interrupt();
            _shake?.Interrupt();
        }

        internal void SetRecordingShortcut(bool recording)
        {
            _recordingShortcut = recording;
            if (recording) _input?.Post(InterruptGestures);
        }

        private bool InputBlocked => _menuOpen || _captureArmed || _recordingShortcut || _rawSideButtons?.IsCapturing == true;

        private bool MouseHeld => _sideButtonDownSource[0] != 0 || _sideButtonDownSource[1] != 0
            || CursorHelper.KeyDown((int)Keys.LButton) || CursorHelper.KeyDown((int)Keys.RButton)
            || CursorHelper.KeyDown((int)Keys.MButton) || CursorHelper.KeyDown((int)Keys.XButton1)
            || CursorHelper.KeyDown((int)Keys.XButton2);

        private void OnControlInput(Keys key, bool down, IntPtr keyboard)
        {
            if (key == Keys.None || InputBlocked)
            {
                _controlTaps.Interrupt();
                return;
            }
            var other = key == Keys.LControlKey ? Keys.RControlKey : Keys.LControlKey;
            bool modified = (CursorHelper.Modifiers() & ~Keys.Control) != 0 || CursorHelper.KeyDown((int)other) || MouseHeld;
            if (_controlTaps.Input(key, down, Environment.TickCount64, modified, keyboard)) _effects.Focus();
        }

        private void OnShortcut(SceneShortcuts.Command command, int key)
        {
            if (_disposed || InputBlocked) return;
            switch (command)
            {
                case SceneShortcuts.Command.Toggle: DesktopEnabled = !DesktopEnabled; break;
                case SceneShortcuts.Command.Present: Presenting = !Presenting; break;
                case SceneShortcuts.Command.Focus: _effects?.Focus(key); break;
            }
        }

        internal void MuteFor(int minutes)
        {
            if (minutes is not (10 or 30)) throw new ArgumentOutOfRangeException(nameof(minutes));
            StartMute(TimeSpan.FromMinutes(minutes), null);
        }

        internal bool MuteUntilExit(int id, long started)
        {
            if (id == Environment.ProcessId) return false;
            Process target = null;
            try
            {
                target = Process.GetProcessById(id);
                if (target.HasExited || target.StartTime.ToUniversalTime().Ticks != started) return false;
                StartMute(TimeSpan.FromSeconds(1), target);
                return true;
            }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                return false;
            }
            finally
            {
                if (!ReferenceEquals(target, _muteTarget)) target?.Dispose();
            }
        }

        private void StartMute(TimeSpan interval, Process target)
        {
            EndMute();
            _muteTarget = target;
            _muteTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = interval };
            _muteTimer.Tick += OnMuteTick;
            _muteTimer.Start();
            UpdateScene();
        }

        private void OnMuteTick(object sender, EventArgs e)
        {
            try
            {
                if (_muteTarget?.HasExited == false) return;
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                AppLog.Warn(LogEvent.MuteTargetLost);
            }
            ResumeEffects();
        }

        private void EndMute()
        {
            if (_muteTimer == null) return;
            _muteTimer.Stop();
            _muteTimer.Tick -= OnMuteTick;
            _muteTimer = null;
            _muteTarget?.Dispose();
            _muteTarget = null;
        }

        internal void ResumeEffects()
        {
            EndMute();
            UpdateScene();
        }
    }
}
