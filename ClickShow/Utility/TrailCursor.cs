using System;
using System.Buffers;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;

namespace ClickShow.Utility
{
    // 原始物理像素，自上而下、预乘 0xAARRGGBB。缓存与渲染器共享，只读使用。
    internal sealed record CursorImage(int Width, int Height, int HotX, int HotY, uint[] Pixels);

    internal readonly record struct TrailCursorInfo(
        bool Visible, bool Suppress, float WidthPx, float AnchorX, float AnchorY,
        int? DominantArgb, bool IsLight)
    {
        internal CursorImage Image { get; init; }
        // DominantArgb denotes a distinct hue. Keep the actual fill for white, black,
        // grey and low-saturation schemes as well, rather than inventing a hue.
        internal int? NeutralArgb { get; init; }
        internal bool IsTextCursor { get; init; }
        internal int BodyArgb => DominantArgb ?? NeutralArgb ?? (IsLight ? -1 : unchecked((int)0xff000000));
    }

    // 仅由渲染线程持有和调用。缓存分析结果，不持有系统光标或 GDI 资源。
    internal sealed class TrailCursor : IDisposable
    {
        private const int IdcArrow = 32512, IdcIBeam = 32513, IdcWait = 32514, IdcCross = 32515,
            IdcAppStarting = 32650;
        private const int CursorShowing = 1, CursorSuppressed = 2;
        private const int MaxSide = 512, MaxImageSide = 128, CacheLimit = 32;
        private static readonly int CursorInfoSize = Marshal.SizeOf<CursorInfo>();
        private static readonly TrailCursorInfo Suppressed = new(true, true, 0, 0, 0, null, false);
        private readonly Dictionary<IntPtr, TrailCursorInfo> _cache = new();
        private IntPtr _monitor, _arrow, _text, _cross, _wait, _starting;
        private TrailCursorInfo _schemeArrow, _textCursor;
        private double _refreshedAt = double.NegativeInfinity, _dpi = 1;
        private bool _disposed;

        private IntPtr CurrentHandle { get; set; }

        internal static bool StillAt(Point point, IntPtr handle)
        {
            var state = new CursorInfo { Size = CursorInfoSize };
            return handle != IntPtr.Zero && GetCursorInfo(ref state)
                && state.Handle == handle && IsVisible(state.Flags, state.Handle)
                && state.Position == point;
        }

        // Check the real handle even inside the preview. Never freeze the
        // system wait spinner, a text caret or a touch-suppressed cursor.
        internal CursorImage StationaryImage(double now, Point point, out IntPtr handle)
        {
            var cursor = Read(now, preview: false);
            handle = CurrentHandle;
            return cursor.Visible && !cursor.Suppress && cursor.Image != null
                && handle != _wait && handle != _starting && StillAt(point, handle)
                ? cursor.Image : null;
        }

