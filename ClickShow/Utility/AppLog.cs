using System;
using System.IO;
using System.Text;

namespace ClickShow.Utility
{
    /// <summary>
    /// Small local diagnostic log. Keep it deliberately simple: no network,
    /// no telemetry and no dependency on the settings system.
    /// </summary>
    public static class AppLog
    {
        private const long MaxLogBytes = 2L * 1024 * 1024;
        private static readonly object Sync = new object();

        private static string LogPath
        {
            get
            {
                var dir = SettingsStore.IsIsolatedDataDirectory
                    ? Path.Combine(SettingsStore.DataDirectory, "logs")
                    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "ClickShow", "logs");
                Directory.CreateDirectory(dir);
                return Path.Combine(dir, "click-show.log");
            }
        }

        public static void Info(string message)
        {
            Write("INFO", message, null);
        }

        public static void Warn(string message, Exception exception = null)
        {
            Write("WARN", message, exception);
        }

        public static void Error(string message, Exception exception = null)
        {
            Write("ERROR", message, exception);
        }

        private static void Write(string level, string message, Exception exception)
        {
            try
            {
                lock (Sync)
                {
                    var path = LogPath;
                    if (File.Exists(path) && new FileInfo(path).Length > MaxLogBytes)
                    {
                        var previous = path + ".old";
                        File.Copy(path, previous, true);
                        File.WriteAllText(path, string.Empty, Encoding.UTF8);
                    }

                    var line = new StringBuilder()
                        .Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"))
                        .Append(" [").Append(level).Append("] ")
                        .Append(message ?? string.Empty);
                    if (exception != null)
                    {
                        line.AppendLine().Append(exception);
                    }
                    line.AppendLine();
                    File.AppendAllText(path, line.ToString(), Encoding.UTF8);
                }
            }
            catch
            {
                // Logging must never become a reason for the application to fail.
            }
        }
    }
}
