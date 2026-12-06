using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;
using ClickShow.Utility;

namespace ClickShow
{
    public enum ScrollDirection
    {
        Up,
        Down,
        Left,
        Right
    }

    /// <summary>
    /// Native layered scroll-feedback overlay. The motion model is unchanged,
    /// but rendering no longer depends on WPF's transparent-window compositor.
    /// </summary>
    internal sealed class ScrollFeedbackOverlay : IDisposable
    {
        private const int FeedbackLifetimeMs = 900;
        private const double CanvasWidthDip = 40;
        private const double CanvasHeightDip = 28;
        private const double GlyphWidthDip = 28;
        private const double GlyphHeightDip = 16;
        private const double GlyphPaddingXDip = (CanvasWidthDip - GlyphWidthDip) / 2;
        private const double GlyphPaddingYDip = (CanvasHeightDip - GlyphHeightDip) / 2;

        private readonly object _sync = new object();
        private readonly object _renderSync = new object();
        private readonly NativeLayeredWindow _window = new NativeLayeredWindow();
        private readonly ScrollMotionState _motion = new ScrollMotionState();
        private readonly Dictionary<MaskKey, byte[]> _maskCache = new Dictionary<MaskKey, byte[]>();
        private byte[] _tintedPixels;
        private MaskKey _tintedKey;
        private int _tintedColor;
        private bool _hasTintedPixels;
        private Timer _timer;
        private int _timerActive;
        private int _tickBusy;
        private long _lastFrameTicks;
        private long _lastImpulseTicks;
        private long _lastMonitorRefreshTicks;
        private int _framePeriodMs = 8;
        private int _configuredFrameRate;
        private int _argbColor = unchecked((int)0xFF1E90FF);
        private double _startDistance = 24;
        private ScrollDirection _direction = ScrollDirection.Up;
        private NativePoint _initialCursor;
        private bool _hasInitialCursor;
        private bool _timePeriodActive;
        private bool _disposed;

        public void AddImpulse(
            int argbColor,
            ScrollDirection direction,
            int delta,
            int maximumOffset,
            double startDistance,
            int configuredFrameRate)
        {
            if (_disposed)
            {
                return;
            }

            var now = Environment.TickCount64;
            lock (_sync)
            {
                if (!_motion.IsActive || direction != _motion.Direction)
                {
                    _motion.Begin(direction, maximumOffset);
                }

                _motion.AddImpulse(delta);
                _argbColor = argbColor;
                _startDistance = Math.Max(0, startDistance);
                _configuredFrameRate = Math.Clamp(configuredFrameRate, 0, 120);
                _direction = direction;
                _lastImpulseTicks = now;
                _lastFrameTicks = Stopwatch.GetTimestamp();
                GetCursorPos(out _initialCursor);
                _hasInitialCursor = true;

                var period = GetFramePeriodForCursor(_initialCursor.X, _initialCursor.Y);
                StartTimer(period);
            }

            RenderCurrentFrame();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            StopTimer();
            lock (_sync)
            {
                _motion.End();
                _window.Dispose();
            }
        }

        private void StartTimer(int periodMs)
        {
            _framePeriodMs = Math.Max(2, periodMs);
            if (Interlocked.CompareExchange(ref _timerActive, 1, 0) == 0)
            {
                if (!_timePeriodActive)
                {
                    timeBeginPeriod(1);
                    _timePeriodActive = true;
                }

                _timer = new Timer(OnTick, null, 0, _framePeriodMs);
            }
            else
            {
                _timer?.Change(0, _framePeriodMs);
            }
        }

        private void StopTimer()
        {
            if (Interlocked.Exchange(ref _timerActive, 0) == 0)
            {
                return;
            }

            var timer = Interlocked.Exchange(ref _timer, null);
            timer?.Dispose();
            _window.Hide();
            lock (_sync)
            {
                _motion.End();
            }
            if (_timePeriodActive)
            {
                timeEndPeriod(1);
                _timePeriodActive = false;
            }
        }

