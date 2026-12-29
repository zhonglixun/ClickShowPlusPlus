using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;

namespace ClickShow
{
    /// <summary>
    /// Minimal, reusable Win32 layered window backed by a 32-bit ARGB DIB.
    /// Unlike a transparent WPF window, presenting this surface does not run
    /// through WPF's composition path and is suitable for cursor-rate overlays.
    /// </summary>
    internal sealed partial class NativeLayeredWindow : IDisposable
    {
        private const int WS_POPUP = unchecked((int)0x80000000);
        private const int WS_EX_TOPMOST = 0x00000008;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_LAYERED = 0x00080000;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int SW_HIDE = 0;
        private const int SW_SHOWNOACTIVATE = 4;
        private const int WM_NCHITTEST = 0x0084;
        private const int WM_MOUSEACTIVATE = 0x0021;
        private const int HTTRANSPARENT = -1;
        private const int MA_NOACTIVATE = 3;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_NOOWNERZORDER = 0x0200;
        private const uint ULW_ALPHA = 0x00000002;
        private const byte AC_SRC_OVER = 0x00;
        private const byte AC_SRC_ALPHA = 0x01;
        private const uint DIB_RGB_COLORS = 0;
        private const uint WDA_EXCLUDEFROMCAPTURE = 0x11;

        // Each renderer has a dedicated owner thread. Update pooled windows as well as
        // layers created later, without touching settings windows or the frame loop.
        [ThreadStatic] private static List<NativeLayeredWindow> _layers;
        [ThreadStatic] private static uint _captureAffinity;
        private uint _appliedAffinity;
        private static int _created, _destroyed;
        internal static int Created => Volatile.Read(ref _created);
        internal static int Destroyed => Volatile.Read(ref _destroyed);

        // Older builds treat exclusion as WDA_MONITOR, leaving a blank rectangle.
        internal static bool SupportsCaptureExclusion => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041);

        internal static void SetCaptureVisibility(bool visible)
        {
            _captureAffinity = !visible && SupportsCaptureExclusion ? WDA_EXCLUDEFROMCAPTURE : 0;
            if (_layers == null) return;
            foreach (var layer in _layers) layer.ApplyCaptureAffinity();
        }

        private void ApplyCaptureAffinity()
        {
            if (_appliedAffinity == _captureAffinity) return;
            if (SetWindowDisplayAffinity(_hwnd, _captureAffinity))
                _appliedAffinity = _captureAffinity;
            else
                Utility.AppLog.Warn(Utility.LogEvent.CaptureVisibility, win32: Marshal.GetLastWin32Error());
        }

        private static readonly object ClassSync = new object();
        private static bool _classRegistered;
        internal const string WindowClassPrefix = "ClickShowLayeredOverlay_";
        private static readonly string WindowClassName =
            WindowClassPrefix + Guid.NewGuid().ToString("N");
        private static readonly WndProcDelegate WindowProcDelegate = StaticWindowProc;

        private readonly object _sync = new object();
        private readonly int _owner = Environment.CurrentManagedThreadId;
        private IntPtr _hwnd;
        private IntPtr _screenDc;
        private IntPtr _memoryDc;
        private IntPtr _dib;
        private IntPtr _oldBitmap;
        private IntPtr _bits;
        private Bitmap _bitmap;
        private Graphics _graphics;
        private int _bufferWidth;
        private int _bufferHeight;
        private int _contentWidth;
        private int _contentHeight;
        private int _lastX;
        private int _lastY;
        private int _lastWidth;
        private int _lastHeight;
        private bool _isVisible;
        private DragCanvas _dragCanvas;
        private bool _dragUnavailable;
        internal Rectangle? Clip { get; set; }
        private bool _disposed;

