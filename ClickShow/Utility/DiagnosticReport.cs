using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Windows.Forms;
using Command = ClickShow.Utility.SceneShortcuts.Command;

namespace ClickShow.Utility
{
    internal sealed record DisplayInfo(int Width, int Height, int Dpi, int RefreshHz, bool Primary);
    internal sealed record DiagnosticEnvironment(Version App, bool Lite, Version Windows, Architecture Architecture,
        Version DotNet, DisplayInfo[] Displays)
    {
        internal static DiagnosticEnvironment Read()
        {
            DisplayInfo[] displays;
            try
            {
                displays = Screen.AllScreens.Select(screen =>
                {
                    var r = screen.Bounds;
                    var monitor = MonitorHelper.GetMonitorHandleForPoint(r.Left + r.Width / 2, r.Top + r.Height / 2);
                    return new DisplayInfo(r.Width, r.Height, (int)Math.Round(MonitorHelper.GetDpiScaleForMonitor(monitor) * 96),
                        MonitorHelper.GetRefreshRateForMonitor(monitor), screen.Primary);
                }).ToArray();
            }
            catch { displays = Array.Empty<DisplayInfo>(); }
            return new(typeof(App).Assembly.GetName().Version, UpdateManifest.IsLiteBuild(),
                Environment.OSVersion.Version, RuntimeInformation.OSArchitecture, Environment.Version, displays);
        }
    }

    internal sealed class DiagnosticReport
    {
        private readonly DiagnosticEnvironment _environment = DiagnosticEnvironment.Read();
        private readonly string _summary;
        private readonly object _features;
        private readonly PerformanceSnapshot _performance;

        // Snapshot on the UI thread. Never pass a settings object or a mutable list to the ZIP writer.
        internal DiagnosticReport(ClickShowRuntime runtime, Func<string, string> text)
        {
            var s = runtime.Setting;
            var renderer = runtime.Effects;
            var style = renderer?.Configured?.Default ?? EffectStyle.Capture(s.ActiveAppearance, s);
            var status = runtime.SceneStatus;
            var suppression = renderer?.LastSuppression;
            var issues = Enum.GetValues<Command>().Where(c => runtime.ShortcutIssue(c) != null)
                .ToDictionary(c => c, runtime.ShortcutIssue);
            _performance = renderer?.Diagnostics.Snapshot();
            _features = new
            {
                runtime.HookStarted, runtime.RawInputRegistered, Tray = runtime.TaskbarIcon != null,
                runtime.DesktopEnabled, runtime.TrayPauseRipples, runtime.Presenting, runtime.Muted,
                Status = status, LastSuppression = suppression, AppLog.PreviousExitUnconfirmed,
                s.FrameRate, s.SideButtonsSwapped, HasSideButtonRules = s.SideButtonRules?.Count > 0,
                s.SilenceEnabled, s.FullscreenHide, s.BorderlessFullscreenHide,
                SelectedDisplays = s.TargetDisplays.Length, s.ShowEffectsInCapture,
                NativeLayeredWindow.SupportsCaptureExclusion, s.EnableFocusBeacon, s.FocusFullScreenDim,
                ShortcutIssues = issues, HasAppOverrides = s.AppProfiles.Count > 0,
                DefaultStyle = new
                {
                    style.Glow, style.HasRipples, style.Hold, style.Inertia, style.DoubleClickEcho, style.Scroll,
                    style.Hover, style.AdaptiveHover, Trail = style.Trail.Enabled, style.Trail.Morph, style.Trail.Shaping
                }
            };
            var summary = new StringBuilder().AppendLine($"ClickShow++ {_environment.App}{(_environment.Lite ? " Lite" : "")}")
                .AppendLine($"Windows {_environment.Windows} ({_environment.Architecture})  .NET {_environment.DotNet}");
            foreach (var d in _environment.Displays)
                summary.AppendLine($"{d.Width} × {d.Height}   {d.Dpi} DPI   {(d.RefreshHz == 0 ? "?" : d.RefreshHz)} Hz");
            summary.AppendLine().AppendLine($"{text("sceneStatus")}: {text(status)}");
            if (suppression != null) summary.AppendLine(text("lastSuppression") + " " + text(suppression));
            if (AppLog.PreviousExitUnconfirmed) summary.AppendLine(text("diagnosisPrevious"));
            foreach (var (command, issue) in issues)
            {
                var label = command switch { Command.Toggle => "allEffects", Command.Present => "presentMode", _ => "focusBeacon" };
                summary.AppendLine($"{text(label)}: {text(issue)}");
            }
            _summary = summary.ToString();
        }

