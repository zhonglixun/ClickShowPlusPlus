using System;
using System.Buffers;
using System.Drawing;
using System.Runtime.InteropServices;

namespace ClickShow
{
    // Driven entirely by the effects thread's clock (seconds), never by a hook or a private timer.
    internal sealed class FocusBeacon : IDisposable
    {
        private const float GatherSeconds = .32f, FadeSeconds = .50f;
        private const double IdleSeconds = 6;
        private const int FieldRadius = 224, MaxPixels = 1024;
        private readonly Layer _lens = new(), _shade = new();
        private NativeLayeredWindow _screen;
        private ScreenShade _lastScreen;
        private bool _screenUnavailable;
        private double _start, _release;
        private Point? _origin, _idleAnchor;
        private bool _followUntilIdle, _sawDown, _disposed;
        private int _rgb;
        private GlowContour.Tint[] _ramp;

        public bool Active { get; private set; }

        public void Trigger(double now, bool followUntilIdle = false)
        {
            if (_disposed || !double.IsFinite(now)) return;
            _start = now;
            _followUntilIdle = followUntilIdle;
            _release = followUntilIdle ? now + IdleSeconds : double.PositiveInfinity;
            _origin = _idleAnchor = null;
            _sawDown = false;
            _screenUnavailable = false;
            Active = true;
        }

        internal bool DismissOnClick(Point point, double now)
        {
            if (!Active || !_followUntilIdle || !double.IsFinite(now) || now < _start || now >= _release) return false;
            _release = now;
            _origin = point;
            return true;
        }

        public bool Render(Point point, double dpi, int argb, double now, bool held, Rectangle bounds, bool fullScreen)
        {
            if (!TryFrame(point, dpi, argb, now, held, bounds, out var lens, out var shade))
                return false;

            if (fullScreen && !_screenUnavailable && ScreenShade.CanCover(lens))
            {
                var mask = ScreenShade.FromLens(lens);
                try
                {
                    // Create the backdrop first so the luminous rim always stays above it.
                    if (_screen == null)
                    {
                        _shade.Clear();
                        _lens.Clear();
                        _screen = new NativeLayeredWindow();
                    }
                    if (mask == _lastScreen || _screen.PresentScreenShade(mask, _lastScreen))
                    {
                        _lastScreen = mask;
                        if (!_lens.Present(lens)) Clear();
                        return Active;
                    }
                }
                catch (InvalidOperationException ex) { Utility.AppLog.Warn(ex.Message); }
                _screenUnavailable = true;
            }

            // Fall back to the original local effect if a monitor surface is unavailable.
            ClearScreen();
            if (!_lens.Present(lens) || !_shade.Present(shade)) Clear();
            return Active;
        }