        public NativeLayeredWindow()
        {
            EnsureWindowClass();

            var exStyle = WS_EX_LAYERED
                | WS_EX_TRANSPARENT
                | WS_EX_NOACTIVATE
                | WS_EX_TOOLWINDOW
                | WS_EX_TOPMOST;
            _hwnd = CreateWindowEx(
                exStyle,
                WindowClassName,
                string.Empty,
                WS_POPUP,
                0,
                0,
                1,
                1,
                IntPtr.Zero,
                IntPtr.Zero,
                GetModuleHandle(null),
                IntPtr.Zero);
            if (_hwnd == IntPtr.Zero)
            {
                throw OverlayFailure("Unable to create the layered overlay window.");
            }

            Interlocked.Increment(ref _created);
            _screenDc = GetDC(IntPtr.Zero);
            _memoryDc = CreateCompatibleDC(_screenDc);
            if (_screenDc == IntPtr.Zero || _memoryDc == IntPtr.Zero)
            {
                Dispose();
                throw new InvalidOperationException("Unable to create the layered overlay device contexts.");
            }

            SetWindowPos(
                _hwnd,
                new IntPtr(-1),
                0,
                0,
                0,
                0,
                SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER);

            // Keep a transparent topmost surface alive for the lifetime of the overlay.
            // Showing/hiding a layered window per effect makes DWM leave direct-flip
            // presentation over borderless fullscreen games and produces black flashes.
            EnsureDib(1, 1, createDrawingSurface: false);
            _contentWidth = 1;
            _contentHeight = 1;
            if (!PresentCore(0, 0, 0))
            {
                Dispose();
                throw new InvalidOperationException("Unable to initialize the layered overlay surface.");
            }
            ApplyCaptureAffinity();
            (_layers ??= new()).Add(this);
        }

        private static InvalidOperationException OverlayFailure(string message)
        {
            int code = Marshal.GetLastWin32Error();
            return new InvalidOperationException($"{message} Win32 error: {code}",
                new System.ComponentModel.Win32Exception(code));
        }

        public void Render(int pixelWidth, int pixelHeight, Action<Graphics> draw)
        {
            if (draw == null)
            {
                return;
            }

            lock (_sync)
            {
                if (_disposed)
                {
                    return;
                }

                EnsureBackBuffer(pixelWidth, pixelHeight);
                if (_graphics == null)
                {
                    return;
                }

                _graphics.ResetTransform();
                _graphics.ResetClip();
                _graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                _graphics.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                _graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                _graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                _graphics.Clear(Color.Transparent);

                draw(_graphics);
            }
        }

        public void Present(int screenX, int screenY)
        {
            Present(screenX, screenY, 255);
        }

        public void Present(int screenX, int screenY, byte sourceConstantAlpha, bool dragging = false)
        {
            lock (_sync)
            {
                PresentCore(screenX, screenY, sourceConstantAlpha, dragging);
            }
        }

        internal unsafe bool PresentSprite(FocusBeacon.Sprite sprite)
        {
            lock (_sync)
            {
                if (_disposed) return false;
                var area = sprite.Area;
                // Draw in the window's exact-stride DIB, without a second full-size copy.
                EnsureDib(area.Width, area.Height, createDrawingSurface: false);
                if (_bits == IntPtr.Zero) return false;
                sprite.Draw(new Span<uint>((void*)_bits, _bufferWidth * _bufferHeight));
                return PresentCore(area.X, area.Y, sprite.Opacity);
            }
        }

        internal unsafe bool PresentScreenShade(FocusBeacon.ScreenShade shade, FocusBeacon.ScreenShade previous)
        {
            lock (_sync)
            {
                if (_disposed) return false;
                var bounds = shade.Bounds;
                EnsureDib(bounds.Width, bounds.Height, createDrawingSurface: false);
                if (_bits == IntPtr.Zero) return false;
                var dirty = shade.Paint(new Span<uint>((void*)_bits, _bufferWidth * _bufferHeight), previous);
                if (bounds == previous.Bounds && shade.Opacity == previous.Opacity)
                {
                    var blend = new BlendFunction { SourceConstantAlpha = shade.Opacity, AlphaFormat = AC_SRC_ALPHA };
                    if (DragCanvas.Upload(_hwnd, _memoryDc, bounds, blend, false, dirty)) return true;
                }
                return PresentCore(bounds.X, bounds.Y, shade.Opacity);
            }
        }

