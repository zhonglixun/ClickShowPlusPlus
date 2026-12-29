using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace ClickShow.Utility
{
    internal sealed record PerformanceSnapshot(
        DateTime Started, long DurationMs, bool Recording, int Frames, int? TargetFps, double? ActiveFps,
        double? MeanRenderMs, double? PeakRenderMs, int OverBudget, double? PeakScheduleDelayMs,
        double? MeanInputQueueMs, double? PeakInputQueueMs, int DisplayChanges, int DpiChanges,
        int OverlaysCreated, int OverlaysDestroyed, long PeakWorkingSetBytes, uint PeakGdiObjects, uint PeakUserObjects);

    // The renderer only accumulates numbers. There is no list of samples or per-input timeline.
    internal sealed class PerformanceSample
    {
        private readonly DateTime _started = DateTime.Now;
        private readonly long _start = Environment.TickCount64;
        private readonly int _created = NativeLayeredWindow.Created, _destroyed = NativeLayeredWindow.Destroyed;
        private int _frames, _overBudget, _intervals, _inputs, _displays, _dpiChanges;
        private double _period, _render, _maxRender, _delay, _input, _maxInput, _previous, _elapsed;
        private long _memory;
        private uint _gdi, _user;
        internal long ElapsedMs => Environment.TickCount64 - _start;

        internal void Frame(double start, double end, double due, double period, bool animating)
        {
            lock (this)
            {
                _frames++;
                _period = period;
                double duration = end - start;
                _render += duration;
                _maxRender = Math.Max(_maxRender, duration);
                _delay = Math.Max(_delay, start - due);
                if (duration > period) _overBudget++;
                // A click after an idle gap is not a missed animation frame.
                if (_previous > 0 && start > _previous)
                {
                    _intervals++;
                    _elapsed += start - _previous;
                }
                _previous = animating ? start : 0;
            }
        }

        internal void Input(double seconds)
        {
            lock (this)
            {
                _inputs++;
                _input += seconds;
                _maxInput = Math.Max(_maxInput, seconds);
            }
        }

        internal void MonitorChanged(bool display, bool dpi)
        {
            lock (this)
            {
                if (display) _displays++;
                if (dpi) _dpiChanges++;
            }
        }

        [DllImport("user32.dll")] private static extern uint GetGuiResources(IntPtr process, uint flags);

        internal PerformanceSnapshot Snapshot(bool recording)
        {
            // Run outside the render lock, never on the hook or frame path.
            try
            {
                using var process = Process.GetCurrentProcess();
                _memory = Math.Max(_memory, process.WorkingSet64);
                _gdi = Math.Max(_gdi, GetGuiResources(process.Handle, 0));
                _user = Math.Max(_user, GetGuiResources(process.Handle, 1));
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { }
            static double? Ms(double sum, int count) => count == 0 ? null : Math.Round(sum * 1000 / count, 3);
            lock (this)
            {
                return new(_started, Math.Min(ElapsedMs, DiagnosticMonitor.LimitMs), recording,
                    _frames, _period > 0 ? (int)Math.Round(1 / _period) : null,
                    _elapsed == 0 ? null : Math.Round(_intervals / _elapsed, 1),
                    Ms(_render, _frames), _frames == 0 ? null : Ms(_maxRender, 1), _overBudget,
                    _frames == 0 ? null : Ms(_delay, 1), Ms(_input, _inputs), _inputs == 0 ? null : Ms(_maxInput, 1),
                    _displays, _dpiChanges, NativeLayeredWindow.Created - _created, NativeLayeredWindow.Destroyed - _destroyed,
                    _memory, _gdi, _user);
            }
        }
    }

    // Lives with the runtime, not the settings window. Even if the UI hangs or closes,
    // the thread pool can save a checkpoint and stop the recording.
    internal sealed class DiagnosticMonitor : IDisposable
    {
        internal const int LimitMs = 5 * 60 * 1000;
        private readonly object _gate = new();
        private volatile PerformanceSample _sample;
        private PerformanceSnapshot _last;
        private Timer _timer;
        internal event Action Changed;
        internal PerformanceSample Active => _sample is { ElapsedMs: < LimitMs } current ? current : null;
        internal PerformanceSnapshot Snapshot()
        {
            lock (_gate) return _sample?.Snapshot(Active != null) ?? _last;
        }

        internal void Start()
        {
            lock (_gate)
            {
                if (_sample != null) return;
                _sample = new PerformanceSample();
                _timer = new Timer(Tick, _sample, 10_000, 10_000);
                AppLog.Info(new(LogEvent.DiagnosticsStarted));
            }
            Changed?.Invoke();
        }

        private void Tick(object state)
        {
            lock (_gate)
            {
                if (_sample != state) return;
                if (Active != null)
                {
                    AppLog.Info(new(LogEvent.DiagnosticsSample) { Performance = _sample.Snapshot(true) });
                    long remaining = LimitMs - _sample.ElapsedMs;
                    if (remaining < 10_000) _timer.Change(Math.Max(1, remaining), Timeout.Infinite);
                    return;
                }
            }
            Stop((PerformanceSample)state);
        }

        internal void Stop(PerformanceSample expected = null)
        {
            lock (_gate)
            {
                var sample = _sample;
                if (sample == null || (expected != null && expected != sample)) return;
                _sample = null;
                _timer.Dispose();
                _timer = null;
                _last = sample.Snapshot(false);
                AppLog.Info(new(LogEvent.DiagnosticsStopped) { Performance = _last });
            }
            Changed?.Invoke();
        }

        public void Dispose() => Stop();
    }
}
