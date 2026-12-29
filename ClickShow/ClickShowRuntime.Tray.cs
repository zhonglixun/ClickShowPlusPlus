using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using ClickShow.Utility;
using Hardcodet.Wpf.TaskbarNotification;
using Point = System.Drawing.Point;

namespace ClickShow
{
    public sealed partial class ClickShowRuntime
    {
        private const int MaxNotifyIconTextLength = 127;
        private TaskbarIcon _taskbarIcon;
        private ContextMenu _trayMenu;
        private MenuItem _openSettingsMenuItem;
        private MenuItem _pauseMenuItem;
        private MenuItem _hoverDotMenuItem;
        private MenuItem _exitMenuItem;
        private MenuItem _updateMenuItem;
        private Separator _updateMenuSeparator;
        private bool _trayPauseRipples;
        private MenuItem _desktopItem, _presentItem, _resumeItem;
        private long _nextTrayCheck;
        private volatile bool _menuOpen;

        public TaskbarIcon TaskbarIcon => _taskbarIcon;

        public bool TrayPauseRipples
        {
            get => _trayPauseRipples;
            set
            {
                if (_trayPauseRipples == value)
                {
                    return;
                }
                _trayPauseRipples = value;
                ConfigureEffects();
                RipplePauseChanged?.Invoke(this, EventArgs.Empty);
                RefreshTrayTooltip();
            }
        }

        public event EventHandler RipplePauseChanged;

        public event EventHandler ShowSettingsRequested;

        public event EventHandler ShowUpdateSettingsRequested;

        public event EventHandler ExitRequested;

        private EffectStyle TrayAppearance =>
            _effects?.Configured?.ForWindow(SilenceChecker.GetForegroundWindowHandle());

        private bool HandleTrayPress(Point point)
        {
            if (_menuOpen)
            {
                var location = point;
                _ui.InvokeAsync(() =>
                {
                    if (_menuOpen && !IsPointInsideTrayMenu(location)) _trayMenu.IsOpen = false;
                });
                return true;
            }
            return false;
        }

        public bool IsTrayMenuOpen => _trayMenu?.IsOpen == true;

        public bool IsPointInsideTrayMenu(Point screenPoint)
        {
            if (_trayMenu == null
                || PresentationSource.FromVisual(_trayMenu) is not HwndSource source)
            {
                return false;
            }
            if (!GetWindowRect(source.Handle, out var rect))
            {
                return false;
            }
            return screenPoint.X >= rect.Left
                && screenPoint.X <= rect.Right
                && screenPoint.Y >= rect.Top
                && screenPoint.Y <= rect.Bottom;
        }

        private void CreateTrayMenu()
        {
            _trayMenu = new ContextMenu
            {
                StaysOpen = false
            };

            _updateMenuItem = new MenuItem
            {
                Visibility = Visibility.Collapsed
            };
            _updateMenuItem.Click += (_, _) => ShowUpdateSettingsRequested?.Invoke(this, EventArgs.Empty);
            _updateMenuSeparator = new Separator
            {
                Visibility = Visibility.Collapsed
            };
            _openSettingsMenuItem = new MenuItem
            {
                Header = L("trayOpenSettings")
            };
            _openSettingsMenuItem.Click += (_, _) =>
                ShowSettingsRequested?.Invoke(this, EventArgs.Empty);
            _pauseMenuItem = new MenuItem
            {
                Header = L("showRipples"),
                IsCheckable = true,
                IsChecked = true
            };
            _pauseMenuItem.Click += (_, _) => TrayPauseRipples = !_pauseMenuItem.IsChecked;
            _hoverDotMenuItem = new MenuItem
            {
                Header = L("secHoverDot"),
                IsCheckable = true,
                IsChecked = Setting?.ActiveAppearance.EnableHoverDot == true
            };
            _hoverDotMenuItem.Click += (_, _) =>
            {
                if (Setting != null)
                {
                    Setting.ActiveAppearance.EnableHoverDot = _hoverDotMenuItem.IsChecked;
                }
                RefreshTrayTooltip();
            };
            _exitMenuItem = new MenuItem
            {
                Header = L("trayExit")
            };
            _exitMenuItem.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);

            _trayMenu.Items.Add(_updateMenuItem);
            _trayMenu.Items.Add(_updateMenuSeparator);
            _trayMenu.Items.Add(_openSettingsMenuItem);
            AddSceneMenuItems();
            _trayMenu.Items.Add(_pauseMenuItem);
            _trayMenu.Items.Add(_hoverDotMenuItem);
            _trayMenu.Items.Add(new Separator());
            _trayMenu.Items.Add(_exitMenuItem);
            _trayMenu.Opened += (_, _) =>
            {
                _menuOpen = true;
                CancelInput();
                RefreshTrayMenuState();
            };
            _trayMenu.Closed += (_, _) => _menuOpen = false;
        }