        public bool PresentPixels(
            byte[] premultipliedBgra,
            int pixelWidth,
            int pixelHeight,
            int screenX,
            int screenY,
            byte sourceConstantAlpha = 255,
            bool dragging = false)
        {
            if (premultipliedBgra == null)
            {
                return false;
            }

            lock (_sync)
            {
                if (_disposed)
                {
                    return false;
                }

                if (pixelWidth <= 0 || pixelHeight <= 0) return false;
                if (_dib == IntPtr.Zero || pixelWidth > _bufferWidth || pixelHeight > _bufferHeight)
                    EnsureDib(Math.Max(_bufferWidth, (pixelWidth + 31) & ~31),
                        Math.Max(_bufferHeight, (pixelHeight + 31) & ~31), createDrawingSurface: false);
                _contentWidth = pixelWidth;
                _contentHeight = pixelHeight;
                int stride = pixelWidth * 4;
                var required = stride * pixelHeight;
                if (_bits == IntPtr.Zero || premultipliedBgra.Length < required)
                {
                    return false;
                }

                if (_bufferWidth == pixelWidth)
                    Marshal.Copy(premultipliedBgra, 0, _bits, required);
                else
                    for (int row = 0; row < pixelHeight; row++)
                        Marshal.Copy(premultipliedBgra, row * stride, _bits + row * _bufferWidth * 4, stride);
                return PresentCore(screenX, screenY, sourceConstantAlpha, dragging);
            }
        }

        public void Hide()
        {
            lock (_sync)
            {
                EndDrag();
                if (_disposed)
                {
                    return;
                }

                if (!_isVisible)
                {
                    return;
                }

                // Clear through alpha instead of hiding the window. Hiding a topmost
                // layered window switches a fullscreen game out of its presentation path,
                // which is visible as a black flash on every effect.
                if (!PresentLast(0))
                {
                    ShowWindow(_hwnd, SW_HIDE);
                    _isVisible = false;
                }
            }
        }

        private void EndDrag()
        {
            _dragCanvas?.Dispose();
            _dragCanvas = null;
            _dragUnavailable = false;
        }

