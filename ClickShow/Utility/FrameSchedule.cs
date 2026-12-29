using System;

namespace ClickShow.Utility
{
    // All times are absolute seconds on the effects thread. No OS timers here:
    // an idle check can be due much later than the next permitted animation frame.
    internal sealed class FrameSchedule
    {
        private double _nextFrame;
        internal double Due { get; set; }
        internal double Period { get; set; } = 1d / 60;

        internal static double FramePeriod(int configured, int refresh) =>
            1d / (configured > 0 ? Math.Clamp(configured, 30, 120)
                                : Math.Clamp(refresh > 1 ? refresh : 60, 30, 240));

        internal bool Request(double now)
        {
            _nextFrame = Math.Max(_nextFrame, now);
            if (Due != 0 && Due <= _nextFrame) return false;
            Due = _nextFrame;
            return true;
        }

        internal bool TryBegin(double now, out double scheduled)
        {
            scheduled = Due;
            // A callback for an earlier deadline may still be in the message queue.
            if (Due == 0 || Due - now > .0006) return false;
            Due = 0;
            return true;
        }

        internal static double NextDeadline(double deadline, double period, double now) =>
            deadline + Math.Max(1, Math.Floor((now - deadline) / period) + 1) * period;

        internal void Finish(double scheduled, double now, double check, bool animating, bool pressed,
            TrailFramePacer phase = default)
        {
            _nextFrame = phase.Align(NextDeadline(scheduled, Period, now), now, Period);
            if (pressed) check = Math.Min(check, _nextFrame);
            Due = animating ? _nextFrame : double.IsInfinity(check) ? 0 : check;
        }
    }
}
