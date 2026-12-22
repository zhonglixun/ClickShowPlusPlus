using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace ClickShow.Utility
{
    // The normal cursor is never replaced. A second, windowless entry point can
    // restore visibility even if the renderer stops dispatching or the app crashes.
    internal static class AppEntry
    {
        [STAThread]
        public static void Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--comet-guard")
            {
                if (args.Length == 3 && int.TryParse(args[1], out var pid)
                    && Guid.TryParseExact(args[2], "N", out var key))
                    CursorLease.Watch(pid, key);
                return;
            }
            var app = new App();
            app.InitializeComponent();
            app.Run();
        }
    }

    internal sealed class CursorLease : IDisposable
    {
        private readonly EventWaitHandle _ready, _armed, _pulse, _stop;
        private readonly Process _guard;
        private bool _initialized;
        private CursorHandoff _handoff;
        private const int TimeoutMs = 180;

        private static string Name(Guid key) => @"Local\ClickShow.Comet." + key.ToString("N");

        public CursorLease()
        {
            if (Assembly.GetEntryAssembly() != typeof(App).Assembly || !Environment.Is64BitProcess) return;
            try
            {
                var key = Guid.NewGuid();
                var name = Name(key);
                _ready = new EventWaitHandle(false, EventResetMode.ManualReset, name + ".ready");
                _armed = new EventWaitHandle(false, EventResetMode.ManualReset, name + ".armed");
                _pulse = new EventWaitHandle(false, EventResetMode.AutoReset, name + ".pulse");
                _stop = new EventWaitHandle(false, EventResetMode.ManualReset, name + ".stop");
                _guard = Process.Start(new ProcessStartInfo(Environment.ProcessPath)
                {
                    UseShellExecute = false, CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    ArgumentList = { "--comet-guard", Environment.ProcessId.ToString(), key.ToString("N") }
                });
                _initialized = MagInitialize();
                if (_initialized)
                    _handoff = new CursorHandoff(_armed, _pulse, _ready, _stop, MagShowSystemCursor);
            }
            catch (Exception ex)
            {
                AppLog.Warn("Cursor guard unavailable. Keeping the native pointer.", ex);
            }
        }

        internal bool Ready => _initialized && _guard != null && _ready.WaitOne(0)
            && !_handoff.Retired && !_guard.HasExited;

        // Call only AFTER publishing the corresponding visible replacement frame.
        internal bool CommitFrame()
        {
            if (!Ready)
            {
                Restore();
                return false;
            }
            if (!_handoff.Hidden && MagGetFullscreenTransform(out float zoom, out _, out _) && zoom > 1.001f)
                return false;
            return _handoff.Commit(Environment.TickCount64);
        }

        public bool Restore() => _handoff?.Restore() ?? true;

        public void Dispose()
        {
            Restore();
            _handoff = null;
            _stop?.Set();
            if (_initialized) MagUninitialize();
            _initialized = false;
            _guard?.Dispose();
            _ready?.Dispose();
            _armed?.Dispose();
            _pulse?.Dispose();
            _stop?.Dispose();
        }

        internal static void Watch(int pid, Guid key)
        {
            try
            {
                string name = Name(key);
                using var armed = EventWaitHandle.OpenExisting(name + ".armed");
                using var ready = EventWaitHandle.OpenExisting(name + ".ready");
                using var pulse = EventWaitHandle.OpenExisting(name + ".pulse");
                using var stop = EventWaitHandle.OpenExisting(name + ".stop");
                using var parent = Process.GetProcessById(pid);
                if (parent.SessionId != Process.GetCurrentProcess().SessionId || !MagInitialize()) return;
                try
                {
                    using var exited = new EventWaitHandle(false, EventResetMode.ManualReset)
                    {
                        SafeWaitHandle = new SafeWaitHandle(parent.Handle, ownsHandle: false)
                    };
                    WatchVisibility(exited, stop, pulse, armed, ready, () => MagShowSystemCursor(true), TimeoutMs);
                }
                finally
                {
                    MagUninitialize();
                }
            }
            catch (Exception ex) when (ex is WaitHandleCannotBeOpenedException or ArgumentException
                or InvalidOperationException or UnauthorizedAccessException or System.ComponentModel.Win32Exception
                or DllNotFoundException or EntryPointNotFoundException)
            {
                // Parent already exited or this desktop does not support magnification.
            }
        }

        internal static void WatchVisibility(WaitHandle exited, WaitHandle stop, WaitHandle pulse,
            EventWaitHandle armed, EventWaitHandle ready, Func<bool> show, int timeout)
        {
            var signals = new[] { exited, stop, pulse };
            try
            {
                while (true)
                {
                    ready.Set();
                    int signal = WaitHandle.WaitAny(signals, armed.WaitOne(0) ? timeout : Timeout.Infinite);
                    if (signal == 2) continue;
                    if (signal != WaitHandle.WaitTimeout) return;
                    if (!armed.WaitOne(0)) continue;
                    ready.Reset();
                    RestoreOutstanding(armed, show);
                }
            }
            finally
            {
                ready.Reset();
                RestoreOutstanding(armed, show);
            }
        }

        private static void RestoreOutstanding(EventWaitHandle armed, Func<bool> show)
        {
            // The input desktop can remain inaccessible until unlock. Never disarm on failure.
            int delay = 20;
            while (armed.WaitOne(0))
            {
                if (show()) { armed.Reset(); break; }
                Thread.Sleep(delay);
                delay = Math.Min(1000, delay * 2);
            }
        }

        [DllImport("Magnification.dll")] private static extern bool MagInitialize();
        [DllImport("Magnification.dll")] private static extern bool MagUninitialize();
        [DllImport("Magnification.dll")] private static extern bool MagShowSystemCursor(bool show);
        [DllImport("Magnification.dll")] private static extern bool MagGetFullscreenTransform(
            out float magnification, out int x, out int y);
    }

    // The guard's event is a recovery request, not proof of cursor visibility.
    // A suspended render thread may resume its hide call *after* the guard has
    // already shown the cursor and cleared the request.
    internal sealed class CursorHandoff
    {
        private readonly EventWaitHandle _armed, _pulse, _ready, _stop;
        private readonly Func<bool, bool> _show;
        private long _heartbeat;

        internal bool Hidden { get; private set; }
        internal bool Retired { get; private set; }

        internal CursorHandoff(EventWaitHandle armed, EventWaitHandle pulse,
            EventWaitHandle ready, EventWaitHandle stop, Func<bool, bool> show)
        {
            _armed = armed;
            _pulse = pulse;
            _ready = ready;
            _stop = stop;
            _show = show;
        }

        internal bool Commit(long now)
        {
            if (Retired || !_ready.WaitOne(0) || (Hidden && !_armed.WaitOne(0)))
            {
                Restore();
                return false;
            }
            if (Hidden)
            {
                if (now - _heartbeat >= 40)
                {
                    _pulse.Set();
                    _heartbeat = now;
                }
                return true;
            }

            _armed.Set();
            _pulse.Set();
            _heartbeat = now;
            if (!_show(false))
            {
                _armed.Reset();
                _pulse.Set();
                return false;
            }
            Hidden = true;
            if (!_ready.WaitOne(0) || !_armed.WaitOne(0))
            {
                Restore();
                return false;
            }
            return true;
        }

        internal bool Restore()
        {
            if (!Hidden) return true;
            // Always balance our hide locally, even if the watchdog raced it.
            if (!_show(true))
            {
                if (!Retired)
                {
                    Retired = true;
                    _armed.Set();
                    _ready.Reset();
                    _stop.Set();
                }
                return false;
            }
            Hidden = false;
            _armed.Reset();
            _pulse.Set();
            return true;
        }
    }
}
