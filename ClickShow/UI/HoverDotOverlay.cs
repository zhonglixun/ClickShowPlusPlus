using System;
using System.Buffers;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using ClickShow.Utility;
using ClickShow.Settings;

namespace ClickShow
{
    /// <summary>Owned by the frame thread. Only MoveTo makes the dot visible.</summary>
    internal sealed class HoverDotOverlay : IDisposable
    {
        private const int DefaultArgb = 0x60FFFF5A;
        private NativeLayeredWindow _window;
        private int _argb = DefaultArgb;
        private double _sizeDip = 60;
        private BitmapKey? _bitmapKey;
        private (int X, int Y, byte Opacity)? _lastPosition;
        private bool _glow;
        private HoverDotShape _shape;
        private bool _disposed;

        public void SetAppearance(string colorHex, double sizeDip, bool glow = false,
            HoverDotShape shape = HoverDotShape.Solid)
        {
            if (_disposed)
            {
                return;
            }

            _glow = glow;
            _shape = shape;
            _argb = ParseArgb(colorHex);
            _sizeDip = Math.Clamp(sizeDip, 4, 512);
        }

        internal void Prepare()
        {
            if (!_disposed)
            {
                _window ??= new NativeLayeredWindow();
            }
        }

        public void MoveTo(int screenX, int screenY, Rectangle? clip = null, byte opacity = 255, double dpi = 0)
        {
            if (_disposed)
            {
                return;
            }

            var key = GetBitmapKey(dpi > 0 ? dpi : MonitorHelper.GetDpiScaleForPoint(screenX, screenY));
            if (_bitmapKey == key && _lastPosition == (screenX, screenY, opacity) && _window.Clip == clip)
                return;

            _window ??= new NativeLayeredWindow();
            _window.Clip = clip;
            int radius = (key.Size + 1) / 2;
            int x = screenX - radius, y = screenY - radius;
            if (_bitmapKey != key)
            {
                // PresentPixels copies the full sprite into the window's DIB before clipping.
                // Only the upload needs scratch space. All later opacity/position changes reuse the DIB.
                int bytes = checked(key.Size * key.Size * 4);
                byte[] scratch = ArrayPool<byte>.Shared.Rent(bytes);
                try
                {
                    DrawMarker(key, MemoryMarshal.Cast<byte, uint>(scratch.AsSpan(0, bytes)));
                    if (!_window.PresentPixels(scratch, key.Size, key.Size, x, y, opacity))
                    {
                        // Invalidate both caches so the same position and opacity can retry.
                        _bitmapKey = null;
                        Hide();
                        return;
                    }
                }
                finally
                {
                    ArrayPool<byte>.Shared.Return(scratch);
                }
            }
            else
            {
                _window.Present(x, y, opacity);
            }
            _bitmapKey = key;
            _lastPosition = (screenX, screenY, opacity);
        }

        internal void Hide()
        {
            if (_lastPosition.HasValue)
            {
                _window.Hide();
                _lastPosition = null;
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _lastPosition = null;
            _window?.Dispose();
        }

        // Equal-DPI monitors can share the same bitmap, including its edge inset.
        internal readonly record struct BitmapKey(int Size, double Dpi, int Argb, bool Glow, HoverDotShape Shape);

        internal BitmapKey GetBitmapKey(double dpi)
        {
            return new BitmapKey(Math.Max(1, (int)Math.Round(_sizeDip * dpi)), dpi, _argb, _glow, _shape);
        }

        internal static void DrawMarker(BitmapKey key, Span<uint> pixels)
        {
            pixels.Clear();
            var color = Color.FromArgb(key.Argb);
            if (color.A == 0) return;

            var tint = new GlowContour.Tint(color);
            float radius = key.Size * .5f;
            float rim = radius - Math.Min(radius * .24f, 3.6f * (float)key.Dpi);
            float width = Math.Min(radius * .22f, Math.Max(1.1f, 1.65f * (float)key.Dpi));
            float clear = radius * .42f;
            bool solid = key.Shape == HoverDotShape.Solid;
            float outer = radius - Math.Max(.5f, .5f * (float)key.Dpi);
            float inner = outer - Math.Min(radius * .28f, 2.8f * (float)key.Dpi);
            for (int y = 0; y < key.Size; y++)
            {
                float py = y + .5f - radius;
                for (int x = 0; x < key.Size; x++)
                {
                    float px = x + .5f - radius;
                    float r = MathF.Sqrt(px * px + py * py);
                    if (r >= radius || (!solid && r <= clear)) continue;
                    if (!key.Glow)
                    {
                        float cover = Math.Clamp(outer + .5f - r, 0, 1);
                        if (!solid) cover *= Math.Clamp(r - inner + .5f, 0, 1);
                        pixels[y * key.Size + x] = tint.Pixel(0, (int)MathF.Round(color.A * cover));
                        continue;
                    }

                    float body = GlowMaterial.Smooth(clear, rim, r);
                    float edge = 1 - GlowMaterial.Smooth(rim, radius, r);
                    float band = 1 - GlowMaterial.Smooth(0, width, MathF.Abs(r - rim));
                    float light = GlowMaterial.Smooth(.42f, 1, (-.55f * px - .835f * py) / Math.Max(.5f, r));
                    // Solid retains the chosen opacity at the hotspot. Only its
                    // outer band is shaded. Hollow retains the original clear centre.
                    float lift = band * (.04f + (solid ? .40f : .24f) * light);
                    float density = solid ? 1 - .24f * body * (1 - band)
                        : body * (.40f + band * (.36f + .16f * light));
                    int alpha = (int)MathF.Round(color.A * density * edge);
                    pixels[y * key.Size + x] = tint.Pixel(lift, alpha);
                }
            }
        }

        private static int ParseArgb(string value)
        {
            var text = (value ?? string.Empty).AsSpan().Trim().TrimStart('#');
            if (text.Length is 6 or 8
                && uint.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var argb))
            {
                return unchecked((int)(text.Length == 6 ? argb | 0xFF000000u : argb));
            }

            return DefaultArgb;
        }
    }
}
