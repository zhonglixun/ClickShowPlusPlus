using System;
using System.Drawing;
using ClickShow.Utility;

namespace ClickShow
{
    // Distance to the actual cursor silhouette, in source pixels. One field per sampled
    // shape. The one-pixel transparent border also handles tightly cropped .cur files.
    internal sealed class CursorField
    {
        private const float RoundMorph = .94f;
        private readonly int _stride, _rows;
        private readonly float[] _field;
        private readonly uint[] _colors;
        private float? _turn;
        public CursorImage Image { get; }
        public float Extent { get; }

        // A fully round head no longer needs room for the rotated source silhouette.
        internal int HeadPadding(float morph) =>
            morph >= RoundMorph ? 0 : (int)MathF.Ceiling(Extent) + 2;

        public CursorField(CursorImage image, float anchorX, float anchorY)
        {
            Image = image;
            _stride = image.Width + 2;
            _rows = image.Height + 2;
            _field = new float[_stride * _rows];
            _colors = new uint[_field.Length];
            for (int y = 0; y < image.Height; y++)
                Array.Copy(image.Pixels, y * image.Width, _colors, (y + 1) * _stride + 1, image.Width);

            float extentSq = 0;
            for (int y = 0; y < _rows; y++)
            for (int x = 0; x < _stride; x++)
            {
                int i = y * _stride + x;
                int a = (int)(_colors[i] >> 24);
                if (a > 1)
                {
                    float dx = x - 1 - image.HotX - anchorX, dy = y - 1 - image.HotY - anchorY;
                    extentSq = Math.Max(extentSq, dx * dx + dy * dy);
                }
                bool inside = a >= 128;
                bool edge = (x > 0 && Inside(i - 1) != inside)
                    || (y > 0 && Inside(i - _stride) != inside)
                    || (x + 1 < _stride && Inside(i + 1) != inside)
                    || (y + 1 < _rows && Inside(i + _stride) != inside);
                _field[i] = edge ? MathF.Abs(.5f - a / 255f) : 512;
            }
            Extent = MathF.Sqrt(extentSq) + 2;
            Sweep(1);
            Sweep(-1);
            for (int i = 0; i < _field.Length; i++)
                if (Inside(i)) _field[i] = -_field[i];
        }

        private bool Inside(int i) => _colors[i] >= 0x80000000u;

        private void Sweep(int step)
        {
            for (int iy = 0; iy < _rows; iy++)
            for (int ix = 0; ix < _stride; ix++)
            {
                int n = iy * _stride + ix;
                int i = step == 1 ? n : _field.Length - 1 - n;
                float d = _field[i];
                if (ix > 0) d = Math.Min(d, _field[i - step] + 1);
                if (iy > 0)
                {
                    int above = i - step * _stride;
                    d = Math.Min(d, _field[above] + 1);
                    if (ix > 0) d = Math.Min(d, _field[above - step] + 1.414214f);
                    if (ix + 1 < _stride) d = Math.Min(d, _field[above + step] + 1.414214f);
                }
                _field[i] = d;
            }
        }

        // Both samples use the same bilinear footprint. At rest the result is exactly
        // the original pixel, including semitransparent decoration and outlines.
        private float Sample(float x, float y, out uint color)
        {
            float px = Math.Clamp(x, 0, _stride - 1.001f);
            float py = Math.Clamp(y, 0, _rows - 1.001f);
            int i = (int)py * _stride + (int)px;
            float u = px - (int)px, v = py - (int)py;
            float d0 = _field[i] + u * (_field[i + 1] - _field[i]);
            float d1 = _field[i + _stride] + u * (_field[i + _stride + 1] - _field[i + _stride]);
            color = Mix(Mix(_colors[i], _colors[i + 1], u),
                Mix(_colors[i + _stride], _colors[i + _stride + 1], u), v);
            return d0 + (d1 - d0) * v + MathF.Abs(px - x) + MathF.Abs(py - y);
        }

        private static uint Mix(uint a, uint b, float t)
        {
            uint weight = (uint)MathF.Round(Math.Clamp(t, 0, 1) * 256);
            const uint pair = 0x00ff00ff;
            uint rb = ((a & pair) * (256 - weight) + (b & pair) * weight + 0x00800080) >> 8;
            uint ag = ((a >> 8 & pair) * (256 - weight) + (b >> 8 & pair) * weight + 0x00800080) >> 8;
            return rb & pair | (ag & pair) << 8;
        }

        internal float Rotation(float heading, float rest, float morph)
        {
            float turn = MathF.IEEERemainder(heading - rest, MathF.Tau);
            // With a partially formed arrow, changing from +179° to -179° would
            // flip the interpolated shape. Rebase only when the contour is round.
            if (_turn is float previous && morph < RoundMorph)
                turn = previous + MathF.IEEERemainder(turn - previous, MathF.Tau);
            _turn = turn;
            return turn * CometPose.Smooth(.06f, .82f, morph);
        }

        internal void ResetRotation() => _turn = null;

