using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace ClickShow
{
    // One tip-anchored sprite for the desktop and the settings diagram.
    // Coordinates are evaluated looking up, then mirrored/rotated on write.
    internal sealed class ScrollGlyphRenderer
    {
        internal const int SizeDip = 40;
        internal const int TipOffset = 6;
        private const int Precision = 32;
        private static readonly (double Halo, double Light)[] Falloff = CreateFalloff();
        private readonly record struct Key(ScrollShape Shape, ScrollDirection Direction, int Argb, int Size, bool Glow);
        private Key? _last;
        internal byte[] Pixels { get; private set; } = Array.Empty<byte>();
        internal int Size { get; private set; }

        private static (double, double)[] CreateFalloff()
        {
            var table = new (double, double)[128 * Precision];
            for (int i = 0; i < table.Length; i++)
            {
                double d2 = i / (double)Precision;
                table[i] = (.30 * Math.Exp(-d2 / 10.8) + .043 * Math.Exp(-d2 / 27),
                    Math.Exp(-d2 / .60));
            }
            return table;
        }

        // A single, bounded cache entry avoids accumulating masks as the
        // arc bends. Position and overall fade only affect compositing.
        internal bool Render(ScrollShape shape, ScrollDirection direction, int argb, double dpi, bool glow)
        {
            int size = Math.Max(1, (int)Math.Round(SizeDip * dpi));
            var key = new Key(shape, direction, argb, size, glow);
            if (_last == key) return false;
            Size = size;
            int bytes = size * size * 4;
            if (Pixels.Length < bytes) Pixels = new byte[bytes];
            else Array.Clear(Pixels, 0, bytes);
            _last = key;
            var color = Color.FromArgb(argb);
            if (color.A == 0) return true;
            var data = MemoryMarshal.Cast<byte, uint>(Pixels.AsSpan(0, bytes));
            Paint(data, shape, color, direction, glow);
            return true;
        }

        private readonly record struct Channel(double Base, double Accent, double Shine)
        {
            // Shift the midtone slightly towards the brighter channel. A
            // neutral base remains neutral and custom hues retain their identity.
            internal static Channel From(byte value, int low, int high)
            {
                if (high == low) return new Channel(value, 0, (255 - value) * .4);
                double t = (value - low) / (double)(high - low);
                double middle = (high - low) * t * (1 - t);
                return new Channel(value - Math.Min(low, (high - low) * .031) * (1 - t)
                    + .15 * middle, .57 * middle, (255 - value) * (.40 + .33 * t));
            }

            internal uint Value(double position, double sheen, double alpha) =>
                (uint)Math.Round(Math.Min(255, Base + Accent * position + Shine * sheen) * alpha);
        }

        private readonly struct Bend
        {
            private readonly double _w, _h, _curve, _curve2, _thickness, _center, _slope;

            internal Bend(ScrollArc arc, double x)
            {
                _w = arc.Width;
                _curve = arc.Curve;
                _curve2 = arc.Curve * arc.Curve;
                _h = arc.Height / (Math.Sqrt(1 + _curve2) - arc.Curve);
                _thickness = arc.Thickness;
                double t = Math.Min(1, x / _w);
                double v = Math.Sqrt(t * t + _curve2);
                _center = _h * (v - arc.Curve);
                double slope = _h * t / (_w * v);
                _slope = slope / (1 + slope * slope);
            }

            internal double Sample(double x, double y, double feather, bool glow,
                out double position, out double sheen)
            {
                double u = Math.Clamp((x + (y - _center) * _slope) / _w, 0, 1);
                double dx = u * _w - x;
                double dy = _h * (Math.Sqrt(u * u + _curve2) - _curve) - y;
                double d2 = dx * dx + dy * dy;
                position = 1 - u;
                sheen = 0;
                if (d2 >= 128) return 0;
                double radius = _thickness * (1 - .26 * u * u);
                double alpha = 1 - ScrollShape.Smooth(radius - feather, radius + feather, Math.Sqrt(d2));
                if (!glow) return alpha;
                var falloff = Falloff[(int)(d2 * Precision)];
                sheen = falloff.Light * (.25 - .12 * u);
                return alpha + (1 - alpha) * falloff.Halo;
            }
        }

        private void Paint(Span<uint> pixels, ScrollShape shape, Color color, ScrollDirection direction, bool glow)
        {
            int low = Math.Min(color.R, Math.Min(color.G, color.B));
            int high = Math.Max(color.R, Math.Max(color.G, color.B));
            var red = Channel.From(color.R, low, high);
            var green = Channel.From(color.G, low, high);
            var blue = Channel.From(color.B, low, high);
            double step = SizeDip / (double)Size;
            double feather = Math.Max(.23, .64 * step);
            bool dual = shape.EchoOpacity > .001;
            for (int col = 0; col < (Size + 1) / 2; col++)
            {
                double x = SizeDip / 2d - (col + .5) * step;
                var main = new Bend(shape.Main, x);
                var echo = dual ? new Bend(shape.Echo, x) : default;
                for (int row = 0; row < Size; row++)
                {
                    double y = (row + .5) * step - SizeDip / 2d + TipOffset;
                    double coverage = main.Sample(x, y, feather, glow, out double position, out double shine);
                    if (dual && coverage < 1)
                    {
                        double back = echo.Sample(x, y - shape.Gap, feather, glow, out double p, out double s)
                            * shape.EchoOpacity * (1 - coverage);
                        if (back > 0)
                        {
                            double mix = back / (coverage + back);
                            position += (p - position) * mix;
                            shine += (s - shine) * mix;
                            coverage += back;
                        }
                    }
                    uint alpha = (uint)Math.Round(coverage * color.A);
                    if (alpha == 0) continue;
                    double opacity = alpha / 255d;
                    uint pixel = glow
                        ? alpha << 24 | red.Value(position, shine, opacity) << 16
                            | green.Value(position, shine, opacity) << 8 | blue.Value(position, shine, opacity)
                        : alpha << 24 | color.R * alpha / 255 << 16 | color.G * alpha / 255 << 8 | color.B * alpha / 255;
                    int v = direction is ScrollDirection.Down or ScrollDirection.Right ? Size - 1 - row : row;
                    if (direction is ScrollDirection.Up or ScrollDirection.Down)
                    {
                        int start = Size * v;
                        pixels[start + col] = pixels[start + Size - 1 - col] = pixel;
                    }
                    else
                        pixels[col * Size + v] = pixels[(Size - 1 - col) * Size + v] = pixel;
                }
            }
        }
    }
}