        internal TrailCursorInfo Read(double nowSeconds, bool preview = false, bool allowTextCursor = false)
        {
            CurrentHandle = IntPtr.Zero;
            if (_disposed) return default;
            bool visible = false;
            try
            {
                var cursor = new CursorInfo { Size = CursorInfoSize };
                if (!GetCursorInfo(ref cursor) || !IsVisible(cursor.Flags, cursor.Handle))
                    return default;
                visible = true;
                CurrentHandle = cursor.Handle;

                // 跨屏立即重读。原地改 DPI、换指针方案或复用同一句柄时，
                // 最迟在下一秒的活动帧重读，不创建计时器或订阅全局事件。
                var monitor = MonitorHelper.GetMonitorHandleForPoint(cursor.Position.X, cursor.Position.Y);
                bool refresh = monitor != _monitor || nowSeconds - _refreshedAt is >= 1 or < 0;
                if (refresh)
                {
                    _monitor = monitor;
                    _dpi = MonitorHelper.GetDpiScaleForMonitor(monitor);
                    _refreshedAt = nowSeconds;
                    _arrow = LoadCursorW(IntPtr.Zero, (IntPtr)IdcArrow);
                    _text = LoadCursorW(IntPtr.Zero, (IntPtr)IdcIBeam);
                    _cross = LoadCursorW(IntPtr.Zero, (IntPtr)IdcCross);
                    _wait = LoadCursorW(IntPtr.Zero, (IntPtr)IdcWait);
                    _starting = LoadCursorW(IntPtr.Zero, (IntPtr)IdcAppStarting);
                    _cache.Clear();
                    _schemeArrow = _arrow == IntPtr.Zero ? default : Sample(_arrow, _dpi, _schemeArrow.Image);
                    if (_arrow != IntPtr.Zero) _cache[_arrow] = _schemeArrow;
                    _textCursor = _text == IntPtr.Zero ? FallbackText(_dpi)
                        : Sample(_text, _dpi, null, allowText: true);
                    if (!_textCursor.Visible || _textCursor.Suppress || _textCursor.WidthPx <= 0)
                        _textCursor = FallbackText(_dpi);
                }

                // 预览始终读取用户当前方案的系统箭头，不取预览区控件的临时指针。
                var handle = preview ? _arrow : cursor.Handle;
                if (handle == IntPtr.Zero) return Fallback(_dpi);
                if (handle == _cross) return Suppressed;
                if (handle == _text) return allowTextCursor ? _textCursor : Suppressed;
                if (_cache.TryGetValue(handle, out var cached))
                    return allowTextCursor || !cached.IsTextCursor ? cached : Suppressed;

                // Keep the full geometry in the cache. A later non-selection
                // frame can draw a ribbon over text without hiding it.
                var result = Sample(handle, _dpi, null, allowText: true);
                if (_cache.Count >= CacheLimit) _cache.Clear();
                _cache[handle] = result;
                return allowTextCursor || !result.IsTextCursor ? result : Suppressed;
            }
            catch (Exception ex) when (ex is ExternalException or ArgumentException
                or DllNotFoundException or EntryPointNotFoundException or OverflowException)
            {
                return visible ? Fallback(_dpi) : default;
            }
        }

        // Always use the user's scheme arrow for automatic ink, even when the live shape
        // changes over a link. The animated image and hotspot still follow the live cursor.
        internal TrailCursorInfo SchemeArrow => _schemeArrow;

        // 已确认可见但无法采样时，保留热点并以普通箭头的主体宽度回退。
        private static TrailCursorInfo Fallback(double dpi) =>
            new(true, false, (float)(12 * dpi), 0, 0, null, true);

        private static TrailCursorInfo FallbackText(double dpi) =>
            new(true, false, (float)(12 * dpi), 0, 0, null, true) { IsTextCursor = true };

        internal static bool IsVisible(int flags, IntPtr handle) =>
            handle != IntPtr.Zero && (flags & (CursorShowing | CursorSuppressed)) == CursorShowing;

        public void Dispose()
        {
            _disposed = true;
            _cache.Clear();
            _arrow = _text = _cross = _monitor = IntPtr.Zero;
        }

