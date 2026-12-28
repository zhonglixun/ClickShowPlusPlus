using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace ClickShow
{
    internal sealed partial class NativeLayeredWindow
    {
        // During a system move/size loop, move the ring *inside* a small stationary
        // surface. Only rebase the HWND if the next ring would leave that surface.
        // No additional HWND, screen capture, or monitor-sized backing store.
        private sealed class DragCanvas : IDisposable
        {
            private const int MarginX = 240, MarginY = 144;
            private readonly int _width, _height;
            private readonly IntPtr _dc, _bitmap, _previousBitmap, _pixels;
            private Rectangle _bounds, _previous;

            public DragCanvas(IntPtr sourceDc, int width, int height)
            {
                _width = width + 2 * MarginX;
                _height = height + 2 * MarginY;
                // Limit the temporary surface to 8 MiB even at extreme DPI/size.
                if ((long)_width * _height > 2 * 1024 * 1024) return;
                _dc = CreateCompatibleDC(sourceDc);
                if (_dc == IntPtr.Zero) return;
                var info = new BitmapInfo
                {
                    Header = new BitmapInfoHeader
                    {
                        Size = (uint)Marshal.SizeOf<BitmapInfoHeader>(),
                        Width = _width, Height = -_height, Planes = 1, BitCount = 32
                    }
                };
                _bitmap = CreateDIBSection(_dc, ref info, DIB_RGB_COLORS, out _pixels, IntPtr.Zero, 0);
                if (_bitmap != IntPtr.Zero) _previousBitmap = SelectObject(_dc, _bitmap);
            }

            // Both DIBs are top-down premultiplied BGRA. All pointers below are
            // borrowed for this synchronous call on the HWND's owning thread.
            public unsafe bool TryPresent(IntPtr hwnd, IntPtr source, int stride, Rectangle ring, BlendFunction blend)
            {
                if (_previousBitmap == IntPtr.Zero || _previousBitmap == new IntPtr(-1)
                    || _pixels == IntPtr.Zero || source == IntPtr.Zero
                    || ring.Width > _width || ring.Height > _height || stride < ring.Width) return false;

                bool rebase = !_bounds.Contains(ring);
                if (rebase)
                    _bounds = new Rectangle(ring.X - (_width - ring.Width) / 2,
                        ring.Y - (_height - ring.Height) / 2, _width, _height);
                ring.Offset(-_bounds.X, -_bounds.Y);

                var pixels = new Span<uint>((void*)_pixels, _width * _height);
                if (_previous.IsEmpty) pixels.Clear();
                else if (_previous != ring)
                    for (int y = _previous.Top; y < _previous.Bottom; y++)
                        pixels.Slice(y * _width + _previous.X, _previous.Width).Clear();

                var image = new ReadOnlySpan<uint>((void*)source, stride * ring.Height);
                for (int y = 0; y < ring.Height; y++)
                    image.Slice(y * stride, ring.Width).CopyTo(pixels.Slice((ring.Y + y) * _width + ring.X, ring.Width));

                var dirty = Rectangle.Union(_previous, ring);
                _previous = ring;
                return Upload(hwnd, _dc, _bounds, blend, rebase, dirty);
            }

            internal static unsafe bool Upload(IntPtr hwnd, IntPtr dc, Rectangle bounds, BlendFunction blend,
                bool rebase, Rectangle dirty)
            {
                var dirtyRect = new NativeRect { Left = dirty.Left, Top = dirty.Top, Right = dirty.Right, Bottom = dirty.Bottom };
                var origin = new NativePoint(bounds.X, bounds.Y);
                var size = new NativeSize(bounds.Width, bounds.Height);
                var zero = new NativePoint(0, 0);
                var info = new LayerUpdate
                {
                    Size = (uint)sizeof(LayerUpdate),
                    Destination = rebase ? &origin : null,
                    // Always describe the source extent. With a null psize Windows
                    // can accept the call and apply alpha but keep the previous
                    // pixels on screen. Only the destination position is optional.
                    Dimensions = &size,
                    SourceDc = dc, Source = &zero, Blend = &blend, Flags = ULW_ALPHA,
                    Dirty = rebase ? null : &dirtyRect
                };
                return UpdateLayeredWindowIndirect(hwnd, &info);
            }

            public void Dispose()
            {
                if (_previousBitmap != IntPtr.Zero && _previousBitmap != new IntPtr(-1))
                    SelectObject(_dc, _previousBitmap);
                if (_bitmap != IntPtr.Zero) DeleteObject(_bitmap);
                if (_dc != IntPtr.Zero) DeleteDC(_dc);
            }

            [StructLayout(LayoutKind.Sequential)]
            private struct NativeRect { public int Left, Top, Right, Bottom; }

            [StructLayout(LayoutKind.Sequential)]
            private unsafe struct LayerUpdate
            {
                public uint Size;
                public IntPtr DestinationDc;
                public NativePoint* Destination;
                public NativeSize* Dimensions;
                public IntPtr SourceDc;
                public NativePoint* Source;
                public uint ColorKey;
                public BlendFunction* Blend;
                public uint Flags;
                public NativeRect* Dirty;
            }

            [DllImport("user32.dll", ExactSpelling = true)]
            private static extern unsafe bool UpdateLayeredWindowIndirect(IntPtr hwnd, LayerUpdate* info);
        }
    }
}
