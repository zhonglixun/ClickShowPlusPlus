using System;
using System.IO;
using System.Text;

namespace ClickShow.Utility
{
    internal sealed class UpdateNoticeState
    {
        public string LastRunVersion { get; set; } = "";

        public string LastShownVersion { get; set; } = "";
    }

    internal static class UpdateNoticePolicy
    {
        internal static bool RegisterRun(UpdateNoticeState state, Version current)
        {
            if (state == null || current == null)
            {
                return false;
            }

            var previous = ParseVersion(state.LastRunVersion);
            var shown = ParseVersion(state.LastShownVersion);
            var currentVersion = Normalize(current);
            state.LastRunVersion = currentVersion.ToString();
            if (shown != null)
            {
                state.LastShownVersion = Normalize(shown).ToString();
            }
            return previous != null && currentVersion > Normalize(previous);
        }

        internal static bool ShouldShow(UpdateNoticeState state, Version current, bool hasHighlights)
        {
            if (state == null || current == null || !hasHighlights)
            {
                return false;
            }

            var shown = ParseVersion(state.LastShownVersion);
            return shown == null || Normalize(current) > Normalize(shown);
        }

        internal static void MarkShown(UpdateNoticeState state, Version version)
        {
            if (state == null || version == null)
            {
                return;
            }

            var shown = ParseVersion(state.LastShownVersion);
            var normalized = Normalize(version);
            if (shown == null || normalized > Normalize(shown))
            {
                state.LastShownVersion = normalized.ToString();
            }
        }

        internal static bool IsSameVersion(Version left, Version right) =>
            left != null && right != null && Normalize(left) == Normalize(right);

        private static Version ParseVersion(string value)
        {
            return !string.IsNullOrWhiteSpace(value) && Version.TryParse(value, out var version)
                ? version
                : null;
        }

        private static Version Normalize(Version version) =>
            new Version(version.Major, version.Minor,
                Math.Max(0, version.Build), Math.Max(0, version.Revision));
    }

    internal static class UpdateNoticeStore
    {
        internal static string NewPath =>
            Path.Combine(Path.GetDirectoryName(SettingsStore.NewPath) ?? "", "update-notice.json");

        internal static UpdateNoticeState Load() => LoadFromPath(NewPath);

        internal static UpdateNoticeState LoadFromPath(string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    return new UpdateNoticeState();
                }
                var state = MyJsonConverter.Deserialize<UpdateNoticeState>(File.ReadAllText(path));
                if (state == null)
                {
                    return new UpdateNoticeState();
                }
                state.LastRunVersion ??= "";
                state.LastShownVersion ??= "";
                return state;
            }
            catch (Exception ex)
            {
                AppLog.Warn("Failed to read update notice state; starting a fresh baseline.", ex);
                return new UpdateNoticeState();
            }
        }

        internal static void Save(UpdateNoticeState state) => SaveToPath(state, NewPath);

        internal static void SaveToPath(UpdateNoticeState state, string path)
        {
            ArgumentNullException.ThrowIfNull(state);
            ArgumentException.ThrowIfNullOrWhiteSpace(path);
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var temporary = path + ".tmp";
            try
            {
                File.WriteAllText(
                    temporary,
                    MyJsonConverter.Serialize(state),
                    new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                File.Move(temporary, path, overwrite: true);
            }
            finally
            {
                try
                {
                    File.Delete(temporary);
                }
                catch
                {
                }
            }
        }
    }
}
