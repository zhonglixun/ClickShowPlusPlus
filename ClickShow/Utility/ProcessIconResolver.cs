using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace ClickShow.Utility
{
    public static class ProcessIconResolver
    {
        private static readonly object Gate = new object();
        private static readonly Dictionary<string, string> KnownPaths =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, ImageSource> IconCache =
            new Dictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase);
        private static ImageSource _fallbackIcon;

        public static ImageSource Resolve(string processName)
        {
            var key = Normalize(processName);
            lock (Gate)
            {
                if (IconCache.TryGetValue(key, out var cached))
                {
                    return cached;
                }

                var path = FindExecutable(processName);
                var icon = !string.IsNullOrEmpty(path) ? ExtractAssociatedIcon(path) : null;
                icon ??= GetFallbackIcon();
                IconCache[key] = icon;
                return icon;
            }
        }

        public static void RememberPath(string processName, string executablePath)
        {
            if (string.IsNullOrWhiteSpace(processName)
                || string.IsNullOrWhiteSpace(executablePath)
                || !File.Exists(executablePath))
            {
                return;
            }

            var key = Normalize(processName);
            lock (Gate)
            {
                KnownPaths[key] = executablePath;
                IconCache.Remove(key);
            }
        }

        private static string FindExecutable(string processName)
        {
            var key = Normalize(processName);
            lock (Gate)
            {
                if (KnownPaths.TryGetValue(key, out var known) && File.Exists(known))
                {
                    return known;
                }
            }

            var runningPath = FindRunningProcessPath(processName);
            if (!string.IsNullOrEmpty(runningPath))
            {
                return runningPath;
            }

            var appPath = FindInAppPaths(processName);
            if (!string.IsNullOrEmpty(appPath))
            {
                return appPath;
            }

            var environmentPath = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (var directory in environmentPath.Split(Path.PathSeparator))
            {
                try
                {
                    var candidate = Path.Combine(directory.Trim().Trim('"'), processName);
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                }
                catch
                {
                }
            }

            return null;
        }

        private static string FindRunningProcessPath(string processName)
        {
            var baseName = Path.GetFileNameWithoutExtension(processName);
            foreach (var process in Process.GetProcessesByName(baseName))
            {
                try
                {
                    var path = process.MainModule?.FileName;
                    if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    {
                        return path;
                    }
                }
                catch
                {
                }
                finally
                {
                    process.Dispose();
                }
            }
            return null;
        }

        private static string FindInAppPaths(string processName)
        {
            var subKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + processName;
            foreach (var root in new[] { Registry.CurrentUser, Registry.LocalMachine })
            {
                try
                {
                    using var key = root.OpenSubKey(subKey);
                    var value = key?.GetValue(null) as string;
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        value = value.Trim().Trim('"');
                        if (File.Exists(value))
                        {
                            return value;
                        }
                    }
                }
                catch
                {
                }
            }
            return null;
        }

        private static ImageSource ExtractAssociatedIcon(string path)
        {
            try
            {
                using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
                if (icon == null)
                {
                    return null;
                }

                var source = Imaging.CreateBitmapSourceFromHIcon(
                    icon.Handle,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();
                return source;
            }
            catch
            {
                return null;
            }
        }

        private static ImageSource GetFallbackIcon()
        {
            if (_fallbackIcon != null)
            {
                return _fallbackIcon;
            }

            var source = Imaging.CreateBitmapSourceFromHIcon(
                System.Drawing.SystemIcons.Application.Handle,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            _fallbackIcon = source;
            return source;
        }

        private static string Normalize(string processName)
        {
            return (processName ?? "").Trim().ToLowerInvariant();
        }
    }
}