        private void OnTick(object state)
        {
            if (Volatile.Read(ref _timerActive) == 0
                || Interlocked.Exchange(ref _tickBusy, 1) != 0)
            {
                return;
            }

            try
            {
                var nowTicks = Environment.TickCount64;
                var stop = false;
                NativePoint cursor;
                lock (_sync)
                {
                    if (_disposed || nowTicks - _lastImpulseTicks > FeedbackLifetimeMs)
                    {
                        stop = true;
                        cursor = _initialCursor;
                    }
                    else
                    {
                        cursor = GetCursorOrFallback();
                        var now = Stopwatch.GetTimestamp();
                        var dt = (now - _lastFrameTicks) / (double)Stopwatch.Frequency;
                        _lastFrameTicks = now;
                        _motion.Advance(dt);
                        if (!_motion.IsActive)
                        {
                            stop = true;
                        }
                    }
                }

                if (stop
                    || !MonitorHelper.IsPointInWorkArea(cursor.X, cursor.Y)
                    || WindowHelper.IsTaskbarPoint(cursor.X, cursor.Y))
                {
                    StopTimer();
                    return;
                }

                RenderCurrentFrame(cursor);

                // Refresh rate may change when the cursor crosses displays.
                if (nowTicks - _lastMonitorRefreshTicks > 500)
                {
                    _lastMonitorRefreshTicks = nowTicks;
                    var period = GetFramePeriodForCursor(cursor.X, cursor.Y);
                    if (period != _framePeriodMs)
                    {
                        _framePeriodMs = period;
                        _timer?.Change(_framePeriodMs, _framePeriodMs);
                    }
                }
            }
            catch
            {
                StopTimer();
            }
            finally
            {
                Volatile.Write(ref _tickBusy, 0);
            }
        }

        private void RenderCurrentFrame()
        {
            var cursor = GetCursorOrFallback();
            RenderCurrentFrame(cursor);
        }

        private void RenderCurrentFrame(NativePoint cursor)
        {
            lock (_renderSync)
            {
                if (_disposed)
                {
                    return;
                }

                int maximumOffset;
                double offset;
                double opacity;
                double scale;
                ScrollDirection direction;
                lock (_sync)
                {
                    if (!_motion.IsActive)
                    {
                        return;
                    }

                    direction = _direction;
                    maximumOffset = (int)Math.Round(_motion.MaximumOffset);
                    offset = _motion.Offset;
                    opacity = _motion.Opacity;
                    scale = maximumOffset <= 0
                        ? 1
                        : 1 - 0.08 * Math.Clamp(_motion.Offset / _motion.MaximumOffset, 0, 1);
                }

                var dpi = MonitorHelper.GetDpiScaleForPoint(cursor.X, cursor.Y);
                var width = Math.Max(1, (int)Math.Ceiling(CanvasWidthDip * dpi));
                var height = Math.Max(1, (int)Math.Ceiling(CanvasHeightDip * dpi));

                double originX;
                double originY;
                switch (direction)
                {
                    case ScrollDirection.Up:
                        originX = cursor.X - CanvasWidthDip / 2 * dpi;
                        originY = cursor.Y - (_startDistance + 2 + offset + GlyphPaddingYDip) * dpi;
                        break;
                    case ScrollDirection.Down:
                        originX = cursor.X - CanvasWidthDip / 2 * dpi;
                        originY = cursor.Y + (_startDistance - 14 + offset - GlyphPaddingYDip) * dpi;
                        break;
                    case ScrollDirection.Left:
                        originX = cursor.X - (_startDistance + 14) * dpi;
                        originY = cursor.Y - CanvasHeightDip / 2 * dpi;
                        break;
                    default:
                        originX = cursor.X + (_startDistance - 26) * dpi;
                        originY = cursor.Y - CanvasHeightDip / 2 * dpi;
                        break;
                }

                var scaleBucket = Math.Clamp(
                    (int)Math.Round((1 - scale) * 100),
                    0,
                    8);
                var mask = GetMask(
                    width,
                    height,
                    dpi,
                    direction,
                    scaleBucket,
                    1 - scaleBucket / 100.0);
                var color = ToColor(_argbColor);
                var requiredBytes = width * height * 4;
                if (_tintedPixels == null || _tintedPixels.Length != requiredBytes)
                {
                    _tintedPixels = new byte[requiredBytes];
                    _hasTintedPixels = false;
                }

                var maskKey = new MaskKey(
                    (int)Math.Round(dpi * 1000),
                    (int)direction,
                    scaleBucket);
                if (!_hasTintedPixels
                    || !_tintedKey.Equals(maskKey)
                    || _tintedColor != _argbColor)
                {
                    PaintMask(
                        mask,
                        _tintedPixels,
                        color.R,
                        color.G,
                        color.B,
                        color.A);
                    _tintedKey = maskKey;
                    _tintedColor = _argbColor;
                    _hasTintedPixels = true;
                }

                var opacityByte = (byte)Math.Clamp(
                    Math.Round(opacity * 255),
                    0,
                    255);
                _window.PresentPixels(
                    _tintedPixels,
                    width,
                    height,
                    (int)Math.Round(originX),
                    (int)Math.Round(originY),
                    opacityByte);
            }
        }