        // Headless path: step a separate instance with the same input as Render. Draw the
        // sprites in return order, applying each Opacity once and clipping Area to Clip.
        internal bool TryFrame(Point point, double dpi, int argb, double now, bool held, Rectangle bounds,
            out Sprite lens, out Sprite shade)
        {
            lens = shade = default;
            if (!Active) return false;
            int alpha = (int)((uint)argb >> 24);
            if (!double.IsFinite(now) || bounds.Width <= 0 || bounds.Height <= 0 || alpha == 0)
            {
                Clear();
                return false;
            }

            float scale = double.IsFinite(dpi) && dpi > 0 ? (float)Math.Clamp(dpi, .5, 4) : 1;
            if (_followUntilIdle)
            {
                // Measure from the last meaningful move, not the previous frame, so slow motion counts.
                _idleAnchor ??= point;
                if (now < _release && TrailMotion.Distance(_idleAnchor.Value, point) >= 3 * scale)
                {
                    _idleAnchor = point;
                    _release = now + IdleSeconds;
                }
            }
            else
            {
                // A complete tap can fall between frames. Never manufacture a hold from that delay.
                if (!held && double.IsPositiveInfinity(_release)) _release = _sawDown ? now : _start;
                _sawDown |= held;
            }
            double age = Math.Max(0, now - _start);
            double contact = Math.Max(0, Math.Min(now, _release) - _start);
            double tail = now - Math.Max(_start + .40, _release);
            if (tail >= FadeSeconds)
            {
                Clear();
                return false;
            }
            // Once the wave breaks, leave it at the release point rather than dragging it.
            if (tail >= 0 || _origin.HasValue)
            {
                _origin ??= point;
                if (!bounds.Contains(_origin.Value))
                {
                    Clear();
                    return false;
                }
                point = _origin.Value;
            }

            int rgb = argb & 0xFFFFFF;
            if (_ramp == null || rgb != _rgb)
            {
                _ramp = BuildRamp(rgb);
                _rgb = rgb;
            }

            float gather = 1 - GlowMaterial.Smooth(0, GatherSeconds, (float)age);
            float fade = GlowMaterial.Smooth(0, FadeSeconds, (float)tail);
            float attack = GlowMaterial.Smooth(0, .075f, (float)age);
            float breath = (float)NativeClickIndicator.EvaluateBreathingWave(contact - GatherSeconds);
            float t = Math.Max(0, (float)tail / FadeSeconds);
            // Start at rest, then join the original wave at 100 ms with matching velocity.
            float launch = Math.Min(1, 5 * t);
            t *= launch * (2 - launch);
            // The light and the opening in the shade travel together. Leave room for the feather.
            float travel = t * (1.6f - .6f * t) * (Math.Min(FieldRadius, MaxPixels / (2 * scale)) - 84);
            float field = GlowMaterial.Smooth(.24f, .54f, (float)contact);
            var light = new Light(_ramp, gather, breath, (float)age, field, fade);
            lens = new Sprite(point, bounds, scale, (byte)Math.Round(alpha * attack * (1 - fade)), light, travel);

            float dim = field * (1 - GlowMaterial.Smooth(.06f, FadeSeconds, (float)(now - _release)));
            shade = new Sprite(point, bounds, scale, (byte)Math.Round(alpha * dim), null, travel);
            return true;
        }

        private void ClearScreen()
        {
            _screen?.Dispose();
            _screen = null;
            _lastScreen = default;
        }

        public void Clear()
        {
            Active = false;
            ClearScreen();
            _lens.Clear();
            _shade.Clear();
            _ramp = null;
        }

        public void Dispose()
        {
            Clear();
            _disposed = true;
        }

        internal readonly record struct Light(GlowContour.Tint[] Ramp, float Gather, float Breath, float Flow, float Field, float Fade);

