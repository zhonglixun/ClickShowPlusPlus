using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using ClickShow.MouseHook;
using ClickShow.Utility;
using Command = ClickShow.Utility.SceneShortcuts.Command;

namespace ClickShow
{
    public partial class ShortcutEditor : UserControl
    {
        private Recorder _recorder;
        private string _value, _issue, _default;
        internal Command ActionKey { get; private set; }
        private Action<ShortcutEditor, string> _apply;
        internal bool Recording => _recorder != null;
        internal event Action<bool> RecordingChanged;

        public ShortcutEditor()
        {
            InitializeComponent();
            Edit.LostKeyboardFocus += (_, _) => Cancel();
            IsVisibleChanged += (_, _) => { if (!IsVisible) Cancel(); };
            SizeChanged += (_, e) =>
            {
                if (!e.WidthChanged) return;
                bool compact = e.NewSize.Width < 420;
                DockPanel.SetDock(Actions, compact ? Dock.Bottom : Dock.Right);
                Actions.Margin = compact ? new Thickness(0, 4, 0, 0) : new Thickness(8, 0, 0, 0);
            };
        }

        internal void Initialize(Command command, string defaultValue, Action<ShortcutEditor, string> apply)
        {
            ActionKey = command;
            _default = defaultValue;
            _apply = apply;
        }

        internal void Refresh(string value, string issue)
        {
            _value = value;
            _issue = issue;
            if (Recording) return;
            KeyText.Text = ShortcutChord.TryParse(value, out var chord) ? chord.ToString() : (string)FindResource("keyOff");
            Clear.IsEnabled = value != "";
            Reset.IsEnabled = value != _default;
            Reset.ToolTip = $"{FindResource("keyReset")} · {_default}";
            ShowIssue(issue);
        }

        internal void ShowIssue(string issue, string candidate = null)
        {
            Warning.Visibility = issue == null ? Visibility.Collapsed : Visibility.Visible;
            Retry.Visibility = issue is "keyUnavailable" or "keyFailed" ? Visibility.Visible : Visibility.Collapsed;
            Reason.Text = issue == null ? "" : (candidate == null ? "" : candidate + " · ") + (string)FindResource(issue);
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            if (Recording) { Cancel(); return; }
            if (!Edit.Focus() || Window.GetWindow(this) is not { IsActive: true } window) return;
            _recorder = new Recorder(this, new WindowInteropHelper(window).Handle);
            try { _recorder.Start(); }
            catch (InvalidOperationException) { /* GlobalHook reports registration failure by exception in Debug. */ }
            if (!_recorder.IsStarted)
            {
                _recorder = null;
                ShowIssue("keyRecordFailed");
                return;
            }
            RecordingChanged?.Invoke(true);
            Edit.SetResourceReference(BorderBrushProperty, "AccentControl");
            KeyText.SetResourceReference(TextBlock.TextProperty, "keyRecord");
            ShowIssue(null);
        }

        internal void Cancel()
        {
            if (!Recording) return;
            _recorder.Stop();
            _recorder = null;
            RecordingChanged?.Invoke(false);
            Edit.ClearValue(BorderBrushProperty);
            Refresh(_value, _issue);
        }

        private void Clear_Click(object sender, RoutedEventArgs e) => _apply(this, "");
        private void Reset_Click(object sender, RoutedEventArgs e) => _apply(this, _default);
        private void Retry_Click(object sender, RoutedEventArgs e) => _apply(this, null);

        private void Accept(ShortcutChord chord)
        {
            Cancel();
            if (chord.Key == 0x1B) return;
            if (chord.Modifiers == ModifierKeys.None && chord.Key is 0x08 or 0x2E)
                _apply(this, "");
            else if (chord.Valid) _apply(this, chord.ToString());
            else ShowIssue("keyInvalid");
        }

        // A registered shortcut can bypass WPF KeyDown or launch the other app. Intercept
        // one chord only while its edit button has foreground focus, and commit on release.
        private sealed class Recorder : GlobalHook
        {
            private readonly ShortcutEditor _editor;
            private readonly IntPtr _window;
            private ShortcutChord _pending;

            internal Recorder(ShortcutEditor editor, IntPtr window)
            {
                HookType = HookType.WH_KEYBOARD_LL;
                _editor = editor;
                _window = window;
            }

            protected override IntPtr HookCallbackProcedure(int code, IntPtr message, IntPtr data)
            {
                if (code == 0 && IsStarted && _editor.Edit.IsKeyboardFocused
                    && _window == SilenceChecker.GetForegroundWindowHandle())
                {
                    int key = Marshal.ReadInt32(data);
                    bool down = (int)message is NativeMethods.WM_KEYDOWN or NativeMethods.WM_SYSKEYDOWN;
                    if (down && key == 0x1B)
                    {
                        _editor.Dispatcher.InvokeAsync(() => { if (_editor._recorder == this) _editor.Cancel(); });
                        return (IntPtr)1;
                    }
                    if (key != 0x09 && !SideButtonTrigger.IsModifier(key))
                    {
                        if (down && _pending.Key == 0)
                        {
                            // The modifier keys precede this main key; do not query the main key's async state.
                            var mods = (CursorHelper.KeyDown(0x11) ? ModifierKeys.Control : 0)
                                | (CursorHelper.KeyDown(0x12) ? ModifierKeys.Alt : 0)
                                | (CursorHelper.KeyDown(0x10) ? ModifierKeys.Shift : 0)
                                | (CursorHelper.KeyDown(0x5B) || CursorHelper.KeyDown(0x5C) ? ModifierKeys.Windows : 0);
                            _pending = new(mods, key);
                            if (_pending.Valid)
                                _editor.Dispatcher.InvokeAsync(() =>
                                {
                                    if (_editor._recorder == this) _editor.KeyText.Text = _pending.ToString();
                                });
                        }
                        if (!down && key == _pending.Key)
                            _editor.Dispatcher.InvokeAsync(() =>
                            {
                                if (_editor._recorder == this) _editor.Accept(_pending);
                            });
                        if (down || key == _pending.Key) return (IntPtr)1;
                    }
                }
                return NativeMethods.CallNextHookEx(HandleToHook, code, message, data);
            }
        }
    }
}
