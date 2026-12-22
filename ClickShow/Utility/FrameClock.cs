using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace ClickShow.Utility
{
    // Each frame arms exactly one deadline. No busy-waiting or periodic timer when idle.
    internal sealed class FrameClock : IDisposable
    {
        private const uint HighResolution = 0x2;
        private const uint TimerRights = 0x00100002; // SYNCHRONIZE | TIMER_MODIFY_STATE
        private readonly Action _callback;
        private readonly Timer _standard;
        private readonly WaitHandle _timer;
        private readonly RegisteredWaitHandle _wait;
        private volatile bool _disposed;
        private bool _failed;
        private bool _native, _periodRequested;

        private sealed class TimerHandle : WaitHandle
        {
            internal TimerHandle(SafeWaitHandle handle) => SafeWaitHandle = handle;
        }

        public FrameClock(Action callback)
        {
            _callback = callback;
            _standard = new Timer(_ => Signal(), null, Timeout.Infinite, Timeout.Infinite);
            var handle = CreateWaitableTimerExW(IntPtr.Zero, null, HighResolution, TimerRights);
            if (handle.IsInvalid)
            {
                handle.Dispose();
                return;
            }
            _timer = new TimerHandle(handle);
            _wait = ThreadPool.RegisterWaitForSingleObject(_timer, (_, _) => Signal(), null,
                Timeout.Infinite, executeOnlyOnce: false);
        }

        private void Signal()
        {
            if (!_disposed) _callback();
        }

        internal static bool UseNativeClock(double period) => period < 1.0 / 120;

        private void SetPrecision(bool value)
        {
            if (value == _periodRequested) return;
            if (value) _periodRequested = timeBeginPeriod(1) == 0;
            else
            {
                timeEndPeriod(1);
                _periodRequested = false;
            }
        }

        internal void Arm(double seconds, double period, bool animating)
        {
            if (_disposed) return;
            // Use the established managed clock up to 120 Hz. Only shorter refresh
            // intervals warrant a separate wait registration and sub-millisecond deadlines.
            if (UseNativeClock(period) && _timer != null && !_failed)
            {
                if (!_native)
                {
                    _standard.Change(Timeout.Infinite, Timeout.Infinite);
                    SetPrecision(false);
                    _native = true;
                }
                // Negative values are relative deadlines in 100 ns units.
                long delay = -Math.Max(1L, (long)Math.Round(seconds * TimeSpan.TicksPerSecond));
                if (SetWaitableTimer(_timer.SafeWaitHandle, ref delay, 0, IntPtr.Zero, IntPtr.Zero, false))
                    return;
                _failed = true;
                AppLog.Warn("Falling back to the managed frame timer: " + Marshal.GetLastWin32Error());
            }
            if (_native)
            {
                CancelWaitableTimer(_timer.SafeWaitHandle);
                _native = false;
            }
            SetPrecision(animating);
            _standard.Change(Math.Max(0, (int)Math.Round(seconds * 1000)), Timeout.Infinite);
        }

        internal void Idle() => SetPrecision(false);

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _wait?.Unregister(null);
            _timer?.Dispose();
            _standard.Dispose();
            Idle();
        }

        [DllImport("winmm.dll")] private static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")] private static extern uint timeEndPeriod(uint ms);
        [DllImport("kernel32.dll")] private static extern bool CancelWaitableTimer(SafeWaitHandle timer);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        private static extern SafeWaitHandle CreateWaitableTimerExW(IntPtr attributes, string name, uint flags, uint access);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetWaitableTimer(SafeWaitHandle timer, ref long due, int period,
            IntPtr completion, IntPtr context, bool resume);
    }
}
