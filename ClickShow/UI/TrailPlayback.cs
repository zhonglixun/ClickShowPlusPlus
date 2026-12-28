using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ClickShow.Utility;
using Point = System.Drawing.Point;
using Rectangle = System.Drawing.Rectangle;

namespace ClickShow.UI
{
    // Replay a short synthetic swipe on a slower clock for the demo cards.
    // Only the input is scripted: no hand-drawn ribbon, cursor lease or desktop HWND.
    internal sealed class TrailPlayback
    {
        private const double SwipeSeconds = 1.25;
        private const int PreviewHz = 120;
        private const int Steps = (int)(SwipeSeconds * PreviewHz);
        private readonly TrailMotion _motion = new();
        private readonly CometMotion _comet = new();
        private readonly TrailVertex[] _path = new TrailVertex[TrailFairing.Segments + 1];
        private WriteableBitmap _bitmap;
        private Rectangle _bounds;
        private int _next;
        private float _energy, _acceleration, _opacity;
        private CometPose _pose;

        internal TrailSurface Surface { get; } = new();
        internal Point Tip { get; private set; }
        internal bool Morphed => _pose.Morph >= .012f;
        internal bool HasRibbon => !_motion.HeadingPath.IsEmpty;

        internal void Reset()
        {
            _motion.Clear();
            _comet.Clear();
            Surface.ResetRotation();
            _pose = default;
            _energy = _acceleration = _opacity = 0;
            _next = 0;
        }

        internal void Render(double seconds, Rectangle bounds, double dpi, TrailOptions options,
            TrailCursorInfo cursor, TrailInk ink)
        {
            double fade = options.FadeMs / 1000d;
            double local = seconds % (SwipeSeconds + fade * 2 + .35);
            double distance = bounds.Width * .76;
            // Vary the input clock, not the number of frames in a small, slow-motion card.
            double duration = Math.Clamp(distance / (dpi * Math.Max(1200, options.Speed * 1.12)), .04, .44);
            int frame = (int)(local * PreviewHz);
            if (bounds != _bounds || frame < _next - 1 || _motion.Shaping != options.Shaping) Reset();
            _bounds = bounds;
            Surface.GlintMode = options.Shaping ? 2 : 0;

            // Advance at input rate even if WPF drops frames or shows a still.
            while (_next <= frame)
            {
                double u = Math.Min(1, _next / (double)Steps);
                double step = _next <= Steps ? duration / Steps : .5 / PreviewHz;
                double now = duration * u + Math.Max(0, _next - Steps) * step;
                _next++;
                double p = u * u * (3 - 2 * u);
                Tip = new Point((int)Math.Round(bounds.Width * .12 + distance * p),
                    (int)Math.Round(bounds.Height * (.50 + .18 * Math.Cos(3 * Math.PI * p))));
                _motion.Push(Tip, now, dpi, options.Speed, fade);
                // Catch-up samples only drive the pose. Shape the one frame we actually draw.
                _motion.Shaping = options.Shaping && _next > frame;
                int count = _motion.Sample(_path, now, dpi, options.Length, fade, out _opacity);
                double age = Math.Max(0, now - _motion.LastFast);
                float energy = count > 1 ? (float)_motion.Energy * _opacity : 0;
                _acceleration = _energy == 0 ? energy : TrailGlow.Acceleration(energy, _energy, step);
                _energy = energy;
                bool replace = count > 1 && options.Morph && cursor.Image != null && (uint)ink.Edge >> 24 >= 96
                    && TrailOverlay.CanMorph(age, fade, Morphed) && TrailOverlay.CanCover(bounds, Tip, cursor, ink.Width);
                _pose = replace ? _comet.Advance(_motion.HeadingPath, now, age, _motion.Energy, Math.Min(fade, .18))
                    : default;
                if (!Morphed)
                {
                    _comet.Clear();
                    Surface.ResetRotation();
                }
            }
            if (!HasRibbon) return;
            var path = _path.AsSpan(0, _motion.HeadingPath.Length);
            if (Morphed)
            {
                Surface.DrawComet(path, ink, cursor, _pose, bounds, _opacity, _energy, _acceleration);
                if (TrailOverlay.HasVisibleHead(Surface.Pixels, Surface.Bounds, Tip, ink.Width)) return;
                _pose = default;
                _comet.Clear();
                Surface.ResetRotation();
            }
            Surface.Draw(path, ink, cursor.AnchorX, cursor.AnchorY, bounds,
                _opacity, energy: _energy, acceleration: _acceleration);
        }