        // Physical monitor pixels, not the virtual desktop or the work area.
        internal readonly record struct ScreenShade(Rectangle Bounds, Point Center, float Radius, float Dpi, byte Opacity)
        {
            private const uint Black = 0xFF000000;

            // Cap the optional DIB at 144 MiB (including 8K displays).
            internal static bool CanCover(Sprite lens) => lens.Clip.Contains(lens.Center) &&
                (long)lens.Clip.Width * lens.Clip.Height <= 36 * 1024 * 1024;

            internal static ScreenShade FromLens(Sprite lens)
            {
                var light = lens.Optics.Value;
                // Only the aperture starts wide. Meet the original rim as its gather ends.
                float start = Math.Max(82, .5f * Math.Min(lens.Clip.Width, lens.Clip.Height) / lens.Dpi);
                float radius = 52 + (start - 52) * light.Gather + lens.Travel;
                return new(lens.Clip, lens.Center, radius, lens.Dpi,
                    (byte)Math.Round(255 * (1 - light.Fade) * GlowMaterial.Smooth(0, .26f, light.Flow)));
            }

            private Rectangle Opening
            {
                get
                {
                    int half = (int)MathF.Ceiling((Radius + 18) * Dpi);
                    var area = new Rectangle(Center.X - Bounds.Left - half, Center.Y - Bounds.Top - half, 2 * half, 2 * half);
                    return Rectangle.Intersect(area, new Rectangle(Point.Empty, Bounds.Size));
                }
            }

            internal Rectangle Paint(Span<uint> pixels, ScreenShade previous)
            {
                if (previous == this) return Rectangle.Empty;
                int width = Bounds.Width;
                var screen = new Rectangle(Point.Empty, Bounds.Size);
                var opening = Opening;
                bool reset = previous.Bounds != Bounds;
                if (reset) pixels[..(width * Bounds.Height)].Fill(Black);
                else
                {
                    var old = previous.Opening;
                    for (int y = old.Top; y < old.Bottom; y++)
                        pixels.Slice(y * width + old.Left, old.Width).Fill(Black);
                }

                // Clear the wide opening in spans; only shade the two mirrored feather bands.
                int cx = Center.X - Bounds.Left, cy = Center.Y - Bounds.Top;
                float inner = (Radius - 2) * Dpi, outer = (Radius + 18) * Dpi;
                for (int y = opening.Top; y < opening.Bottom; y++)
                {
                    float dy = y + .5f - cy;
                    int clear = (int)MathF.Sqrt(Math.Max(0, inner * inner - dy * dy));
                    int extent = (int)MathF.Ceiling(MathF.Sqrt(Math.Max(0, outer * outer - dy * dy)));
                    var row = pixels.Slice(y * width, width);
                    row[Math.Max(0, cx - clear)..Math.Min(width, cx + clear)].Clear();
                    for (int x = clear; x < extent; x++)
                    {
                        float dx = x + .5f;
                        float a = GlowMaterial.Smooth(inner * inner, outer * outer, dx * dx + dy * dy);
                        uint pixel = (uint)(255 * a + .5f) << 24;
                        if (cx - 1 - x >= 0) row[cx - 1 - x] = pixel;
                        if (cx + x < width) row[cx + x] = pixel;
                    }
                }
                // Constant alpha changes affect the entire monitor, not just the moving aperture.
                return reset || previous.Opacity != Opacity ? screen : Rectangle.Union(previous.Opening, opening);
            }
        }

        internal readonly record struct Sprite(Point Center, Rectangle Clip, float Dpi, byte Opacity, Light? Optics, float Travel)
        {
            // Match NativeLayeredWindow's DIB alignment for a single contiguous copy.
            internal int Size => ((int)MathF.Ceiling(Optics.HasValue && Travel == 0
                ? 224 * Dpi : Math.Min(2 * FieldRadius * Dpi, MaxPixels)) + 31) & ~31;
            internal Rectangle Area => new(Center.X - Size / 2, Center.Y - Size / 2, Size, Size);

            // Top-down premultiplied BGRA, before the layered window's SourceConstantAlpha.
            internal void Draw(Span<uint> pixels)
            {
                int size = Size;
                pixels = pixels[..(size * size)];
                if (Optics is Light light) DrawLens(pixels, size, Dpi, light, Travel);
                else DrawShade(pixels, size, Dpi, Travel);
            }
        }

        private sealed class Layer
        {
            private NativeLayeredWindow _window;
            private Sprite _last;

            internal bool Present(Sprite sprite)
            {
                if (_last == sprite) return true;
                var area = sprite.Area;
                // Work-area clips may exclude the tip itself while the user crosses the taskbar.
                if (sprite.Opacity == 0 || !sprite.Clip.IntersectsWith(area))
                {
                    if (_last.Opacity != 0) _window.Hide();
                    _last = default;
                    return true;
                }
                _window ??= new NativeLayeredWindow();
                _window.Clip = sprite.Clip;
                if (_last.Dpi == sprite.Dpi && _last.Optics == sprite.Optics && _last.Travel == sprite.Travel)
                {
                    _window.Present(area.X, area.Y, sprite.Opacity);
                }
                else
                {
                    int bytes = area.Width * area.Height * 4;
                    var buffer = ArrayPool<byte>.Shared.Rent(bytes);
                    try
                    {
                        sprite.Draw(MemoryMarshal.Cast<byte, uint>(buffer.AsSpan(0, bytes)));
                        if (!_window.PresentPixels(buffer, area.Width, area.Height, area.X, area.Y, sprite.Opacity))
                            return false;
                    }
                    finally { ArrayPool<byte>.Shared.Return(buffer); }
                }
                _last = sprite;
                return true;
            }