        public void Dispose()
        {
            if (Environment.CurrentManagedThreadId != _owner)
                throw new InvalidOperationException("Dispose the overlay on its owning thread.");
            lock (_sync)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                _layers?.Remove(this);
                if (_hwnd != IntPtr.Zero)
                {
                    ShowWindow(_hwnd, SW_HIDE);
                    if (!DestroyWindow(_hwnd))
                        Utility.AppLog.Warn(Utility.LogEvent.OverlayDestroy, win32: Marshal.GetLastWin32Error());
                    else Interlocked.Increment(ref _destroyed);
                    _hwnd = IntPtr.Zero;
                }

                ReleaseBuffer();
                if (_memoryDc != IntPtr.Zero)
                {
                    DeleteDC(_memoryDc);
                    _memoryDc = IntPtr.Zero;
                }
                if (_screenDc != IntPtr.Zero)
                {
                    if (ReleaseDC(IntPtr.Zero, _screenDc) == 0)
                        Utility.AppLog.Warn(Utility.LogEvent.OverlayRelease);
                    _screenDc = IntPtr.Zero;
                }
            }
        }

        private bool PresentCore(int screenX, int screenY, byte sourceConstantAlpha, bool dragging = false)
        {
            if (_dib == IntPtr.Zero
                || _contentWidth <= 0
                || _contentHeight <= 0)
            {
                return false;
            }

            var destination = new NativePoint(screenX, screenY);
            var size = new NativeSize(_contentWidth, _contentHeight);
            var source = new NativePoint(0, 0);
            if (Clip is Rectangle clip)
            {
                var visible = Rectangle.Intersect(clip, new Rectangle(screenX, screenY, _contentWidth, _contentHeight));
                if (visible.Width <= 0 || visible.Height <= 0)
                {
                    if (_isVisible) Hide();
                    return false;
                }
                destination = new NativePoint(visible.X, visible.Y);
                source = new NativePoint(visible.X - screenX, visible.Y - screenY);
                size = new NativeSize(visible.Width, visible.Height);
            }
            var blend = new BlendFunction
            {
                BlendOp = AC_SRC_OVER,
                SourceConstantAlpha = sourceConstantAlpha,
                AlphaFormat = AC_SRC_ALPHA
            };

            bool onCanvas = false;
            if (!dragging || Clip.HasValue) EndDrag();
            else if (!_dragUnavailable && _isVisible)
            {
                _dragCanvas ??= new DragCanvas(_memoryDc, _contentWidth, _contentHeight);
                onCanvas = _dragCanvas.TryPresent(_hwnd, _bits, _bufferWidth,
                    new Rectangle(screenX, screenY, _contentWidth, _contentHeight), blend);
                if (!onCanvas)
                {
                    // Fall back to a normal single upload for the rest of this
                    // gesture. Never let an unavailable surface hide the ring.
                    EndDrag();
                    _dragUnavailable = true;
                }
            }
            if (!onCanvas && !UpdateLayeredWindow(
                    _hwnd,
                    _screenDc,
                    ref destination,
                    ref size,
                    _memoryDc,
                    ref source,
                    0,
                    ref blend,
                    ULW_ALPHA))
            {
                Utility.AppLog.Warn(Utility.LogEvent.OverlayPresent, win32: Marshal.GetLastWin32Error());
                return false;
            }

            _lastX = destination.X;
            _lastY = destination.Y;
            _lastWidth = size.Width;
            _lastHeight = size.Height;
            if (!_isVisible)
            {
                ShowWindow(_hwnd, SW_SHOWNOACTIVATE);
                _isVisible = true;
            }
            return true;
        }

        private bool PresentLast(byte sourceConstantAlpha)
        {
            if (_dib == IntPtr.Zero || _lastWidth <= 0 || _lastHeight <= 0)
            {
                return false;
            }
            var destination = new NativePoint(_lastX, _lastY);
            var size = new NativeSize(_lastWidth, _lastHeight);
            var source = new NativePoint(0, 0);
            var blend = new BlendFunction
            {
                BlendOp = AC_SRC_OVER,
                SourceConstantAlpha = sourceConstantAlpha,
                AlphaFormat = AC_SRC_ALPHA
            };
            return UpdateLayeredWindow(
                _hwnd, _screenDc, ref destination, ref size, _memoryDc, ref source,
                0, ref blend, ULW_ALPHA);
        }

        internal bool IsUnobscured(Point tip)
        {
            if (!_isVisible || !IsWindowVisible(_hwnd) || IsIconic(_hwnd)) return false;
            var target = WindowHelper.RootAtPoint(tip.X, tip.Y);
            if (target == IntPtr.Zero) return false;
            // Check Z order, not just WS_VISIBLE. A shell popup or another topmost app
            // above our layer must never make us hide the only visible pointer.
            const uint previous = 3;
            var current = _hwnd;
            for (int i = 0; i < 128; i++)
            {
                current = GetWindow(current, previous);
                if (current == IntPtr.Zero) return true;
                if (current == target) return false;
            }
            return false;
        }

        [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr hwnd, uint command);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr window);

        private void EnsureBackBuffer(int width, int height)
        {
            EnsureDib(width, height, createDrawingSurface: true);
        }

        private void EnsureDib(int width, int height, bool createDrawingSurface)
        {
            width = Math.Max(1, width);
            height = Math.Max(1, height);
            _contentWidth = width;
            _contentHeight = height;
            if (width == _bufferWidth
                && height == _bufferHeight
                && _dib != IntPtr.Zero
                && (!createDrawingSurface || _graphics != null))
            {
                return;
            }

            ReleaseBuffer();
            _bufferWidth = width;
            _bufferHeight = height;
            var info = new BitmapInfo
            {
                Header = new BitmapInfoHeader
                {
                    Size = (uint)Marshal.SizeOf<BitmapInfoHeader>(),
                    Width = width,
                    Height = -height,
                    Planes = 1,
                    BitCount = 32,
                    Compression = 0,
                    SizeImage = (uint)(width * height * 4)
                }
            };
            _dib = CreateDIBSection(
                _memoryDc,
                ref info,
                DIB_RGB_COLORS,
                out _bits,
                IntPtr.Zero,
                0);
            if (_dib == IntPtr.Zero)
            {
                throw OverlayFailure("Unable to allocate the layered overlay bitmap.");
            }

            _oldBitmap = SelectObject(_memoryDc, _dib);
            if (createDrawingSurface)
            {
                _bitmap = new Bitmap(
                    width,
                    height,
                    width * 4,
                    PixelFormat.Format32bppPArgb,
                    _bits);
                _graphics = Graphics.FromImage(_bitmap);
            }
        }

        private void ReleaseBuffer()
        {
            EndDrag();
            _graphics?.Dispose();
            _graphics = null;
            _bitmap?.Dispose();
            _bitmap = null;

            if (_dib != IntPtr.Zero)
            {
                if (_oldBitmap != IntPtr.Zero)
                {
                    SelectObject(_memoryDc, _oldBitmap);
                    _oldBitmap = IntPtr.Zero;
                }
                DeleteObject(_dib);
                _dib = IntPtr.Zero;
                _bits = IntPtr.Zero;
            }
        }

        private static void EnsureWindowClass()
        {
            lock (ClassSync)
            {
                if (_classRegistered)
                {
                    return;
                }

                var windowClass = new WindowClass
                {
                    Size = (uint)Marshal.SizeOf<WindowClass>(),
                    WindowProc = Marshal.GetFunctionPointerForDelegate(WindowProcDelegate),
                    Instance = GetModuleHandle(null),
                    ClassName = WindowClassName
                };
                if (RegisterClassEx(ref windowClass) == 0)
                {
                    throw OverlayFailure("Unable to register the layered overlay window class.");
                }

                _classRegistered = true;
            }
        }

        private static IntPtr StaticWindowProc(
            IntPtr hWnd,
            uint message,
            IntPtr wParam,
            IntPtr lParam)
        {
            switch (message)
            {
                case WM_NCHITTEST:
                    return new IntPtr(HTTRANSPARENT);
                case WM_MOUSEACTIVATE:
                    return new IntPtr(MA_NOACTIVATE);
                default:
                    return DefWindowProc(hWnd, message, wParam, lParam);
            }
        }

        private delegate IntPtr WndProcDelegate(
            IntPtr hWnd,
            uint message,
            IntPtr wParam,
            IntPtr lParam);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WindowClass
        {
            public uint Size;
            public uint Style;
            public IntPtr WindowProc;
            public int ClassExtra;
            public int WindowExtra;
            public IntPtr Instance;
            public IntPtr Icon;
            public IntPtr Cursor;
            public IntPtr Background;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string MenuName;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string ClassName;
            public IntPtr SmallIcon;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            public NativePoint(int x, int y)
            {
                X = x;
                Y = y;
            }

            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeSize
        {
            public NativeSize(int width, int height)
            {
                Width = width;
                Height = height;
            }

            public int Width;
            public int Height;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct BlendFunction
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BitmapInfoHeader
        {
            public uint Size;
            public int Width;
            public int Height;
            public ushort Planes;
            public ushort BitCount;
            public uint Compression;
            public uint SizeImage;
            public int XPelsPerMeter;
            public int YPelsPerMeter;
            public uint ColorsUsed;
            public uint ColorsImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BitmapInfo
        {
            public BitmapInfoHeader Header;
            public uint Colors;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandle(string moduleName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern ushort RegisterClassEx(ref WindowClass windowClass);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateWindowEx(
            int extendedStyle,
            string className,
            string windowName,
            int style,
            int x,
            int y,
            int width,
            int height,
            IntPtr parent,
            IntPtr menu,
            IntPtr instance,
            IntPtr parameter);

        [DllImport("user32.dll")]
        private static extern IntPtr DefWindowProc(
            IntPtr hWnd,
            uint message,
            IntPtr wParam,
            IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyWindow(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint affinity);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int command);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(
            IntPtr hWnd,
            IntPtr insertAfter,
            int x,
            int y,
            int width,
            int height,
            uint flags);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr dc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr dc);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr dc);

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern IntPtr CreateDIBSection(
            IntPtr dc,
            ref BitmapInfo bitmapInfo,
            uint usage,
            out IntPtr bits,
            IntPtr section,
            uint offset);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr obj);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UpdateLayeredWindow(
            IntPtr hWnd,
            IntPtr destinationDc,
            ref NativePoint destinationPoint,
            ref NativeSize size,
            IntPtr sourceDc,
            ref NativePoint sourcePoint,
            uint colorKey,
            ref BlendFunction blend,
            uint flags);
    }
}
