using System;
using System.Collections.Generic;

namespace ClickShow.Utility
{
    /// <summary>Severity drives the icon color and the default lifetime of a notice.</summary>
    public enum NoticeSeverity
    {
        Info,
        Success,
        Warning,
        Error
    }

    /// <summary>
    /// A user-facing notice assembled by the caller at raise time, so the text
    /// always matches the language that was active when the event happened.
    /// </summary>
    public sealed class AppNotice
    {
        public NoticeSeverity Severity { get; init; } = NoticeSeverity.Info;
        public string Title { get; init; } = "";
        public string Body { get; init; } = "";
        public string ActionLabel { get; init; }
        public Action Action { get; init; }
        internal Action Presented { get; init; }
        public string DedupeKey { get; init; }
        public TimeSpan? Duration { get; init; }

        public bool HasAction => Action != null && !string.IsNullOrWhiteSpace(ActionLabel);

        public TimeSpan ResolveDuration() => Duration ?? NoticePolicy.DurationFor(Severity);
    }

    /// <summary>
    /// Pure notification policy: lifetime per severity and short-window
    /// de-duplication so repeated background events cannot spam the desktop.
    /// </summary>
    public sealed class NoticePolicy
    {
        private readonly object _gate = new object();
        private readonly Dictionary<string, long> _recent =
            new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        private readonly Func<long> _clock;

        public static readonly TimeSpan DedupeWindow = TimeSpan.FromSeconds(10);

        public NoticePolicy(Func<long> clock = null)
        {
            _clock = clock ?? (() => Environment.TickCount64);
        }

        public static TimeSpan DurationFor(NoticeSeverity severity)
        {
            switch (severity)
            {
                case NoticeSeverity.Info:
                    return TimeSpan.FromMilliseconds(6000);
                case NoticeSeverity.Success:
                    return TimeSpan.FromMilliseconds(4500);
                case NoticeSeverity.Warning:
                    return TimeSpan.FromMilliseconds(8000);
                case NoticeSeverity.Error:
                    // Errors stay until the user dismisses them.
                    return TimeSpan.Zero;
                default:
                    return TimeSpan.FromMilliseconds(6000);
            }
        }

        /// <summary>
        /// Returns false when the same non-empty key was already accepted within
        /// <see cref="DedupeWindow"/>. Notices without a key are always accepted.
        /// </summary>
        public bool TryAccept(string dedupeKey)
        {
            if (string.IsNullOrWhiteSpace(dedupeKey))
            {
                return true;
            }
            lock (_gate)
            {
                var now = _clock();
                Prune(now);
                if (_recent.TryGetValue(dedupeKey, out var expiresAt) && expiresAt > now)
                {
                    return false;
                }
                _recent[dedupeKey] = now + (long)DedupeWindow.TotalMilliseconds;
                return true;
            }
        }

        private void Prune(long now)
        {
            if (_recent.Count < 16)
            {
                return;
            }
            var stale = new List<string>();
            foreach (var pair in _recent)
            {
                if (pair.Value <= now)
                {
                    stale.Add(pair.Key);
                }
            }
            foreach (var key in stale)
            {
                _recent.Remove(key);
            }
        }
    }
}