        internal static TrailCursorInfo Sample(IntPtr handle, double dpi, CursorImage previousImage,
            bool allowText = false)
        {
            if (!GetIconInfo(handle, out var icon)) return Fallback(dpi);
            try
            {
                // 单色指针把 AND / XOR 掩码上下叠放。GetIconInfo 给出物理像素，
                // 热点和位图处于同一坐标系，不再乘显示器缩放比例。
                bool mono = icon.Color == IntPtr.Zero;
                var bitmap = mono ? icon.Mask : icon.Color;
                int size = Marshal.SizeOf<BitmapInfo>();
                if (bitmap == IntPtr.Zero || GetObjectW(bitmap, size, out var info) != size
                    || (mono && (info.Height & 1) != 0)) return Fallback(dpi);
                int width = info.Width, height = mono ? info.Height / 2 : info.Height;
                if (icon.IsIcon != 0 || !ValidSize(width, height)) return Fallback(dpi);

                int count = width * height;
                int[] pixels = ArrayPool<int>.Shared.Rent((CanCapture(width, height) ? 3 : 2) * count);
                try
                {
                    if (!DrawPair(handle, width, height, pixels, out var probeLength)) return Fallback(dpi);
                    return Analyze(pixels.AsSpan(0, count), pixels.AsSpan(count, count),
                        width, height, icon.HotX, icon.HotY, dpi,
                        pixels.AsSpan(2 * count, probeLength), previousImage, allowText);
                }
                finally { ArrayPool<int>.Shared.Return(pixels); }
            }
            finally
            {
                // 只有 GetIconInfo 返回的两张位图归调用者所有。
                if (icon.Mask != IntPtr.Zero) DeleteObject(icon.Mask);
                if (icon.Color != IntPtr.Zero) DeleteObject(icon.Color);
            }
        }

        private static bool DrawPair(IntPtr handle, int width, int height, int[] pixels, out int probeLength)
        {
            probeLength = 0;
            const uint DiNormal = 3;
            var header = new DibHeader
            {
                Size = (uint)Marshal.SizeOf<DibHeader>(), Width = width, Height = -2 * height,
                Planes = 1, BitsPerPixel = 32
            };
            var dc = CreateCompatibleDC(IntPtr.Zero);
            if (dc == IntPtr.Zero) return false;
            IntPtr dib = IntPtr.Zero, previous = IntPtr.Zero;
            try
            {
                dib = CreateDIBSection(dc, ref header, 0, out var bits, IntPtr.Zero, 0);
                if (dib == IntPtr.Zero || bits == IntPtr.Zero) return false;
                previous = SelectObject(dc, dib);
                if (previous == IntPtr.Zero || previous == new IntPtr(-1)) return false;

                int count = width * height;
                Array.Fill(pixels, unchecked((int)0xff000000), 0, count);
                Array.Fill(pixels, -1, count, count);
                Marshal.Copy(pixels, 0, bits, 2 * count);
                if (!DrawIconEx(dc, 0, 0, handle, width, height, 0, IntPtr.Zero, DiNormal)
                    || !DrawIconEx(dc, 0, height, handle, width, height, 0, IntPtr.Zero, DiNormal)
                    || !GdiFlush()) return false;
                Marshal.Copy(bits, pixels, 0, 2 * count);

                // 灰色 XOR 与部分半透明灰色在黑白底上完全相同。仅遇到这种歧义时
                // 复用上半张 DIB 画一次灰底，验证合成方式，不从灰底提取颜色。
                if (CanCapture(width, height))
                {
                    for (int i = 0; i < count; i++)
                    {
                        if (!NeedsGrayProbe(pixels[i], pixels[count + i])) continue;
                        Array.Fill(pixels, unchecked((int)0xff808080), 2 * count, count);
                        Marshal.Copy(pixels, 2 * count, bits, count);
                        if (DrawIconEx(dc, 0, 0, handle, width, height, 0, IntPtr.Zero, DiNormal) && GdiFlush())
                        {
                            Marshal.Copy(bits, pixels, 2 * count, count);
                            probeLength = count;
                        }
                        break;
                    }
                }
                return true;
            }
            finally
            {
                if (previous != IntPtr.Zero && previous != new IntPtr(-1)) SelectObject(dc, previous);
                DeleteDC(dc);
                if (dib != IntPtr.Zero) DeleteObject(dib);
            }
        }

        private static bool ValidSize(int width, int height) =>
            width is > 0 and <= MaxSide && height is > 0 and <= MaxSide;

        private static bool CanCapture(int width, int height) =>
            width <= MaxImageSide && height <= MaxImageSide;