            internal void Clear()
            {
                _window?.Dispose();
                _window = null;
                _last = default;
            }
        }

        // The two ends of the same light carry different hues and unequal specular peaks.
        private static GlowContour.Tint[] BuildRamp(int rgb)
        {
            var stops = GlowContour.MaterialStops(rgb);
            var basis = stops[1];
            var ramp = new GlowContour.Tint[257];
            for (int i = 0; i < ramp.Length; i++)
            {
                float t = Math.Abs(i - 128) / 128f;
                var end = i < 128 ? stops[0] : stops[3];
                float fourth = t * t * t * t;
                float peak = fourth * fourth * fourth * fourth;
                ramp[i] = new GlowContour.Tint(
                    (basis.R + (end.R - basis.R) * t) / 255f,
                    (basis.G + (end.G - basis.G) * t) / 255f,
                    (basis.B + (end.B - basis.B) * t) / 255f,
                    .04f + .13f * fourth + (i < 128 ? .39f : .70f) * peak);
            }
            return ramp;
        }

        private static void DrawLens(Span<uint> pixels, int size, float dpi, Light light, float travel)
        {
            pixels.Clear();
            float gather = light.Gather, breath = light.Breath;
            float radius = 52 + 30 * gather * gather + 1.7f * breath + travel;
            float angle = -2.22f - 1.24f * gather + 2.55f * light.Flow;
            float hx = MathF.Cos(angle), hy = MathF.Sin(angle);
            float drift = .66f + 1.36f * light.Flow;
            float dx = MathF.Cos(drift), dy = MathF.Sin(drift);
            var tint = light.Ramp[128];
            float pearl = GlowMaterial.Smooth(.76f, .88f, Math.Min(tint.R, Math.Min(tint.G, tint.B)));
            // The contrast shadow belongs to the stationary lens, not to the wave.
            float open = GlowMaterial.Smooth(0, 14, travel);
            float depth = (.17f + .36f * pearl) * (1 - open);
            // A tap has no dimmed field to separate white light from white paper.
            float relief = .16f * pearl * open * (1 - light.Field);
            float spread = GlowMaterial.Smooth(0, 50, travel);
            float flank = (1 - gather) * (1 - spread);
            float reach = 27 + 23 * flank;
            float inner = radius - 8 * gather - 14 - Math.Max(18 * spread, depth > 0 ? travel : 0);
            float outer = radius + 8 * gather + reach;
            float step = 1 / dpi, aa = .66f * step + 1.65f * spread;
            int half = size / 2, first = Math.Max(0, half - (int)MathF.Ceiling(outer * dpi));

            for (int y = first; y < size - first; y++)
            {
                float py = (y + .5f - half) * step;
                // Skip the clear middle, especially as the wave expands on high-DPI displays.
                int start = Math.Max(0, half - (int)MathF.Ceiling(MathF.Sqrt(Math.Max(0, outer * outer - py * py)) * dpi));
                int gap = (int)(MathF.Sqrt(Math.Max(0, inner * inner - py * py)) * dpi);
                for (int x = start; x < size - start; x++)
                {
                    if (x == half - gap) x += 2 * gap;
                    float px = (x + .5f - half) * step;
                    float distance = MathF.Sqrt(px * px + py * py);
                    float offset = distance - radius;
                    if (offset > 27 + 8 * gather && MathF.Abs(py + .21f * px) > 22) continue;
                    float inv = 1 / distance;
                    float u = (px * hx + py * hy) * inv;
                    float v = (py * hx - px * hy) * inv;
                    float w = (px * dx + py * dy) * inv;
                    // Faster inner current, slower outer caustic. Neither rotates the silhouette.
                    float hot = .5f + .5f * u;
                    hot *= hot;
                    hot *= hot;
                    float arc = w * w;
                    float lightness = .12f + .63f * hot + .25f * arc;
                    offset += 16 * gather * u * v;
                    float edge = MathF.Abs(offset);
                    float width = .36f + .65f * lightness;
                    float core = 1 - GlowMaterial.Smooth(width - aa, width + aa, edge);
                    float rim = (.62f + .38f * lightness) * core;
                    if (spread < 1)
                    {
                        float silk = MathF.Abs(offset - (4.1f - 3.7f * v + 1.6f * w));
                        float thread = MathF.Abs(offset - (7.2f + 8.5f * u * v - 4.5f * w));
                        float rays = (.11f + .82f * hot) * (1 - GlowMaterial.Smooth(0, 1.6f + aa, silk))
                                   + .62f * arc * arc * (1 - GlowMaterial.Smooth(0, .72f + aa, thread));
                        // Light skims the two shoulders of the lens without crossing the pointer.
                        float plane = MathF.Abs(py + .21f * px - 2.8f * v - .0027f * offset * offset);
                        float wing = flank * (.48f + .52f * hot) * (1 - GlowMaterial.Smooth(0, offset < 0 ? 7 : reach, edge))
                            * (.71f * (1 - GlowMaterial.Smooth(0, 1.6f + aa, plane))
                             + .60f * (1 - GlowMaterial.Smooth(0, 12, plane)));
                        rim += rays * (1 - spread) + wing;
                    }
                    float bloom = Math.Max(0, 1 - edge / (offset < 0 ? 10 + 22 * spread : 13 + 12 * lightness));
                    float halo = (.08f + .92f * lightness + .10f * breath + .30f * spread) * bloom * bloom;
                    float energy = 1 - gather * (1 - u * u * u * u);
                    int alpha = (int)(255 * energy * Math.Min(1, rim + halo) + .5f);

                    float shadow = relief * bloom;
                    if (depth > 0)
                    {
                        float fixedEdge = offset + travel;
                        shadow += depth * energy * (1 - GlowMaterial.Smooth(0, fixedEdge < 0 ? 13 : 27, MathF.Abs(fixedEdge)));
                    }
                    uint under = (uint)((255 - alpha) * shadow + .5f) << 24;
                    ref readonly var color = ref light.Ramp[(int)(128.5f + 128 * u)];
                    float reflection = Math.Min(1, rim) * color.Reflection;
                    reflection += (1 - reflection) * pearl * open * core;
                    pixels[y * size + x] = color.Pixel(reflection, alpha) + under;
                }
            }
        }