        private static readonly JsonSerializerOptions Pretty = new(LogEntry.Format) { WriteIndented = true };

        internal void Save(string destination, string logFolder)
        {
            if (!string.Equals(Path.GetExtension(destination), ".zip", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("ZIP");
            var temporary = Path.Combine(Path.GetDirectoryName(destination)!, Path.GetRandomFileName());
            var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            try
            {
                using (file) Write(file, logFolder);
                File.Move(temporary, destination, overwrite: true);
            }
            catch
            {
                File.Delete(temporary);
                throw;
            }
        }

        internal void Write(Stream output, string logFolder)
        {
            using var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true);
            void Add(string name, string content)
            {
                using var writer = new StreamWriter(archive.CreateEntry(name).Open());
                writer.Write(content);
            }
            Add("summary.txt", _summary);
            Add("environment.json", JsonSerializer.Serialize(_environment, Pretty));
            Add("features.json", JsonSerializer.Serialize(_features, Pretty));
            if (_performance != null) Add("performance.json", JsonSerializer.Serialize(_performance, Pretty));
            Add("runtime.log", string.Join(Environment.NewLine, Recent(logFolder)
                .Select(entry => JsonSerializer.Serialize(entry, LogEntry.Format))));
        }

        // Never copy raw files. Legacy logs contain free-form exceptions and file paths. Even a
        // well-formed JSON line is untrusted: retain only typed fields and known code symbols.
        private static readonly Lazy<HashSet<string>> FrameNames = new(() => typeof(AppLog).Assembly.DefinedTypes
            .SelectMany(t => t.DeclaredMethods.Select(m => $"{t.Name}.{m.Name}")
                .Concat(t.DeclaredConstructors.Select(c => $"{t.Name}.{c.Name}")))
            .ToHashSet(StringComparer.Ordinal));
        private static readonly Lazy<HashSet<string>> ExceptionNames = new(() =>
            new[] { typeof(Exception), typeof(JsonException), typeof(System.ComponentModel.Win32Exception),
                typeof(System.Net.Http.HttpRequestException), typeof(System.Windows.Markup.XamlParseException) }
            .Select(t => t.Assembly).Distinct().SelectMany(a => a.DefinedTypes)
            .Where(t => typeof(Exception).IsAssignableFrom(t)).Select(t => t.Name).ToHashSet(StringComparer.Ordinal));

        internal static IEnumerable<LogEntry> Recent(string folder)
        {
            var recent = new Queue<LogEntry>();
            foreach (var name in new[] { LogWriter.FileName + ".old", LogWriter.FileName })
            {
                var path = Path.Combine(folder, name);
                if (!File.Exists(path)) continue;
                try
                {
                    using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                    if (file.Length > LogWriter.MaxBytes + 16384) file.Seek(-LogWriter.MaxBytes, SeekOrigin.End);
                    using var reader = new StreamReader(file);
                    while (reader.ReadLine() is { } line)
                    {
                        if (!line.StartsWith('{') || line.Length > 16384) continue;
                        LogEntry e;
                        try { e = JsonSerializer.Deserialize<LogEntry>(line, LogEntry.Format); }
                        catch (JsonException) { continue; }
                        if (e == null || e.Event == LogEvent.Unknown || !Enum.IsDefined(e.Event)) continue;
                        recent.Enqueue(e with
                        {
                            ExceptionType = e.ExceptionType != null && ExceptionNames.Value.Contains(e.ExceptionType)
                                ? e.ExceptionType : null,
                            Frames = e.Frames?.Where(FrameNames.Value.Contains).Take(6).ToArray()
                        });
                        if (recent.Count > 300) recent.Dequeue();
                    }
                }
                catch (IOException) { /* Rotated or temporarily locked. */ }
                catch (UnauthorizedAccessException) { }
            }
            return recent;
        }
    }
}
