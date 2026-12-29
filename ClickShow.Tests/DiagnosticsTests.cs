using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using ClickShow.Settings;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class DiagnosticsTests : IDisposable
    {
        private readonly string _folder = TestPaths.TempDirectory(nameof(DiagnosticsTests));
        private string Log => Path.Combine(_folder, LogWriter.FileName);
        public void Dispose() => Directory.Delete(_folder, true);

        [Fact]
        public async Task ParallelFaultsAreBoundedAndRetainCodesButNotMessages()
        {
            var writer = new LogWriter(_folder);
            var failure = Assert.Throws<InvalidDataException>(() => SettingsJson.Parse("private-canary"));
            Parallel.For(0, 500, _ => writer.Enqueue(new(LogEvent.SettingsRead)
                { Level = NoticeSeverity.Error }, failure));
            writer.Enqueue(new(LogEvent.ShortcutUnavailable)
                { Level = NoticeSeverity.Warning, Win32 = 1409, Shortcut = SceneShortcuts.Command.Focus });
            await writer.FlushAsync();
            var entries = DiagnosticReport.Recent(_folder).ToList();
            Assert.Equal(3, entries.Count);
            Assert.NotNull(entries[0].HResult);
            Assert.Contains("SettingsJson.Parse", entries[0].Frames);
            Assert.Equal(1409, entries[1].Win32);
            Assert.Equal(SceneShortcuts.Command.Focus, entries[1].Shortcut);
            Assert.Equal(499, entries[2].Repetitions);
            Assert.DoesNotContain("private-canary", File.ReadAllText(Log));
        }

        [Fact]
        public async Task RotationKeepsOneBackupAndMissingOrReadOnlyLogIsNotFatal()
        {
            File.WriteAllText(Log, new string('x', LogWriter.MaxBytes + 1));
            File.WriteAllText(Log + ".old", "obsolete");
            var writer = new LogWriter(_folder);
            writer.Enqueue(new(LogEvent.Started));
            await writer.FlushAsync();
            Assert.True(new FileInfo(Log + ".old").Length > LogWriter.MaxBytes);
            Assert.Equal(LogEvent.Started, Assert.Single(DiagnosticReport.Recent(_folder)).Event);
            using (File.Open(Log, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                writer.Enqueue(new(LogEvent.Exited));
                await writer.FlushAsync();
                Assert.Empty(DiagnosticReport.Recent(_folder));
            }
            writer.Enqueue(new(LogEvent.RuntimeReady));
            await writer.FlushAsync();
            Assert.Equal(LogEvent.RuntimeReady, DiagnosticReport.Recent(_folder).Last().Event);
        }

        [Fact]
        public void ExportKeepsOnlyRecentEventsAndPreservesWrappedNativeCodes()
        {
            var failure = new InvalidOperationException("private-canary",
                new System.ComponentModel.Win32Exception(5, "private-canary"));
            var entry = new LogEntry(LogEvent.EffectFailure).WithFailure(failure);
            File.WriteAllLines(Log, Enumerable.Range(0, 340).Select(i =>
                JsonSerializer.Serialize(entry with { StartupMs = i }, LogEntry.Format)));
            Assert.DoesNotContain("private-canary", File.ReadAllText(Log));
            var events = DiagnosticReport.Recent(_folder).ToArray();
            Assert.Equal(300, events.Length);
            Assert.Equal(40L, events[0].StartupMs);
            Assert.Equal(339L, events[^1].StartupMs);
            Assert.Equal(5, events[^1].Win32);
        }

        [Fact]
        public void ReportRejectsLegacyLogsForgedTextAndPrivateSettings()
        {
            const string secret = "private-canary";
            File.WriteAllText(Log + ".old", "2026-01-01 [ERROR] C:\\Users\\private-canary\\file.txt\n" +
                "{\"Event\":\"UpdateCheck\",\"Latest\":\"3.4.0\",\"Message\":\"private-canary\"}\n");
            File.WriteAllText(Log, "{\"Event\":\"EffectFailure\",\"ExceptionType\":\"private-canary\",\"Frames\":[\"private-canary\",\"EffectRenderer.OnFrame\"],\"Win32\":5}\n{\"truncated\":");
            File.WriteAllText(Path.Combine(_folder, "setting.json"), secret);
            using var runtime = new ClickShowRuntime();
            var setting = new AppSetting { ToggleShortcut = "Ctrl+Alt+Q" };
            setting.SilentProcesses.Add(secret + ".exe");
            setting.SilentWhitelist.Add(secret + "2.exe");
            setting.SideButtonRules.Add(new SideButtonRule { Side = 1, Trigger = "11+4B", Process = secret + ".exe" });
            setting.TargetDisplays = new[] { @"\\.\DISPLAY187" };
            runtime.ReplaceSetting(setting);
            var report = new DiagnosticReport(runtime, k => k);
            var output = Path.Combine(_folder, "report.zip");
            report.Save(output, _folder);
            using var zip = ZipFile.OpenRead(output);
            Assert.Equal(new[] { "environment.json", "features.json", "runtime.log", "summary.txt" },
                zip.Entries.Select(e => e.FullName).OrderBy(x => x));
            foreach (var item in zip.Entries)
            {
                using var reader = new StreamReader(item.Open());
                string data = reader.ReadToEnd();
                Assert.DoesNotContain(secret, data);
                Assert.DoesNotContain("Ctrl", data);
                Assert.DoesNotContain("11+4B", data);
                Assert.DoesNotContain("DISPLAY187", data);
                if (item.Name != "runtime.log") continue;
                Assert.Contains("EffectRenderer.OnFrame", data);
                Assert.Contains("UpdateCheck", data);
                Assert.Contains("\"Win32\":5", data);
            }
        }

        [Fact]
        public void RecordingIsOptInExcludesIdleGapsAndResetsOnNewCapture()
        {
            using var monitor = new DiagnosticMonitor();
            Assert.Null(monitor.Active);
            Assert.Null(monitor.Snapshot());
            monitor.Start();
            var sample = monitor.Active;
            sample.Frame(1, 1.002, 1, .01, true);
            sample.Frame(1.01, 1.022, 1.009, .01, false);
            sample.Frame(200, 200.001, 200, .01, false);
            sample.Input(.004);
            sample.MonitorChanged(true, false);
            Assert.True(monitor.Snapshot().Recording);
            monitor.Stop();
            Assert.Null(monitor.Active);
            var stats = monitor.Snapshot();
            Assert.False(stats.Recording);
            Assert.Equal(3, stats.Frames);
            Assert.Equal(100d, stats.ActiveFps);
            Assert.Equal(100, stats.TargetFps);
            Assert.Equal(1, stats.OverBudget);
            Assert.Equal(5d, stats.MeanRenderMs);
            Assert.Equal(12d, stats.PeakRenderMs);
            Assert.Equal(4d, stats.MeanInputQueueMs);
            Assert.Equal(1, stats.DisplayChanges);
            Assert.Equal(0, stats.DpiChanges);
            monitor.Start();
            monitor.Stop(sample);
            Assert.NotSame(sample, monitor.Active);
            Assert.Equal(0, monitor.Snapshot().Frames);
            Assert.Null(monitor.Snapshot().MeanInputQueueMs);
        }

        [Fact]
        public void ExportIncludesFinishedSampleWithoutEnablingAnyMonitoring()
        {
            using var runtime = new ClickShowRuntime();
            runtime.ReplaceSetting(new AppSetting());
            runtime.StartPreviewOnly();
            var monitor = runtime.Effects.Diagnostics;
            monitor.Start();
            monitor.Active.Input(.003);
            monitor.Stop();
            using var output = new MemoryStream();
            new DiagnosticReport(runtime, k => k).Write(output, _folder);
            using var zip = new ZipArchive(output, ZipArchiveMode.Read);
            using var json = JsonDocument.Parse(zip.GetEntry("performance.json").Open());
            Assert.Equal(3, json.RootElement.GetProperty("MeanInputQueueMs").GetDouble());
            Assert.False(json.RootElement.GetProperty("Recording").GetBoolean());
            Assert.Null(monitor.Active);
            Assert.False(runtime.HookStarted);
            Assert.Null(runtime.TaskbarIcon);
        }
    }
}
