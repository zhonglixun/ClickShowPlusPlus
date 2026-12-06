using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ClickShow
{
    /// <summary>
    /// Minimal, reusable Win32 layered window backed by a 32-bit ARGB DIB.
    /// Unlike a transparent WPF window, presenting this surface does not run
    /// through WPF's composition path and is suitable for cursor-rate overlays.
    /// </summary>
    internal sealed class NativeLayeredWindow : IDisposable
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
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_NOOWNERZORDER = 0x0200;
        private const uint ULW_ALPHA = 0x00000002;
        private const byte AC_SRC_OVER = 0x00;
        private const byte AC_SRC_ALPHA = 0x01;
        private const uint DIB_RGB_COLORS = 0;

        private static readonly object ClassSync = new object();
        private static bool _classRegistered;
        private static readonly string WindowClassName =
            "ClickShowLayeredOverlay_" + Guid.NewGuid().ToString("N");
        private static readonly WndProcDelegate WindowProcDelegate = StaticWindowProc;

        private readonly object _sync = new object();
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
        private bool _isVisible;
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
                throw new InvalidOperationException(
                    "Unable to create the layered overlay window. Win32 error: "
                    + Marshal.GetLastWin32Error());
            }

            _screenDc = GetDC(IntPtr.Zero);
            _memoryDc = CreateCompatibleDC(_screenDc);
            if (_screenDc == IntPtr.Zero || _memoryDc == IntPtr.Zero)
            {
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
            lock (_sync)
            {
                PresentCore(screenX, screenY, 255);
            }
        }

        public void PresentPixels(
            byte[] premultipliedBgra,
            int pixelWidth,
            int pixelHeight,
            int screenX,
            int screenY,
            byte sourceConstantAlpha = 255)
        {
            if (premultipliedBgra == null)
            {
                return;
            }

            lock (_sync)
            {
                if (_disposed)
                {
                    return;
                }

                EnsureDib(pixelWidth, pixelHeight, createDrawingSurface: false);
                var required = _bufferWidth * _bufferHeight * 4;
                if (_bits == IntPtr.Zero || premultipliedBgra.Length < required)
                {
                    return;
                }

                Marshal.Copy(premultipliedBgra, 0, _bits, required);
                PresentCore(screenX, screenY, sourceConstantAlpha);
            }
        }

        public void Hide()
        {
            lock (_sync)
            {
                if (_disposed)
                {
                    return;
                }

                ShowWindow(_hwnd, SW_HIDE);
                _isVisible = false;
            }
        }

        public void Dispose()
        {
            lock (_sync)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                if (_hwnd != IntPtr.Zero)
                {
                    ShowWindow(_hwnd, SW_HIDE);
                    DestroyWindow(_hwnd);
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
                    ReleaseDC(IntPtr.Zero, _screenDc);
                    _screenDc = IntPtr.Zero;
                }
            }
        }

        private void PresentCore(int screenX, int screenY, byte sourceConstantAlpha)
        {
            if (_dib == IntPtr.Zero
                || _contentWidth <= 0
                || _contentHeight <= 0)
            {
                return;
            }

            var destination = new NativePoint(screenX, screenY);
            var size = new NativeSize(_contentWidth, _contentHeight);
            var source = new NativePoint(0, 0);
            var blend = new BlendFunction
            {
                BlendOp = AC_SRC_OVER,
                SourceConstantAlpha = sourceConstantAlpha,
                AlphaFormat = AC_SRC_ALPHA
            };

            if (!UpdateLayeredWindow(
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
                return;
            }

            if (!_isVisible)
            {
                ShowWindow(_hwnd, SW_SHOWNOACTIVATE);
                _isVisible = true;
            }
        }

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
                throw new InvalidOperationException(
                    "Unable to allocate the layered overlay bitmap. Win32 error: "
                    + Marshal.GetLastWin32Error());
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
                    throw new InvalidOperationException(
                        "Unable to register the layered overlay window class. Win32 error: "
                        + Marshal.GetLastWin32Error());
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

        [DllImport("user32.dll")]
        private static extern bool DestroyWindow(IntPtr hWnd);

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

        [DllImport("gdi32.dll")]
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
