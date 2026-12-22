using System;
using System.Drawing;
using ClickShow.Utility;

namespace ClickShow
{
    // The hardware cursor may only be presented again on the next real input.
    // The last frame belongs to one hotspot, one desktop target and one shape.
    // It never owns a hide lease, moves, or schedules animation frames.
    internal readonly record struct CursorLanding(Point Point, IntPtr Handle, IntPtr Root,
        IntPtr Foreground, CursorImage Image)
    {
        internal bool Active => Image != null;

        internal bool Matches(Point current, IntPtr root, IntPtr foreground, bool sameCursor,
            ReadOnlySpan<TrailSample> samples)
        {
            if (!Active || Point != current || root == IntPtr.Zero || root != Root
                || Foreground != foreground || !sameCursor) return false;
            // A duplicate packet at the same position is not a hardware move.
            // Conversely, a short excursion can end where it began within one frame.
            foreach (var sample in samples)
                if (sample.Point != Point) return false;
            return true;
        }

        internal bool IsCurrent(Point current, IntPtr foreground, ReadOnlySpan<TrailSample> samples) =>
            Active && Point == current && Foreground == foreground
                && Matches(current, WindowHelper.RootAtPoint(current.X, current.Y), foreground,
                    TrailCursor.StillAt(current, Handle), samples);
    }
}