        // Reveal the existing field rather than painting a dark stroke around the moving rim.
        private static void DrawShade(Span<uint> pixels, int size, float dpi, float travel)
        {
            int half = size / 2;
            float edge = half / dpi - 1;
            float open = GlowMaterial.Smooth(0, 14, travel);
            for (int y = 0; y < half; y++)
            {
                float py = (y + .5f) / dpi;
                int top = (half - y - 1) * size, bottom = (half + y) * size;
                for (int x = 0; x < half; x++)
                {
                    float px = (x + .5f) / dpi;
                    float r = MathF.Sqrt(px * px + py * py);
                    float density = GlowMaterial.Smooth(54, 72, r) * (1 - GlowMaterial.Smooth(80, edge, r));
                    float d = r - (53 + travel);
                    if (open > 0 && d < 12)
                    {
                        float field = .29f * GlowMaterial.Smooth(-72, -3, d) + .71f * GlowMaterial.Smooth(-3, 12, d);
                        float transmission = GlowMaterial.Smooth(.3f, 2.8f, MathF.Abs(d));
                        density *= 1 - open * (1 - field * transmission);
                    }
                    uint pixel = (uint)(74 * density + .5f) << 24;
                    int left = half - x - 1, right = half + x;
                    pixels[top + left] = pixels[top + right] = pixels[bottom + left] = pixels[bottom + right] = pixel;
                }
            }
        }
    }
}