        private static bool NeedsGrayProbe(int black, int white)
        {
            int shade = black & 255;
            return shade is > 0 and < 128 && (black & 0xffffff) == shade * 0x010101
                && ((black ^ white) & 0xffffff) == 0xffffff;
        }

        // 输入为自上而下的两张 0x??RRGGBB 合成图。GDI 不保证写回的高字节是 Alpha。
        internal static TrailCursorInfo Analyze(ReadOnlySpan<int> black, ReadOnlySpan<int> white,
            int width, int height, int hotX, int hotY, double dpi = 1,
            ReadOnlySpan<int> gray = default, CursorImage previousImage = null, bool allowText = false)
        {
            if (!ValidSize(width, height) || black.Length < width * height || white.Length < width * height)
                return Fallback(dpi);

            int count = width * height;
            bool capture = CanCapture(width, height);
            int[] work = ArrayPool<int>.Shared.Rent((capture ? 3 : 2) * count);
            try
            {
                var alpha = work.AsSpan(0, count);
                var order = work.AsSpan(count, count);
                var pixels = capture ? MemoryMarshal.Cast<int, uint>(work.AsSpan(2 * count, count)) : default;
                int peak = 0;
                bool hasTransparent = false;
                for (int i = 0; i < count; i++)
                {
                    int b = black[i], w = white[i];
                    int dr = ((w >> 16) & 255) - ((b >> 16) & 255);
                    int dg = ((w >> 8) & 255) - ((b >> 8) & 255);
                    int db = (w & 255) - (b & 255);
                    // 原有主体分析允许少量舍入误差。形变图则要求每个像素
                    // 的三个通道都能用同一个 Alpha 精确还原黑白底。
                    if (dr < 0 || dg < 0 || db < 0 || Math.Abs(dr - dg) > 2 || Math.Abs(db - dg) > 2)
                    {
                        capture = false;
                        peak = alpha[i] = 256; // XOR 仍保留形状，供文字和十字检测。
                        continue;
                    }
                    int a = 255 - (dr + dg + db + 1) / 3;
                    peak = Math.Max(peak, a);
                    hasTransparent |= a == 0;
                    alpha[i] = a;
                    if (!capture) continue;
                    if (dr != dg || dg != db || (NeedsGrayProbe(b, w)
                        && (gray.Length < count || (gray[i] & 0xffffff) is not (0x808080 or 0x7f7f7f))))
                    {
                        capture = false;
                        continue;
                    }

                    // 黑底已经是预乘 RGB。保留低透明度边缘、阴影、徽标和透明留白。
                    pixels[i] = ((uint)a << 24) | (uint)(b & 0xffffff);
                }

                if (peak == 0) return default;
                if ((uint)hotX >= width || (uint)hotY >= height) return Fallback(dpi);
                // 自定义指针可能整体半透明。有清晰透明背景时按峰值选主体。
                int threshold = hasTransparent && peak < 160 ? (peak * 3 + 3) / 4 : 160;
                for (int i = 0; i < count; i++)
                    if (alpha[i] < threshold) alpha[i] = 0;

                var body = LargestBody(alpha, order, width, height);
                if (body.IsEmpty) return Fallback(dpi);
                var result = Describe(black, alpha, body, width, height, hotX, hotY, dpi, allowText);
                if (!capture || body.Length < 3 || result.Suppress) return result;

                // 周期复查时保留不变图像的引用。离开池前只复制最终可用的位图。
                if (previousImage == null || previousImage.Width != width || previousImage.Height != height
                    || previousImage.HotX != hotX || previousImage.HotY != hotY
                    || !pixels.SequenceEqual(previousImage.Pixels))
                    previousImage = new CursorImage(width, height, hotX, hotY, pixels.ToArray());
                return result with { Image = previousImage };
            }
            finally { ArrayPool<int>.Shared.Return(work); }
        }

