using System;
using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;
using ClickShow.Utility;

namespace ClickShow
{
    internal readonly record struct TrailOptions(bool Enabled, int Speed, int Length, int FadeMs,
        bool Automatic, int Argb, bool Morph = false, bool Glow = false, bool Shaping = false);

    internal readonly record struct TrailInk(int Core, int Edge, float Width, bool Automatic = false, bool Glow = false)
    {
        // Only a near-white smart pointer needs a different light-background
        // response. Fade the correction out on grey, tinted or explicit ink.
        internal float WhiteLight
        {
            get
            {
                if (!Glow || !Automatic) return 0;
                int r = (Core >> 16) & 255, g = (Core >> 8) & 255, b = Core & 255;
                int low = Math.Min(r, Math.Min(g, b));
                int chroma = Math.Max(r, Math.Max(g, b)) - low;
                return GlowMaterial.Smooth(188, 242, low) * (1 - GlowMaterial.Smooth(0, 32, chroma));
            }
        }

        internal static TrailInk Resolve(TrailOptions style, TrailCursorInfo cursor, double dpi,
            TrailCursorInfo schemeArrow = default)
        {
            var reference = schemeArrow.Visible && !schemeArrow.Suppress ? schemeArrow : cursor;
            float width = Math.Clamp(reference.WidthPx * .78f, (float)(9 * dpi), (float)(20 * dpi));
            if (!style.Automatic) return new TrailInk(style.Argb & 0xffffff, style.Argb, width, Glow: style.Glow);

            var fill = Color.FromArgb(reference.BodyArgb);
            // Keep the user's hue. Only luminance changes towards the feathered edge.
            bool light = 299 * fill.R + 587 * fill.G + 114 * fill.B >= 128000;
            int Shade(int channel) => light ? (channel + 2) / 5 : 204 + (channel + 2) / 5;
            var shadow = Color.FromArgb(Shade(fill.R), Shade(fill.G), Shade(fill.B));
            return new TrailInk(fill.ToArgb() & 0xffffff, shadow.ToArgb(), width, true, style.Glow);
        }
    }

    // Shade only the original footprint. The head uses the very same cross-section
    // as the ribbon. No extra off-screen surface or post-process blur is needed.
    internal readonly struct TrailGlow
    {
        internal const int Bands = 16;
        internal const int SolidStart = Bands * 256; // Opaque tip colours after the premultiplied ramps.
        private readonly float _power, _boost, _reach;

        internal static float Acceleration(float energy, float previous, double elapsed) =>
            Math.Clamp((float)((energy - previous) * .06 / Math.Max(.002, elapsed)), -1, 1);

        internal TrailGlow(float energy, float acceleration)
        {
            float brake = Math.Clamp(-acceleration, 0, 1);
            _power = (.40f + .32f * GlowMaterial.Smooth(0, 1, energy)) * (1 - .58f * brake);
            _boost = .28f * Math.Clamp(acceleration, 0, 1);
            _reach = .96f - .48f * brake;
        }

        internal float Power(float fraction) =>
            _power * (1 - GlowMaterial.Smooth(.04f, _reach, fraction))
            + _boost * (1 - GlowMaterial.Smooth(0, .32f, fraction));

        // Difference of unit tangents points *away* from the centre of curvature.
        // Share each offset between neighbours, keeping the hotspot fixed.
        internal static Vector2 Offset(ReadOnlySpan<TrailVertex> path, int index, float width, int mode = 0)
        {
            if (mode == 1 || index <= 0 || index + 1 >= path.Length) return default;
            var p = path[index];
            var a = path[Math.Max(0, index - 2)];
            var b = path[Math.Min(path.Length - 1, index + 2)];
            var incoming = new Vector2(p.X - a.X, p.Y - a.Y);
            var outgoing = new Vector2(b.X - p.X, b.Y - p.Y);
            var normal = incoming / Math.Max(.001f, incoming.Length())
                       - outgoing / Math.Max(.001f, outgoing.Length());
            float turn = normal.Length();
            var offset = normal * (.15f * width * MathF.Sqrt(Math.Max(0, 1 - p.Fraction))
                / Math.Max(.65f, turn));
            if (mode == 2 && (turn is > 0 and < .28f or > 1.5f))
            {
                // Reuse the original tangents. Only attenuate ambiguous turns in the tail.
                float fade = turn < .28f ? 1 - GlowMaterial.Smooth(.10f, .28f, turn)
                    : GlowMaterial.Smooth(1.5f, 1.95f, turn);
                offset *= 1 - fade * TrailFairing.TailWeight(path, index, 2.5f * width);
            }
            return offset;
        }

        internal static float Coverage(float distance, float radius, float dx, float dy,
            float power, out int band)
        {
            float soft = TrailSurface.SoftCoverage(distance, radius);
            float halo = Math.Max(0, 1 - distance / (2.7f * radius + .75f));
            float width = .72f + .36f * radius;
            float spine = Math.Max(0, 1 - (dx * dx + dy * dy) / (width * width));
            float shine = power * spine * spine;
            band = (int)(shine * (Bands - 1) + .5f);
            return soft + (1 - soft) * (.72f * power * halo * halo + .24f * shine);
        }

        // Lift by the same small fraction in every channel. Pure black stays black.
        internal static float LiftAmount(int rgb, int band)
        {
            int peak = Math.Max(rgb >> 16 & 255, Math.Max(rgb >> 8 & 255, rgb & 255));
            return band * (.15f / (Bands - 1)) * Math.Min(1, peak / 96f);
        }
    }