        internal void Blend(Span<uint> pixels, Rectangle bounds, Rectangle clip, Point hotspot,
            TrailCursorInfo cursor, TrailInk ink, CometPose pose, ReadOnlySpan<uint> palette, float headPower = 0)
        {
            float m = pose.Morph;
            if (m <= 0)
            {
                ResetRotation();
                // Avoid even a one-level alpha change from the round trip through a rotation.
                var origin = new Rectangle(hotspot.X - Image.HotX, hotspot.Y - Image.HotY,
                    Image.Width, Image.Height);
                var visible = Rectangle.Intersect(Rectangle.Intersect(origin, bounds), clip);
                for (int row = visible.Top; row < visible.Bottom; row++)
                {
                    int src = (row - origin.Y) * Image.Width + visible.Left - origin.Left;
                    int dst = (row - bounds.Y) * bounds.Width + visible.Left - bounds.Left;
                    Image.Pixels.AsSpan(src, visible.Width).CopyTo(pixels.Slice(dst, visible.Width));
                }
                return;
            }
            if (ink.Glow && (uint)ink.Edge >> 24 == 0) return;
            float ax = cursor.AnchorX, ay = cursor.AnchorY;
            float cx = hotspot.X + ax * pose.Pivot, cy = hotspot.Y + ay * pose.Pivot;
            float rest = MathF.Atan2(-ay, -ax);
            float angle = Rotation(pose.Heading, rest, m)
                + pose.Spin * .28f * MathF.Sin(m * MathF.PI);
            float cos = MathF.Cos(angle), sin = MathF.Sin(angle);
            float ux = MathF.Cos(rest), uy = MathF.Sin(rest);
            float widthScale = 1 - .46f * CometPose.Smooth(.06f, .80f, m);
            float lengthScale = 1 - .40f * CometPose.Smooth(.12f, .90f, m);
            float melt = CometPose.Smooth(.14f, RoundMorph, m);
            float tint = CometPose.Smooth(.015f, .63f, m);
            bool softTip = ink.Automatic || ink.Glow;
            float r = ink.Width * (softTip ? .5f : .52f);
            float halo = softTip ? r * 2.7f + .75f : r * 1.9f;
            // Blend from integer cursor texels to the path's pixel centres.
            float sampleOffset = softTip ? .5f * melt : 0;
            float radius = ink.Glow && melt == 1 ? halo + 2 : Math.Max(Extent, halo + 2);
            var part = Rectangle.Intersect(bounds, clip);
            int left = Math.Max(part.Left, (int)MathF.Floor(cx - radius));
            int right = Math.Min(part.Right, (int)MathF.Ceiling(cx + radius) + 1);
            int top = Math.Max(part.Top, (int)MathF.Floor(cy - radius));
            int bottom = Math.Min(part.Bottom, (int)MathF.Ceiling(cy + radius) + 1);
            uint tip = (uint)ink.Core | 0xff000000;

            for (int y = top; y < bottom; y++)
            for (int x = left; x < right; x++)
            {
                int index = (y - bounds.Top) * bounds.Width + x - bounds.Left;
                float dx = x - cx + sampleOffset, dy = y - cy + sampleOffset;
                float distance = MathF.Sqrt(dx * dx + dy * dy);
                if (ink.Glow && melt == 1 && distance > halo) continue;
                float d = distance - r;
                uint original = 0;
                if (melt < 1)
                {
                    // Inverse rotation and anisotropic compression about the actual body, not the bitmap centre.
                    float rx = dx * cos + dy * sin, ry = -dx * sin + dy * cos;
                    float along = (rx * ux + ry * uy) / lengthScale;
                    float across = (ry * ux - rx * uy) / widthScale;
                    float sx = Image.HotX + ax + 1 + ux * along - uy * across;
                    float sy = Image.HotY + ay + 1 + uy * along + ux * across;
                    float sourceD = Sample(sx, sy, out original) * widthScale;
                    d = sourceD + (d - sourceD) * melt;
                }
                float cover = Math.Clamp(.5f - d, 0, 1);
                uint bead;
                if (ink.Glow)
                {
                    float soft = TrailGlow.Coverage(distance, r, dx, dy, headPower * melt, out int band);
                    float level = cover + (soft - cover) * melt;
                    bead = palette[(band << 8) + (int)(level * 255)];
                    // The user's alpha belongs to the ribbon and halo. Keep a solid
                    // replacement pointer even when dragging dims the entire ribbon.
                    if (!ink.Automatic && (uint)ink.Edge >> 24 < 255 && cover > 0)
                        bead = Math.Max(bead, Mix(0, palette[TrailGlow.SolidStart + band], Math.Min(cover, level)));
                }
                else if (ink.Automatic)
                {
                    float soft = TrailSurface.SoftCoverage(distance, r);
                    float level = cover + (soft - cover) * melt;
                    bead = palette[(int)(level * 255)];
                }
                else
                {
                    float luster = Math.Max(0, 1 - distance / halo);
                    bead = Mix(tip, 0xffffffff, .34f * luster * melt);
                    float rim = CometPose.Smooth(.62f * r, r, distance) * melt;
                    bead = Mix(0, Mix(bead, (uint)ink.Edge | 0xff000000, rim), cover);
                }
                uint head = tint == 1 ? bead : Mix(original, bead, tint);
                uint tail = pixels[index];
                // Use the stronger coverage at the join to avoid a seam or double-dark rim.
                if (ink.Glow && melt == 1)
                    pixels[index] = Math.Max(head, tail); // Alpha first; retain the brighter core on ties.
                else if (tail == 0 || (head >> 24) >= (tail >> 24)) pixels[index] = head;
            }
        }
    }
}