        // 八邻域连通分量，排除孤立像素和箭头旁分离的徽标。已入队的像素以负 Alpha 标记。
        private static ReadOnlySpan<int> LargestBody(Span<int> alpha, Span<int> order, int width, int height)
        {
            int end = 0, best = 0, length = 0;
            for (int i = 0; i < alpha.Length; i++)
            {
                if (alpha[i] <= 0) continue;
                int start = end;
                alpha[i] = -alpha[i];
                order[end++] = i;
                for (int head = start; head < end; head++)
                {
                    int index = order[head], x = index % width, y = index / width;
                    for (int ny = Math.Max(0, y - 1); ny <= Math.Min(height - 1, y + 1); ny++)
                    for (int nx = Math.Max(0, x - 1); nx <= Math.Min(width - 1, x + 1); nx++)
                    {
                        int next = ny * width + nx;
                        if (alpha[next] <= 0) continue;
                        alpha[next] = -alpha[next];
                        order[end++] = next;
                    }
                }
                if (end - start > length) (best, length) = (start, end - start);
            }
            return order.Slice(best, length);
        }

        private static TrailCursorInfo Describe(ReadOnlySpan<int> black, ReadOnlySpan<int> alpha,
            ReadOnlySpan<int> body, int width, int height, int hotX, int hotY, double dpi,
            bool allowText)
        {
            int left = width, right = 0, top = height, bottom = 0;
            int sumX = 0, sumY = 0, row = 0, column = 0;
            foreach (int i in body)
            {
                int x = i % width, y = i / width;
                left = Math.Min(left, x);
                right = Math.Max(right, x);
                top = Math.Min(top, y);
                bottom = Math.Max(bottom, y);
                sumX += x;
                sumY += y;
                if (x == hotX) column++;
                if (y == hotY) row++;
            }

            int w = right - left + 1, h = bottom - top + 1;
            // 一些编辑器自行创建 I 形和十字指针，句柄并非系统标准句柄。
            bool centered = Math.Abs(2 * hotX - left - right) <= Math.Max(2, w / 4)
                && Math.Abs(2 * hotY - top - bottom) <= Math.Max(2, h / 4);
            bool line = Math.Min(w, h) <= 2 && Math.Max(w, h) >= 6;
            bool crossOrBeam = column >= .75 * h && body.Length < .5 * w * h
                && (row >= .75 * w || h >= 1.5 * w);
            bool beamShape = centered && ((line && h > w) || (crossOrBeam && h >= 1.5 * w));
            if (centered && (line || crossOrBeam) && !(allowText && beamShape)) return Suppressed;
            // 中心留空的准星会分成四个独立分量，单看最大分量只能看到一条臂。
            if (!centered && Math.Min(w, h) <= 3 && (row >= 3 || column >= 3)
                && IsSplitCross(alpha, width, height, hotX, hotY)) return Suppressed;
            if (body.Length < 3) return Fallback(dpi);

            double cx = (double)sumX / body.Length, cy = (double)sumY / body.Length;
            double best = double.PositiveInfinity;
            int anchor = 0, total = 0, dominant = 0;
            long light = 0;
            // Group chromatic pixels by hue and neutrals by brightness. Opposite
            // outlines must not turn a white fill grey, or vice versa.
            const int hueCount = 24;
            Span<Tint> swatches = stackalloc Tint[hueCount + 16];
            swatches.Clear();
            foreach (int i in body)
            {
                int x = i % width, y = i / width;
                bool inside = x > 0 && x + 1 < width && y > 0 && y + 1 < height
                    && alpha[i - 1] != 0 && alpha[i + 1] != 0
                    && alpha[i - width] != 0 && alpha[i + width] != 0;

                // 凹形或空心轮廓的质心可能透明。优先取最接近质心的内部实像素。
                double distance = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                if (!inside) distance += w * w + h * h;
                if (distance < best) (best, anchor) = (distance, i);

                int a = -alpha[i], pixel = black[i];
                if (a > 255) continue;
                int r = Unpremultiply(pixel >> 16, a);
                int g = Unpremultiply(pixel >> 8, a);
                int b = Unpremultiply(pixel, a);
                // 降低描边权重，避免黑边白箭头与白边黑箭头被识别成相反亮度。
                int weight = inside ? 4 : 1;
                total += weight;
                light += (299L * r + 587L * g + 114L * b) * weight;
                int max = Math.Max(r, Math.Max(g, b)), chroma = max - Math.Min(r, Math.Min(g, b));
                int bin = max < 56 || chroma < 40 || chroma * 4 < max
                    ? hueCount + ((299 * r + 587 * g + 114 * b) / 16000)
                    : (int)((Color.FromArgb(r, g, b).GetHue() + 7.5f) / 15) % hueCount;
                ref var tint = ref swatches[bin];
                tint.Weight += weight;
                tint.R += r * weight;
                tint.G += g * weight;
                tint.B += b * weight;
                if (tint.Weight > swatches[dominant].Weight) dominant = bin;
            }

            if (total == 0) return Fallback(dpi);
            var main = swatches[dominant];
            int argb = Color.FromArgb(main.R / main.Weight, main.G / main.Weight, main.B / main.Weight).ToArgb();
            return new TrailCursorInfo(true, false, w, anchor % width - hotX,
                anchor / width - hotY, dominant < hueCount ? argb : null, light >= 128000L * total)
            {
                NeutralArgb = dominant >= hueCount ? argb : null,
                IsTextCursor = allowText && beamShape
            };
        }