    // Rasterise a continuous tapered ribbon. Adjacent segments contribute their maximum
    // coverage, so a sharp turn or a low mouse polling rate cannot leave bright beads.
    internal sealed class TrailSurface
    {
        private uint[] _palette = new uint[256];
        private TrailInk? _ink;
        private byte[] _coverage = Array.Empty<byte>();
        private CursorField _cursorField;
        // Independent of shaping for replay: 0 original, 1 centred, 2 stabilised.
        public int GlintMode { get; set; }
        public byte[] Pixels { get; private set; } = Array.Empty<byte>();
        public Rectangle Bounds { get; private set; }
        internal void ResetRotation() => _cursorField?.ResetRotation();

        private void Prepare(Rectangle bounds)
        {
            Bounds = bounds;
            int count = bounds.Width * bounds.Height;
            if (_coverage.Length >= count) return;
            int capacity = (int)BitOperations.RoundUpToPowerOf2((uint)count);
            _coverage = new byte[capacity];
            Pixels = new byte[4 * capacity];
        }

        // The original cursor is not part of the fading ribbon. Copy its real
        // premultiplied pixels at the hotspot, including the translucent edges.
        internal bool DrawRestingCursor(CursorImage image, Point hotspot, Rectangle clip, bool overRibbon)
        {
            var bounds = new Rectangle(hotspot.X - image.HotX, hotspot.Y - image.HotY,
                image.Width, image.Height);
            var visible = Rectangle.Intersect(bounds, clip);
            if (visible.Width <= 0 || visible.Height <= 0) return false;
            if (!overRibbon) Prepare(visible);
            else if (!Bounds.Contains(visible)) return false;
            var pixels = MemoryMarshal.Cast<byte, uint>(Pixels.AsSpan());
            for (int y = visible.Top; y < visible.Bottom; ++y)
            {
                var src = image.Pixels.AsSpan((y - bounds.Top) * image.Width + visible.Left - bounds.Left,
                    visible.Width);
                var dst = pixels.Slice((y - Bounds.Top) * Bounds.Width + visible.Left - Bounds.Left, visible.Width);
                if (!overRibbon)
                {
                    src.CopyTo(dst);
                    continue;
                }
                for (int i = 0; i < src.Length; i++)
                {
                    uint s = src[i], d = dst[i];
                    if (s == 0) continue;
                    uint inverse = 255 - (s >> 24);
                    uint Scale(uint c) => (c * inverse + 127) / 255;
                    dst[i] = s + (Scale(d >> 24) << 24 | Scale(d >> 16 & 255) << 16
                        | Scale(d >> 8 & 255) << 8 | Scale(d & 255));
                }
            }
            return true;
        }

