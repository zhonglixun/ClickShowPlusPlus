using System;
using System.Drawing;
using System.Threading;

namespace ClickShow
{
    // One mailbox per confirmed window drag. A late write from the input thread
    // can only reach the old mailbox, never the next press. There is no queue
    // of mouse moves to play back when an expensive frame finally completes.
    internal sealed class DragPointer
    {
        private const long Empty = long.MinValue;
        private long _point = Empty;
        private double _sampled;

        internal DragPointer(IntPtr window) => Window = window;
        internal IntPtr Window { get; }

        internal void Publish(int x, int y, double time)
        {
            Volatile.Write(ref _sampled, time);
            Volatile.Write(ref _point, ((long)y << 32) | (uint)x);
        }

        internal bool TryTake(double now, out Point point)
        {
            var packed = Interlocked.Exchange(ref _point, Empty);
            // A missed hook event, a stationary pointer, or a suspended renderer
            // must fall back to the current system position, not an old sample.
            if (packed == Empty || now - Volatile.Read(ref _sampled) > .025)
            {
                point = default;
                return false;
            }
            point = new Point(unchecked((int)packed), (int)(packed >> 32));
            return true;
        }
    }
}