        private static bool IsSplitCross(ReadOnlySpan<int> alpha, int width, int height, int x, int y)
        {
            int center = y * width + x;
            if (alpha[center] != 0) return false;
            int radius = Math.Min(Math.Min(x, width - 1 - x), Math.Min(y, height - 1 - y));
            int run = 0;
            for (int r = 1; r <= radius; r++)
            {
                if (alpha[center - r] != 0 && alpha[center + r] != 0
                    && alpha[center - r * width] != 0 && alpha[center + r * width] != 0)
                {
                    if (++run >= 3) return true;
                }
                else run = 0;
            }
            return false;
        }

        private static int Unpremultiply(int value, int alpha) =>
            Math.Min(255, ((value & 255) * 255 + alpha / 2) / alpha);

        private struct Tint { public int Weight, R, G, B; }

        [StructLayout(LayoutKind.Sequential)]
        private struct CursorInfo
        {
            public int Size, Flags;
            public IntPtr Handle;
            public Point Position;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct IconInfo
        {
            public int IsIcon, HotX, HotY;
            public IntPtr Mask, Color;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BitmapInfo
        {
            public int Type, Width, Height, WidthBytes;
            public ushort Planes, BitsPerPixel;
            public IntPtr Bits;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DibHeader
        {
            public uint Size;
            public int Width, Height;
            public ushort Planes, BitsPerPixel;
            public uint Compression, ImageSize;
            public int XPelsPerMeter, YPelsPerMeter;
            public uint Used, Important;
        }

        [DllImport("user32.dll")] private static extern bool GetCursorInfo(ref CursorInfo cursor);
        [DllImport("user32.dll", ExactSpelling = true)] private static extern IntPtr LoadCursorW(IntPtr module, IntPtr id);
        [DllImport("user32.dll")] private static extern bool GetIconInfo(IntPtr cursor, out IconInfo info);
        [DllImport("user32.dll")] private static extern bool DrawIconEx(IntPtr dc, int x, int y,
            IntPtr cursor, int width, int height, uint frame, IntPtr brush, uint flags);
        [DllImport("gdi32.dll", ExactSpelling = true)] private static extern int GetObjectW(
            IntPtr bitmap, int size, out BitmapInfo info);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateDIBSection(IntPtr dc,
            ref DibHeader info, uint usage, out IntPtr bits, IntPtr section, uint offset);
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr bitmap);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] private static extern bool GdiFlush();
    }
}