        private void SetPalette(TrailInk ink)
        {
            if (_ink is TrailInk current && current.Core == ink.Core && current.Edge == ink.Edge
                && current.Automatic == ink.Automatic && current.Glow == ink.Glow) return;
            _ink = ink;
            var edge = Color.FromArgb(ink.Edge);
            var core = Color.FromArgb(ink.Core);
            float whiteLight = ink.WhiteLight;
            int bands = ink.Glow ? TrailGlow.Bands : 1;
            if (ink.Glow && _palette.Length < TrailGlow.SolidStart)
                _palette = new uint[TrailGlow.SolidStart + TrailGlow.Bands];
            for (int band = 0; band < bands; band++)
            {
                float lift = TrailGlow.LiftAmount(ink.Core, band);
                if (ink.Glow)
                    _palette[TrailGlow.SolidStart + band] = 0xff000000u |
                        (uint)GlowMaterial.Lift(core.R, lift) << 16 |
                        (uint)GlowMaterial.Lift(core.G, lift) << 8 |
                        (uint)GlowMaterial.Lift(core.B, lift);
                for (int i = 1; i < 256; i++)
                {
                    double level = i / 255d;
                    double opacity = level + .74 * level * (1 - level);
                    if (whiteLight > 0)
                    {
                        _palette[band * 256 + i] = LightInk(core, edge, level, opacity,
                            band / (double)(TrailGlow.Bands - 1), whiteLight);
                        continue;
                    }
                    double bright = Math.Clamp((level - .62) / .38, 0, 1);
                    double mix = ink.Automatic ? CometPose.Smooth(.10f, .89f, (float)level)
                        : Math.Clamp((level - .59) / .34, 0, 1);
                    // Give white and black schemes a fine core through contrast alone.
                    // At full coverage the centre retains the actual pointer colour.
                    if (ink.Glow && ink.Automatic)
                        mix *= 1 - .18f * (1 - GlowMaterial.Smooth(.84f, 1, (float)level))
                            * (1 - band / (float)(TrailGlow.Bands - 1));
                    uint alpha = (uint)Math.Round(edge.A * opacity);
                    uint Channel(int a, int b)
                    {
                        var color = a * (1 - mix) + b * mix;
                        if (ink.Glow)
                            color = GlowMaterial.Lift((int)Math.Round(color), lift);
                        else if (!ink.Automatic && ink.Core == (ink.Edge & 0xffffff))
                            color += (255 - color) * bright * .45;
                        return (uint)Math.Round(color * alpha / 255);
                    }
                    _palette[band * 256 + i] = alpha << 24 | Channel(edge.R, core.R) << 16
                        | Channel(edge.G, core.G) << 8 | Channel(edge.B, core.B);
                }
            }
        }

        // Premultiplied RGB sets the light on black. Only alpha minus that
        // signal darkens white. Limit this contrast without tinting a neutral
        // pointer, sampling the desktop, or putting a second spot at the tip.
        private static uint LightInk(Color core, Color edge, double level, double opacity,
            double glint, double amount)
        {
            double t = Math.Clamp((level - .10) / .79, 0, 1);
            double mix = t * t * (3 - 2 * t);
            mix *= 1 - .18 * (1 - amount) * (1 - GlowMaterial.Smooth(.84f, 1, (float)level)) * (1 - glint);
            double Channel(int a, int b)
            {
                double light = opacity * (a + (b - a) * mix) / 255;
                return light + (opacity - light) * (.15 * glint);
            }
            double r = Channel(edge.R, core.R), g = Channel(edge.G, core.G), b = Channel(edge.B, core.B);
            double peak = Math.Max(r, Math.Max(g, b));
            double shadow = Math.Max(0, opacity - peak);
            double soft = Math.Min(shadow, .62 * shadow + .052 * level * level * (1 - glint));
            uint alpha = (uint)Math.Min(255, Math.Round(255 * peak)
                + Math.Round(255 * (shadow + amount * (soft - shadow))));
            return alpha << 24 | (uint)Math.Round(255 * r) << 16
                | (uint)Math.Round(255 * g) << 8 | (uint)Math.Round(255 * b);
        }