        private void CreateTaskbarIcon()
        {
            CreateTrayMenu();
            _taskbarIcon = new TaskbarIcon
            {
                ContextMenu = _trayMenu,
                MenuActivation = PopupActivationMode.RightClick,
                ToolTipText = "ClickShow++"
            };
            using (var iconStream = System.Windows.Application.GetResourceStream(
                       new Uri(
                           $"pack://application:,,,/{System.Reflection.Assembly.GetEntryAssembly().GetName().Name};component/clickshow.ico")).Stream)
            {
                _taskbarIcon.Icon = new System.Drawing.Icon(iconStream);
            }
            _taskbarIcon.TrayLeftMouseUp += (_, _) =>
                System.Windows.Application.Current.Dispatcher.InvokeAsync(
                    () => ShowSettingsRequested?.Invoke(this, EventArgs.Empty));
            _taskbarIcon.TrayMouseMove += (_, _) =>
            {
                if (Environment.TickCount64 < _nextTrayCheck) return;
                _nextTrayCheck = Environment.TickCount64 + 300;
                RefreshTrayTooltip();
            };
            RefreshTrayTooltip();
        }

        private void RefreshTrayMenuState()
        {
            if (_taskbarIcon == null || _pauseMenuItem == null)
            {
                return;
            }
            _openSettingsMenuItem.Header = L("trayOpenSettings");
            RefreshSceneMenu();
            _pauseMenuItem.Header = L("showRipples");
            _hoverDotMenuItem.Header = L("secHoverDot");
            _exitMenuItem.Header = L("trayExit");
            _pauseMenuItem.IsEnabled = HookStarted;
            _pauseMenuItem.IsChecked = !TrayPauseRipples;
            var appearance = TrayAppearance;
            _hoverDotMenuItem.IsEnabled = HookStarted && !Presenting && appearance == _effects?.Configured?.Default;
            _hoverDotMenuItem.IsChecked = appearance?.Hover == true;
            _updateMenuItem.Visibility = AvailableUpdateVersion == null
                ? Visibility.Collapsed
                : Visibility.Visible;
            _updateMenuSeparator.Visibility = _updateMenuItem.Visibility;
            if (AvailableUpdateVersion != null)
            {
                _updateMenuItem.Header = string.Format(
                    L("updateFound"),
                    AvailableUpdateTag);
            }
        }

        public void RefreshTrayTooltip()
        {
            if (_taskbarIcon == null)
            {
                return;
            }

            var appearance = TrayAppearance;
            var status = SceneStatus;
            var hookReady = status is "statusReady" or "statusProfile" or "presentMode" or "statusPaused";
            var rippleOn = hookReady
                && !TrayPauseRipples
                && appearance?.HasRipples == true;
            var hoverDotOn = hookReady && appearance?.Hover == true;
            var newline = Environment.NewLine;
            var text = "ClickShow++"
                + newline + L(status)
                + newline + L("secRipple") + ": " + L(rippleOn ? "trayStateOn" : "trayStateOff")
                + newline + L("secHoverDot") + ": " + L(hoverDotOn ? "trayStateOn" : "trayStateOff");
            text = LimitTrayText(text);
            if (_taskbarIcon.ToolTipText != text) _taskbarIcon.ToolTipText = text;
        }

        internal static string LimitTrayText(string text)
        {
            if (text.Length > MaxNotifyIconTextLength)
            {
                var length = MaxNotifyIconTextLength - 1;
                if (char.IsHighSurrogate(text[length - 1]))
                {
                    length--;
                }
                text = text.Substring(0, length).TrimEnd() + "…";
            }
            return text;
        }

        private void AddSceneMenuItems()
        {
            _desktopItem = new MenuItem { IsCheckable = true };
            _desktopItem.Click += (_, _) => DesktopEnabled = _desktopItem.IsChecked;
            _presentItem = new MenuItem { IsCheckable = true };
            _presentItem.Click += (_, _) => Presenting = _presentItem.IsChecked;
            _resumeItem = new MenuItem();
            _resumeItem.Click += (_, _) => ResumeEffects();
            _trayMenu.Items.Add(_desktopItem);
            _trayMenu.Items.Add(_presentItem);
            _trayMenu.Items.Add(_resumeItem);
        }

        private void RefreshSceneMenu()
        {
            _desktopItem.Header = L("allEffects");
            _desktopItem.IsChecked = DesktopEnabled;
            _presentItem.Header = L("presentMode");
            _presentItem.IsChecked = Presenting;
            _resumeItem.Header = L("muteResume");
            _resumeItem.Visibility = Muted ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out NativeRect rect);
    }
}
