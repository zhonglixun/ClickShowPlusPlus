using System.Drawing;

namespace ClickShow.Entities
{
    // Preview and desktop receive physical screen points and use the same DIP threshold.
    internal sealed class MouseButtonState
    {
        public const double HoldSeconds = .300;
        public Point Origin { get; init; }
        public double Started { get; init; }
        public double Dpi { get; init; }
        public EffectStyle Style { get; init; }
        public int Color { get; init; }
        public float Handoff { get; init; }
        public DoubleClickMotion Motion { get; init; }
        public bool HoldOnly { get; init; }
        public Rectangle? Clip { get; init; }
        public NativeClickIndicator Ring { get; set; }
        // Snapshot the gesture origin once, on press. A drag that starts outside
        // text is not a text selection just because it later crosses text.
        public bool TextSelection { get; init; }
        public bool Dragged { get; private set; }

        public bool WantsHold(Point point, double now)
        {
            Dragged |= DistanceSquared(point) >= 16 * 16;
            return Style.Hold && !TextSelection && (Dragged || now - Started >= HoldSeconds);
        }

        public bool NeedsSecondary(Point point, double now) =>
            !Style.Hold && (now - Started > .5 || DistanceSquared(point) > 200 * 200);

        private double DistanceSquared(Point point)
        {
            double x = (point.X - Origin.X) / Dpi;
            double y = (point.Y - Origin.Y) / Dpi;
            return x * x + y * y;
        }
    }
}