        internal void DrawComet(ReadOnlySpan<TrailVertex> path, TrailInk ink, TrailCursorInfo cursor,
            CometPose pose, Rectangle clip, float opacity, float energy = 0, float acceleration = 0)
        {
            if (cursor.Image == null) throw new ArgumentException("Missing cursor image.", nameof(cursor));
            if (_cursorField == null || !ReferenceEquals(_cursorField.Image, cursor.Image))
                _cursorField = new CursorField(cursor.Image, cursor.AnchorX, cursor.AnchorY);
            var tip = new Point((int)path[0].X, (int)path[0].Y);
            var tail = ink with { Width = ink.Width * (1 - .11f * MathF.Sin(MathF.PI * pose.Morph)) };
            int pad = _cursorField.HeadPadding(ink.Glow ? pose.Morph : 0);
            Draw(path, tail, cursor.AnchorX * pose.Pivot, cursor.AnchorY * pose.Pivot, clip,
                opacity * pose.Ribbon, pad, energy, acceleration);
            _cursorField.Blend(MemoryMarshal.Cast<byte, uint>(Pixels.AsSpan()), Bounds, clip, tip, cursor, tail, pose,
                _palette, ink.Glow ? new TrailGlow(energy, acceleration).Power(0) : 0);
        }

        public void Draw(ReadOnlySpan<TrailVertex> path, TrailInk ink, float anchorX, float anchorY,
            Rectangle clip, float visibility = 1, int headPad = 0, float energy = 0, float acceleration = 0)
        {
            SetPalette(ink);
            float x0 = path[0].X, x1 = x0, y0 = path[0].Y, y1 = y0;
            foreach (var p in path)
            {
                x0 = Math.Min(x0, p.X);
                x1 = Math.Max(x1, p.X);
                y0 = Math.Min(y0, p.Y);
                y1 = Math.Max(y1, p.Y);
            }

            int pad = (int)Math.Ceiling(ink.Width * 1.35) + 2;
            if (headPad > pad)
            {
                var extra = headPad - pad;
                x0 = Math.Min(x0, path[0].X - extra);
                x1 = Math.Max(x1, path[0].X + extra);
                y0 = Math.Min(y0, path[0].Y - extra);
                y1 = Math.Max(y1, path[0].Y + extra);
            }
            int left = (int)Math.Floor(x0 + anchorX) - pad, top = (int)Math.Floor(y0 + anchorY) - pad;
            int w = (int)Math.Ceiling(x1 - x0) + 2 * pad + 1;
            int h = (int)Math.Ceiling(y1 - y0) + 2 * pad + 1;
            Prepare(new Rectangle(left, top, w, h));
            int factor = (int)Math.Clamp(visibility * 256 + .5f, 0, 256);
            var area = Rectangle.Intersect(clip, Bounds);
            if (factor == 0 || (uint)ink.Edge >> 24 == 0 || area.IsEmpty)
            {
                Array.Clear(Pixels, 0, 4 * w * h);
                return;
            }
            Array.Clear(_coverage, 0, w * h);
            area.Offset(-left, -top);
            var light = ink.Glow ? new TrailGlow(energy, acceleration) : default;
            var shift = Vector2.Zero;
            var previous = Vector2.Zero;
            for (int i = 1; i < path.Length; i++)
            {
                var a = path[i - 1];
                var b = path[i];
                float dx = b.X - a.X, dy = b.Y - a.Y;
                int steps = Math.Max(1, (int)Math.Ceiling(Math.Max(Math.Abs(dx), Math.Abs(dy)) / 12));
                var endShift = ink.Glow ? TrailGlow.Offset(path, i, ink.Width, GlintMode) : default;
                var delta = steps == 1 ? endShift - shift : (endShift - shift) / steps;
                float step = (b.Fraction - a.Fraction) / steps;
                var span = new Vector2(dx / steps, dy / steps);
                for (int j = 0; j < steps; j++)
                {
                    float fraction = a.Fraction + (b.Fraction - a.Fraction) * j / steps;
                    float power = ink.Glow ? light.Power(fraction) : 0;
                    Stroke(area, a.X - left + anchorX + dx * j / steps,
                        a.Y - top + anchorY + dy * j / steps, span.X, span.Y,
                        fraction, step, ink.Width, ink.Automatic, ink.Glow, shift + j * delta, delta,
                        power, ink.Glow ? light.Power(fraction + step) - power : 0,
                        previous, i == path.Length - 1 && j == steps - 1);
                    previous = span;
                }
                shift = endShift;
            }
            var pixels = MemoryMarshal.Cast<byte, uint>(Pixels.AsSpan());
            var levels = _coverage.AsSpan(0, w * h);
            pixels = pixels[..levels.Length];
            for (int i = 0; i < levels.Length; i++)
            {
                if (levels[i] == 0)
                {
                    // Long diagonal paths leave large empty triangles. Let the
                    // runtime skip transparent runs in vector-sized batches.
                    int skip = levels[i..].IndexOfAnyExcept((byte)0);
                    if (skip < 0)
                    {
                        pixels[i..].Clear();
                        break;
                    }
                    // The blue byte of occupied pixels still holds the glint band.
                    pixels.Slice(i, skip).Clear();
                    i += skip;
                }
                int level = levels[i];
                if (ink.Glow) level |= Pixels[i * 4] << 8;
                uint p = _palette[level];
                if (factor != 256 && p != 0)
                {
                    const uint lanes = 0x00ff00ff;
                    uint rb = (p & lanes) * (uint)factor;
                    uint ag = (p >> 8 & lanes) * (uint)factor;
                    p = (rb >> 8 & lanes) | (ag & 0xff00ff00);
                }
                pixels[i] = p;
            }
        }