        private byte[] GetMask(
            int width,
            int height,
            double dpi,
            ScrollDirection direction,
            int scaleBucket,
            double scale)
        {
            var key = new MaskKey(
                (int)Math.Round(dpi * 1000),
                (int)direction,
                scaleBucket);
            if (_maskCache.TryGetValue(key, out var cached))
            {
                return cached;
            }

            var mask = new byte[width * height];
            using (var bitmap = new Bitmap(width, height, PixelFormat.Format32bppPArgb))
            using (var graphics = Graphics.FromImage(bitmap))
            using (var path = new GraphicsPath())
            using (var pen = new Pen(Color.White, Math.Max(1f, 3f * (float)dpi)))
            {
                graphics.Clear(Color.Transparent);
                graphics.CompositingMode = CompositingMode.SourceOver;
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;

                path.AddLine(2f * (float)dpi, 14f * (float)dpi, 14f * (float)dpi, 2f * (float)dpi);
                path.AddLine(14f * (float)dpi, 2f * (float)dpi, 26f * (float)dpi, 14f * (float)dpi);

                var angle = direction switch
                {
                    ScrollDirection.Right => 90f,
                    ScrollDirection.Down => 180f,
                    ScrollDirection.Left => 270f,
                    _ => 0f
                };
                graphics.TranslateTransform(
                    (float)(CanvasWidthDip / 2 * dpi),
                    (float)(CanvasHeightDip / 2 * dpi));
                graphics.RotateTransform(angle);
                graphics.ScaleTransform((float)scale, (float)scale);
                graphics.TranslateTransform(
                    (float)(-GlyphWidthDip / 2 * dpi),
                    (float)(-GlyphHeightDip / 2 * dpi));
                graphics.DrawPath(pen, path);

                var rect = new Rectangle(0, 0, width, height);
                var data = bitmap.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
                try
                {
                    var source = new byte[data.Stride * height];
                    Marshal.Copy(data.Scan0, source, 0, source.Length);
                    for (var y = 0; y < height; y++)
                    {
                        var sourceRow = y * data.Stride;
                        var targetRow = y * width;
                        for (var x = 0; x < width; x++)
                        {
                            mask[targetRow + x] = source[sourceRow + x * 4 + 3];
                        }
                    }
                }
                finally
                {
                    bitmap.UnlockBits(data);
                }
            }

            _maskCache[key] = mask;
            return mask;
        }

        private static void PaintMask(
            byte[] mask,
            byte[] destination,
            byte red,
            byte green,
            byte blue,
            byte alpha)
        {
            for (var i = 0; i < mask.Length; i++)
            {
                var destinationIndex = i * 4;
                var coverage = mask[i];
                if (coverage == 0 || alpha == 0)
                {
                    destination[destinationIndex] = 0;
                    destination[destinationIndex + 1] = 0;
                    destination[destinationIndex + 2] = 0;
                    destination[destinationIndex + 3] = 0;
                    continue;
                }

                var outputAlpha = (byte)(coverage * alpha / 255);
                destination[destinationIndex] = (byte)(blue * outputAlpha / 255);
                destination[destinationIndex + 1] = (byte)(green * outputAlpha / 255);
                destination[destinationIndex + 2] = (byte)(red * outputAlpha / 255);
                destination[destinationIndex + 3] = outputAlpha;
            }
        }

        private readonly struct MaskKey : IEquatable<MaskKey>
        {
            private readonly int _dpiKey;
            private readonly int _direction;
            private readonly int _scaleBucket;

            public MaskKey(int dpiKey, int direction, int scaleBucket)
            {
                _dpiKey = dpiKey;
                _direction = direction;
                _scaleBucket = scaleBucket;
            }

            public bool Equals(MaskKey other)
            {
                return _dpiKey == other._dpiKey
                    && _direction == other._direction
                    && _scaleBucket == other._scaleBucket;
            }

            public override bool Equals(object obj)
            {
                return obj is MaskKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(_dpiKey, _direction, _scaleBucket);
            }
        }

        private NativePoint GetCursorOrFallback()
        {
            if (GetCursorPos(out var cursor))
            {
                return cursor;
            }

            return _hasInitialCursor ? _initialCursor : new NativePoint();
        }

        private int GetFramePeriodForCursor(int x, int y)
        {
            var frameRate = _configuredFrameRate;
            if (frameRate <= 0)
            {
                var monitor = MonitorHelper.GetMonitorHandleForPoint(x, y);
                frameRate = MonitorHelper.GetRefreshRateForMonitor(monitor);
                if (frameRate <= 1)
                {
                    frameRate = 60;
                }
            }

            frameRate = Math.Clamp(frameRate, 30, 120);
            return Math.Clamp((int)Math.Floor(1000.0 / frameRate), 2, 34);
        }

        private static Color ToColor(int argb)
        {
            return Color.FromArgb(
                (byte)((argb >> 24) & 0xFF),
                (byte)((argb >> 16) & 0xFF),
                (byte)((argb >> 8) & 0xFF),
                (byte)(argb & 0xFF));
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out NativePoint point);

        [DllImport("winmm.dll")]
        private static extern uint timeBeginPeriod(uint period);

        [DllImport("winmm.dll")]
        private static extern uint timeEndPeriod(uint period);
    }
}