        private static void DrawStage(FrameworkElement owner, DrawingContext dc, double width, double height, TrailInk ink)
        {
            var core = System.Drawing.Color.FromArgb(ink.Core);
            var luminance = RelativeLuminance(core.R, core.G, core.B);
            var dark = Color.FromRgb(0x25, 0x2D, 0x3A);
            var light = Color.FromRgb(0xE0, 0xE7, 0xF1);
            var againstDark = Contrast(luminance, RelativeLuminance(dark.R, dark.G, dark.B));
            var againstLight = Contrast(luminance, RelativeLuminance(light.R, light.G, light.B));
            var backdrop = againstDark >= againstLight ? dark : light;
            var border = owner.TryFindResource("CardBorderStrong") as Brush
                ?? new SolidColorBrush(Color.FromArgb(48, 0, 0, 0));
            dc.DrawRoundedRectangle(
                new SolidColorBrush(backdrop), new Pen(border, 1),
                new Rect(0, 0, width, height), 8, 8);
        }

        private static double RelativeLuminance(byte r, byte g, byte b)
        {
            static double Linear(byte value)
            {
                var s = value / 255.0;
                return s <= .04045 ? s / 12.92 : Math.Pow((s + .055) / 1.055, 2.4);
            }
            return .2126 * Linear(r) + .7152 * Linear(g) + .0722 * Linear(b);
        }

        private static double Contrast(double a, double b) =>
            (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05);

        internal void Draw(FrameworkElement owner, DrawingContext dc, double seconds, TrailOptions options)
        {
            double width = owner.ActualWidth, height = owner.ActualHeight;
            var cursor = PreviewCursor.Arrow;
            double scale = PreviewCursor.Scale;
            var ink = TrailInk.Resolve(options, cursor, 1 / scale);
            var bounds = new Rectangle(0, 0, (int)Math.Ceiling(width / scale), (int)Math.Ceiling(height / scale));
            Render(seconds, bounds, 1 / scale, options, cursor, ink);
            DrawStage(owner, dc, width, height, ink);
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, width, height), 8, 8));
            if (HasRibbon)
            {
                var b = Surface.Bounds;
                // The new tail changes length continuously. Reuse a padded texture
                // rather than allocating a new WPF bitmap every frame.
                if (_bitmap == null || _bitmap.PixelWidth < b.Width || _bitmap.PixelHeight < b.Height)
                {
                    _bitmap = new WriteableBitmap(
                        Math.Max(_bitmap?.PixelWidth ?? 0, (b.Width + 63) & ~63),
                        Math.Max(_bitmap?.PixelHeight ?? 0, (b.Height + 31) & ~31),
                        96, 96, PixelFormats.Pbgra32, null);
                }
                _bitmap.WritePixels(new Int32Rect(0, 0, b.Width, b.Height), Surface.Pixels, b.Width * 4, 0);
                dc.PushClip(new RectangleGeometry(new Rect(b.X * scale, b.Y * scale, b.Width * scale, b.Height * scale)));
                dc.DrawImage(_bitmap, new Rect(b.X * scale, b.Y * scale,
                    _bitmap.PixelWidth * scale, _bitmap.PixelHeight * scale));
                dc.Pop();
            }
            if (!Morphed) PreviewCursor.Draw(dc, new System.Windows.Point(Tip.X * scale, Tip.Y * scale));
            dc.Pop();
        }
    }
}
