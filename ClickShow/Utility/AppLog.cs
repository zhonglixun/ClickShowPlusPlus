using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace ClickShow.Utility
{
    // No free-form messages, paths, key bindings, process names or exception text in this format.
    internal enum LogEvent
    {
        Unknown, Started, Exited, PreviousExitUnconfirmed, PreviewOpened, RuntimeReady,
        DispatcherException, UnhandledException, UnobservedTask, OnboardingWindow, OnboardingApply,
        WhatsNewWindow, ReleaseNotes, InlineAction, NotificationCreate, NotificationShow,
        NotificationAction, NotificationAcknowledgement, AutoStartRead, AutoStartWrite,
        SettingsRead, SettingsBackupRead, SettingsBackupRestore, SettingsWrite, SettingsApply,
        UpdateNoticeRead, UpdateNoticeWrite, UpdateCheck, UpdateBackground, UpdateManual,
        UpdateDownload, UpdateCleanup, ShortcutService, ShortcutUnavailable, ShortcutFailed,
        ShortcutRestored, MuteTargetLost, InputHookFailed, MouseCallback, RawInputRegister,
        RawInputUnregister, RawInputEnabled, RawInputDisabled, CursorGuard, TimerFallback,
        EffectFailure, ScrollFailure, FocusFallback, CaptureVisibility, OverlayDestroy, OverlayRelease,
        OverlayPresent, DisplayChanged, SuppressedApp, SuppressedFullscreen, SuppressedDisplay,
        DiagnosticsStarted, DiagnosticsSample, DiagnosticsStopped, ReportExport, Dropped
    }

    internal sealed record LogEntry(LogEvent Event)
    {
        public DateTime Time { get; init; } = DateTime.Now;
        public NoticeSeverity Level { get; init; }
        public int? Win32 { get; init; }
        public int? HResult { get; init; }
        public string ExceptionType { get; init; }
        public string[] Frames { get; init; }
        public int? Repetitions { get; init; }
        public SceneShortcuts.Command? Shortcut { get; init; }
        public DiagnosticEnvironment SystemInfo { get; init; }
        public Version Latest { get; init; }
        public long? StartupMs { get; init; }
        public bool? Hook { get; init; }
        public bool? Tray { get; init; }
        public PerformanceSnapshot Performance { get; init; }

        internal static readonly JsonSerializerOptions Format = new()
        {
            Converters = { new JsonStringEnumConverter() },
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        internal LogEntry WithFailure(Exception exception)
        {
            var cause = exception.GetBaseException();
            var frames = new[] { cause, exception }.Distinct()
                .SelectMany(e => new StackTrace(e, false).GetFrames()).Select(f => f.GetMethod())
                .Where(m => m?.DeclaringType?.Assembly == typeof(AppLog).Assembly)
                .Select(m => $"{m.DeclaringType.Name}.{m.Name}").Distinct().Take(6).ToArray();
            return this with
            {
                HResult = cause.HResult, ExceptionType = cause.GetType().Name,
                Win32 = (cause as System.ComponentModel.Win32Exception)?.NativeErrorCode ?? Win32,
                Frames = frames.Length == 0 ? null : frames
            };
        }
    }

    internal static class AppLog
    {
        private static LogWriter _writer;
        internal static string Folder => Path.Combine(SettingsStore.IsIsolatedDataDirectory
            ? SettingsStore.DataDirectory
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ClickShow"), "logs");
        internal static bool PreviousExitUnconfirmed { get; private set; }

        // Only the mutex owner participates. Secondary launches and test libraries must not
        // mark the real session as clean or mix test failures into its history.
        internal static void Start()
        {
            try
            {
                _writer = new LogWriter(Folder);
                Directory.CreateDirectory(Folder);
                var marker = Path.Combine(Folder, "session.active");
                PreviousExitUnconfirmed = File.Exists(marker);
                using (File.Open(marker, FileMode.OpenOrCreate, FileAccess.Write)) { }
                Info(new(LogEvent.Started) { SystemInfo = DiagnosticEnvironment.Read() });
                if (PreviousExitUnconfirmed) Warn(LogEvent.PreviousExitUnconfirmed);
            }
            catch { /* An unavailable log folder must never prevent startup. */ }
        }

        internal static void Exit()
        {
            if (_writer == null) return;
            Info(new(LogEvent.Exited));
            FlushOnExit();
            try { File.Delete(Path.Combine(Folder, "session.active")); } catch { }
        }

        internal static void FlushOnExit()
        {
            try { FlushAsync().Wait(1200); } catch { }
        }

        internal static Task FlushAsync() => _writer?.FlushAsync() ?? Task.CompletedTask;
        internal static void Info(LogEntry entry) => _writer?.Enqueue(entry);
        internal static void Warn(LogEvent id, Exception exception = null, int? win32 = null,
            SceneShortcuts.Command? shortcut = null) => _writer?.Enqueue(new(id)
            { Level = NoticeSeverity.Warning, Win32 = win32, Shortcut = shortcut }, exception);
        internal static void Error(LogEvent id, Exception exception = null) =>
            _writer?.Enqueue(new(id) { Level = NoticeSeverity.Error }, exception);
    }

    // No disk I/O or stack inspection under the queue lock or on the caller's thread.
    internal sealed class LogWriter(string folder)
    {
        internal const int MaxBytes = 2 * 1024 * 1024;
        internal const string FileName = "click-show.log";
        private readonly Queue<(LogEntry Entry, Exception Failure)> _pending = new();
        private readonly Dictionary<(LogEvent, int?, SceneShortcuts.Command?), LogEntry> _recent = new();
        private Timer _window;
        private Task _worker;
        private int _dropped;

        internal void Enqueue(LogEntry entry, Exception failure = null)
        {
            lock (_pending)
            {
                if (entry.Level != NoticeSeverity.Info || entry.Event is LogEvent.SuppressedApp
                    or LogEvent.SuppressedFullscreen or LogEvent.SuppressedDisplay)
                {
                    var key = (entry.Event, entry.Win32 ?? failure?.HResult, entry.Shortcut);
                    if (_recent.TryGetValue(key, out var first))
                    {
                        _recent[key] = first with { Repetitions = (first.Repetitions ?? 0) + 1 };
                        return;
                    }
                    if (_recent.Count >= 128) { _dropped++; return; }
                    _recent.Add(key, entry with { HResult = failure?.HResult });
                    _window ??= new Timer(_ => FlushAsync(), null, 30_000, Timeout.Infinite);
                }
                Queue(entry, failure);
            }
        }

        internal Task FlushAsync()
        {
            lock (_pending)
            {
                _window?.Dispose();
                _window = null;
                foreach (var entry in _recent.Values)
                    if (entry.Repetitions != null) Queue(entry with { Time = DateTime.Now }, null);
                _recent.Clear();
                return _worker ?? Task.CompletedTask;
            }
        }

        private void Queue(LogEntry entry, Exception failure)
        {
            if (_pending.Count >= 128) { _dropped++; return; }
            _pending.Enqueue((entry, failure));
            _worker ??= Task.Run(Drain);
        }

        private void Drain()
        {
            while (true)
            {
                LogEntry entry;
                Exception failure = null;
                lock (_pending)
                {
                    if (_pending.Count != 0) (entry, failure) = _pending.Dequeue();
                    else if (_dropped > 0)
                    {
                        entry = new(LogEvent.Dropped) { Level = NoticeSeverity.Warning, Repetitions = _dropped };
                        _dropped = 0;
                    }
                    else { _worker = null; return; }
                }
                try
                {
                    if (failure != null) entry = entry.WithFailure(failure);
                    Directory.CreateDirectory(folder);
                    var path = Path.Combine(folder, FileName);
                    if (File.Exists(path) && new FileInfo(path).Length > MaxBytes)
                        File.Move(path, path + ".old", overwrite: true);
                    File.AppendAllText(path, JsonSerializer.Serialize(entry, LogEntry.Format) + Environment.NewLine);
                }
                catch { /* Best effort even when the disk is full or read-only. */ }
            }
        }
    }
}