        // A one-pixel coverage ramp undersamples the shadow on curved edges. Use
        // the same continuous profile on the ribbon and the rounded cursor tip.
        internal static float SoftCoverage(float distance, float radius)
        {
            if (distance <= .20f * radius) return 1;
            float spread = Math.Max(1.5f, .60f * radius);
            float t = Math.Clamp(.5f + (radius - distance) / (2 * spread), 0, 1);
            float haze = Math.Max(0, 1 - (distance - .20f * radius) / (2.5f * radius + .75f));
            return .92f * t * t * (3 - 2 * t) + .08f * haze * haze;
        }

        private void Stroke(Rectangle area, float x, float y, float dx, float dy,
            float fraction, float step, float width, bool automatic, bool glow,
            Vector2 offset, Vector2 delta, float power, float powerDelta, Vector2 previous, bool last)
        {
            float squared = dx * dx + dy * dy;
            if (squared < .0001f) return;
            float inv = 1 / squared;
            float margin = width * 1.35f * MathF.Sqrt(Math.Max(0, 1 - fraction)) + 1;
            int startX = Math.Max(area.Left, (int)(x + Math.Min(0, dx) - margin));
            int endX = Math.Min(area.Right, (int)(x + Math.Max(0, dx) + margin + 1));
            int startY = Math.Max(area.Top, (int)(y + Math.Min(0, dy) - margin));
            int endY = Math.Min(area.Bottom, (int)(y + Math.Max(0, dy) + margin + 1));
            // Only the distance across the ribbon contributes to its width.
            // Project that radius onto each axis, keeping the wider normal
            // at a join. Leave full caps at the ends and on sign changes.
            if (margin > 5 && squared > .25f)
            {
                float normal = (margin + 1) / MathF.Sqrt(squared);
                float prevSquared = previous.LengthSquared();
                float prior = prevSquared > .25f ? (margin + 1) / MathF.Sqrt(prevSquared) : 0;

                void ClipAxis(ref int start, ref int end, float pos, float advance, float cross,
                    float previousAdvance, float previousCross)
                {
                    // Along a straight axis only pixel centres between caps can contribute.
                    // Keep more than the .01 overlap used by the projection tests.
                    if (!last && cross == 0 && previousCross == 0 && advance * previousAdvance > 0
                        && MathF.Abs(advance) >= 1 && MathF.Abs(previousAdvance) >= 1)
                    {
                        start = Math.Max(start, (int)(pos + Math.Min(0, advance) + .45f));
                        end = Math.Min(end, (int)(pos + Math.Max(0, advance) + .55f));
                        return;
                    }
                    float reach = MathF.Abs(cross) * normal + .5f;
                    if (!last)
                    {
                        if (advance > 0) end = Math.Min(end, (int)(pos + advance + reach + 1));
                        if (advance < 0) start = Math.Max(start, (int)(pos + advance - reach));
                    }
                    if (prior == 0 || previousAdvance * advance <= 0) return;
                    float joint = Math.Max(reach, MathF.Abs(previousCross) * prior + .5f);
                    if (advance > 0) start = Math.Max(start, (int)(pos - joint));
                    else end = Math.Min(end, (int)(pos + joint + 1));
                }

                ClipAxis(ref startX, ref endX, x, dx, dy, previous.X, previous.Y);
                ClipAxis(ref startY, ref endY, y, dy, dx, previous.Y, previous.X);
            }

            // Trim empty triangles on diagonals. Leave one pixel of slack; the
            // exact cap tests below still own all joins, including reversals.
            bool narrow = endX - startX >= 16 && MathF.Abs(dx) >= 1 && MathF.Abs(dy) >= 1;
            bool join = narrow && dx * previous.X > 0 && MathF.Abs(previous.X) >= 1;
            var coverageMap = _coverage;
            var pixels = Pixels;
            for (int row = startY; row < endY; row++)
            {
                float ry = row + .5f - y;
                float alongY = ry * dy, priorY = ry * previous.Y;
                int left = startX, right = endX;
                if (narrow)
                {
                    if (!last)
                    {
                        float cap = x + (squared + .01f - alongY) / dx;
                        if (dx > 0) right = Math.Min(right, (int)cap + 2);
                        else left = Math.Max(left, (int)cap - 1);
                    }
                    if (join)
                    {
                        float a = x + (-.01f - alongY) / dx;
                        float b = x + (-.01f - priorY) / previous.X;
                        if (dx > 0) left = Math.Max(left, (int)Math.Min(a, b) - 1);
                        else right = Math.Min(right, (int)Math.Max(a, b) + 2);
                    }
                }
                int index = row * Bounds.Width + left;
                for (int col = left; col < right; col++, index++)
                {
                    float rx = col + .5f - x;
                    float along = rx * dx + alongY;
                    // The next span owns its start cap. Only shade the
                    // exposed wedge at a bend, not every overlapping disc.
                    // A tiny overlap covers rounding at subpixel joins.
                    if (!last && along > squared + .01f) continue;
                    if (along < -.01f && rx * previous.X + priorY < -.01f) continue;
                    float u = Math.Clamp(along * inv, 0, 1);
                    float px = rx - u * dx, py = ry - u * dy;
                    float remaining = 1 - (fraction + step * u);
                    float taper = MathF.Sqrt(Math.Max(0, remaining));
                    float r = .5f * width * taper;
                    float distanceSquared = px * px + py * py;
                    float coverage;
                    if (glow)
                    {
                        float reach = 2.7f * r + .75f;
                        if (distanceSquared > reach * reach) continue;
                        coverage = TrailGlow.Coverage(MathF.Sqrt(distanceSquared), r, px - offset.X - u * delta.X,
                            py - offset.Y - u * delta.Y, power + u * powerDelta, out int band);
                        // Reuse the output blue byte as a temporary band index. Coverage
                        // zero means first contact, so stale BGRA cannot leak across frames.
                        int slot = index * 4;
                        if (coverageMap[index] == 0 || band > pixels[slot]) pixels[slot] = (byte)band;
                    }
                    else if (automatic) coverage = SoftCoverage(MathF.Sqrt(distanceSquared), r);
                    else
                    {
                        float distance = MathF.Sqrt(distanceSquared);
                        float core = Math.Clamp(r + .55f - distance, 0, 1);
                        float haze = Math.Max(0, 1 - distance / (2.7f * r + .75f));
                        coverage = core * .78f + .22f * haze * haze;
                    }
                    float value = coverage * taper * 255;
                    if (value > coverageMap[index]) coverageMap[index] = (byte)Math.Min(255, value);
                }
            }
        }
    }
}
