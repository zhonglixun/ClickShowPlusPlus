using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace ClickShow
{
    // One material sample per pixel, including where the moving glint meets the rim.
    // The user's alpha is applied once by the layered window, after shading.
    internal sealed class GlowContour
    {
        internal readonly record struct Light(float Heading, float Stretch, float Breath,
            float Boost, float HaloGain, float Sweep = 0, float Fade = 0)
        {
            public static Light Contact(float heading, float stretch, float breath, float handoff, float age)
            {
                // Let a held press return to its normal light before it finishes settling.
                float energy = Math.Clamp(handoff, 0, 1) * (1 - GlowMaterial.Smooth(0, .13f, age));
                float gain = handoff < 0 ? .8f + .2f * GlowMaterial.Smooth(.06f, .13f, age) : 1;
                return new Light(heading, stretch, breath, energy, gain);
            }

            public Light Expand(float progress, float eased)
            {
                float remaining = Math.Max(0, 1 - 2 * progress);
                return this with
                {
                    Stretch = Stretch * remaining * remaining * remaining,
                    Breath = Breath * (1 - GlowMaterial.Smooth(0, .55f, progress)),
                    Boost = Boost * (1 - GlowMaterial.Smooth(0, .38f, progress)),
                    // Follow the expanding radius, with some drift even near the easing plateau.
                    Sweep = .82f * eased + .38f * progress,
                    Fade = GlowMaterial.Smooth(.1f, 1, progress)
                };
            }
        }

        // Samples are indexed by the projection onto the light axis, in [-1, 1].
        // The hue ramp and the narrow reflection rotate together. Neither needs per-pixel trig.
        internal readonly record struct Tint(float R, float G, float B, float Reflection = 0)
        {
            public Tint(Color color) : this(color.R / 255f, color.G / 255f, color.B / 255f) { }

            public uint Pixel(float lift, int alpha)
            {
                float white = alpha * lift + .5f;
                float pigment = alpha * (1 - lift);
                return (uint)alpha << 24 | (uint)(R * pigment + white) << 16
                    | (uint)(G * pigment + white) << 8 | (uint)(B * pigment + white);
            }
        }

        private readonly Tint[] _ramp = new Tint[257];
        private byte[] _pixels = Array.Empty<byte>();

        public GlowContour(int argb) => SetColor(argb);

        /// <summary>
        /// The five real ramp stops used by the Glow material, in tail-to-tip order.
        /// UI swatches use these same stops so a colour chip reflects the material
        /// instead of pretending the configured hue remains a flat fill.
        /// </summary>
        internal static Color[] MaterialStops(int argb)
        {
            var color = Color.FromArgb(argb);
            return new[]
            {
                Rotate(color, 24, .10f),
                color,
                Rotate(color, -12, .08f),
                Rotate(color, -16, .18f),
                Rotate(color, -10, .12f)
            };
        }

        public void SetColor(int argb)
        {
            var stops = MaterialStops(argb);
            var tail = stops[0];
            var color = stops[1];
            var cool = stops[2];
            var rim = stops[3];
            var tip = stops[4];
            // Keep the original five gradient stops. Part of the white at the fourth stop
            // now comes from the moving reflection so it can respond to breath and handoff.
            FillRamp(0, 82, tail, color);
            FillRamp(82, 184, color, cool);
            FillRamp(184, 238, cool, rim);
            FillRamp(238, 256, rim, tip);
        }

        // Rotation about the neutral axis leaves black, grey and white achromatic.
        private static Color Rotate(Color color, float degrees, float lift)
        {
            float angle = degrees * (MathF.PI / 180);
            float cos = MathF.Cos(angle), sin = MathF.Sin(angle) / MathF.Sqrt(3);
            float grey = (color.R + color.G + color.B) / 3f;
            int Channel(int value, int difference)
            {
                float rotated = grey + (value - grey) * cos + difference * sin;
                return GlowMaterial.Lift(Math.Clamp((int)MathF.Round(rotated), 0, 255), lift);
            }
            return Color.FromArgb(Channel(color.R, color.B - color.G),
                Channel(color.G, color.R - color.B), Channel(color.B, color.G - color.R));
        }

        private void FillRamp(int first, int last, Color from, Color to)
        {
            for (int i = first; i <= last; i++)
            {
                float t = (float)(i - first) / (last - first);
                float facing = Math.Max(0, (i - 128) / 128f);
                float fourth = facing * facing * facing * facing;
                _ramp[i] = new Tint((from.R + (to.R - from.R) * t) / 255f,
                    (from.G + (to.G - from.G) * t) / 255f, (from.B + (to.B - from.B) * t) / 255f,
                    fourth * fourth * fourth);
            }
        }

        public byte[] Draw(int size, float radius, float stroke, float dpi, Light light)
        {
            int bytes = checked(size * size * 4);
            if (_pixels.Length < bytes) _pixels = new byte[bytes];
            var pixels = MemoryMarshal.Cast<byte, uint>(_pixels.AsSpan(0, bytes));
            pixels.Clear();
            if (!(radius > 0) || !float.IsFinite(radius)) return _pixels;

            float half = stroke * .5f;
            float reach = half + (4.7f + .45f * light.Breath - 2.05f * light.Fade) * dpi;
            float feather = .58f + .42f * dpi * light.Fade;
            float halo = (.27f + .1f * light.Breath) * light.HaloGain * (1 - .56f * light.Fade);
            float shine = (.30f + .13f * light.Breath + .22f * light.Boost) * (1 - .65f * light.Fade);
            float glintAngle = -1.99f + .22f * light.Breath + light.Sweep;
            float hx = MathF.Cos(glintAngle), hy = MathF.Sin(glintAngle);

            // The second harmonic elongates both ends. The third favours the leading edge.
            // Limit the deformation, not the user's radius, when an elastic wave reaches the DIB edge.
            float center = size * .5f;
            float amplitude = Math.Min(radius * light.Stretch, Math.Max(0, center - reach - radius) / .196f);
            float stretch = amplitude / Math.Max(.5f, radius);
            float dx = stretch > 0 ? MathF.Cos(light.Heading) : 0;
            float dy = stretch > 0 ? MathF.Sin(light.Heading) : 0;
            float extent = .196f * amplitude + reach;
            float outer = radius + extent, inner = Math.Max(0, radius - extent);
            float invReach = 1 / reach;
            int firstRow = Math.Max(0, (int)(center - outer));
            for (int y = firstRow; y < size - firstRow; y++)
            {
                float py = y + .5f - center;
                float outerX = MathF.Sqrt(Math.Max(0, outer * outer - py * py));
                float innerX = MathF.Sqrt(Math.Max(0, inner * inner - py * py));
                int start = Math.Max(0, (int)(center - outerX));
                int gap = innerX >= 1 ? (int)MathF.Ceiling(center - innerX) : size;
                if (gap <= start) continue;
                int end = size - start;
                float vertical = py * hy;
                int row = y * size;
                for (int x = start; x < end; x++)
                {
                    // Scan only the two spans intersecting the ring, including an odd center pixel.
                    if (x == gap) x = size - gap;
                    float px = x + .5f - center;
                    float distance = MathF.Sqrt(px * px + py * py);
                    float invDistance = 1 / Math.Max(.5f, distance);
                    float edge = distance - radius;
                    float front = 0;
                    if (amplitude > 0)
                    {
                        float u = (px * dx + py * dy) * invDistance;
                        edge -= amplitude * (.155f * (2 * u * u - 1) + .041f * u * (4 * u * u - 3));
                        front = Math.Max(0, u);
                        front *= front;
                    }
                    edge = MathF.Abs(edge);
                    if (edge >= reach) continue;

                    int index = (int)(128.5f + 128 * ((px * hx + vertical) * invDistance));
                    ref readonly var tint = ref _ramp[index];
                    float focus = tint.Reflection * (1 - stretch) + stretch * front * front * front;
                    float core = 1 - GlowMaterial.Smooth(half - feather, half + feather, edge);
                    float falloff = 1 - edge * invReach;
                    float glow = halo * falloff * falloff * (1 + (.48f + .24f * light.Boost) * focus);
                    int alpha = (int)(255 * (core + (1 - core) * glow) + .5f);
                    float lift = (.055f * light.Breath + (shine + .12f * stretch) * focus) * core;
                    pixels[row + x] = tint.Pixel(lift, alpha);
                }
            }
            return _pixels;
        }
    }
}
