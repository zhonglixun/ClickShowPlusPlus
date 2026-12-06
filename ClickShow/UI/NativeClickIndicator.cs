using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using ClickShow.Utility;

namespace ClickShow
{
    /// <summary>
    /// Native click/hold ring. It owns a small layered surface and drives its
    /// animation with a dedicated timer instead of a transparent WPF window.
    /// </summary>
    internal sealed class NativeClickIndicator : IDisposable
    {
        internal const double ClickStartScale = 0.2;
        private const double ClickUpDurationRatio = 0.75;
        internal const double ClickStrokeDip = 3.0;
        internal const double HoldStartScale = 0.55;
        internal const double HoldStrokeDip = 3.4;
        private const double BreathingPeriodSeconds = 1.8;
        private const double BreathingScaleLow = 0.985;
        private const double BreathingScaleHigh = 1.025;
        private const double BreathingOpacityLow = 0.68;
        private const double BreathingOpacityHigh = 0.88;

        private readonly object _sync = new object();
        private readonly NativeLayeredWindow _window = new NativeLayeredWindow();
        private Timer _timer;
        private int _timerActive;
        private int _tickBusy;
        private bool _visible;
        private bool _disposed;
        private int _size;
        private int _left;
        private int _top;
        private int _frameRate = 120;
        private double _dpiScale = 1.0;
        private int _argbColor = unchecked((int)0xFF1E90FF);
        private float[] _easing;
        private long _animationStart;
        private double _animationDuration;
        private double _finishStartScale;
        private double _finishStartAlpha;
        private double _finishStartStroke;
        private bool _isHolding;
        private bool _breathing;
        private bool _finishing;
        private int _isIdle = 1;

        public int Width => _size;

        public int Height => _size;

        public int LastLiveTime { get; set; } = Environment.TickCount;

        public bool IsIdle => Volatile.Read(ref _isIdle) == 1;

        public void Prepare()
        {
            Volatile.Write(ref _isIdle, 0);
        }

        public void SetSize(int pixelSize)
        {
            lock (_sync)
            {
                _size = Math.Max(1, pixelSize);
            }
        }

        public void Play(
            int argbColor,
            bool isDown,
            double durationSeconds,
            float[] easing,
            int frameRate)
        {
            if (_disposed)
            {
                return;
            }

            lock (_sync)
            {
                _argbColor = argbColor;
                _easing = easing;
                _isHolding = false;
                _breathing = false;
                _finishing = false;
                _animationDuration = Math.Max(
                    0.05,
                    durationSeconds * (isDown ? 1 : ClickUpDurationRatio));
                _animationStart = Stopwatch.GetTimestamp();
                _frameRate = NormalizeFrameRate(frameRate);
                LastLiveTime = Environment.TickCount;
                Volatile.Write(ref _isIdle, 0);
                StartTimer();
                Render(0, isDown ? 1.0 : 0.84, ClickStrokeDip, scaleStrokeWidth: false);
            }
        }

        public void BeginHold(int argbColor, int frameRate, bool breathing)
        {
            if (_disposed)
            {
                return;
            }

            lock (_sync)
            {
                _argbColor = argbColor;
                _easing = null;
                _isHolding = true;
                _breathing = breathing;
                _finishing = false;
                _animationStart = Stopwatch.GetTimestamp();
                _frameRate = NormalizeFrameRate(frameRate);
                LastLiveTime = Environment.TickCount;
                Volatile.Write(ref _isIdle, 0);
                StartTimer();
                Render(HoldStartScale, BreathingOpacityLow, HoldStrokeDip, scaleStrokeWidth: false);
            }
        }

        public void SetFrameRate(int frameRate)
        {
            lock (_sync)
            {
                _frameRate = NormalizeFrameRate(frameRate);
                if (Volatile.Read(ref _timerActive) != 0)
                {
                    _timer?.Change(0, FramePeriodMs());
                }
            }
        }

        public void SetDpiScale(double dpiScale)
        {
            lock (_sync)
            {
                _dpiScale = Math.Clamp(dpiScale, 0.5, 4.0);
            }
        }

        /// <summary>Re-render a live hold ring after its DPI, size or monitor changed.</summary>
        public void RefreshHold()
        {
            lock (_sync)
            {
                if (_disposed || !_isHolding)
                {
                    return;
                }

                var (scale, alpha) = GetHoldValues();
                Render(
                    scale,
                    alpha,
                    GetHoldStrokeDip(),
                    scaleStrokeWidth: false);
            }
        }

        public void FinishHold(double durationSeconds, float[] easing, Action completed)
        {
            if (_disposed)
            {
                completed?.Invoke();
                return;
            }

            lock (_sync)
            {
                var (scale, alpha) = GetHoldValues();
                var stroke = GetHoldStrokeDip();
                _finishStartStroke = stroke;
                _finishStartScale = scale;
                _finishStartAlpha = alpha;
                _easing = easing;
                _isHolding = false;
                _breathing = false;
                _finishing = true;
                _animationDuration = Math.Max(0.05, durationSeconds);
                _animationStart = Stopwatch.GetTimestamp();
                _completion = completed;
                StartTimer();
                Render(scale, alpha, stroke, scaleStrokeWidth: false);
            }
        }

        private Action _completion;

        public void MoveTo(int left, int top)
        {
            lock (_sync)
            {
                _left = left;
                _top = top;
                if (_visible)
                {
                    _window.Present(_left, _top);
                }
            }
        }

        public void Close()
        {
            Dispose();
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
                StopTimer();
                _visible = false;
                _window.Dispose();
                Volatile.Write(ref _isIdle, 1);
            }
        }

        private void StartTimer()
        {
            if (Interlocked.CompareExchange(ref _timerActive, 1, 0) == 0)
            {
                timeBeginPeriod(1);
                _timer = new Timer(OnTick, null, 0, FramePeriodMs());
            }
            else
            {
                _timer?.Change(0, FramePeriodMs());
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
            timeEndPeriod(1);
            if (_visible)
            {
                _window.Hide();
                _visible = false;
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
                bool complete = false;
                Action completion = null;
                lock (_sync)
                {
                    if (_disposed)
                    {
                        complete = true;
                    }
                    else if (_isHolding)
                    {
                        if (_breathing)
                        {
                            var (scale, alpha) = GetHoldValues();
                            Render(
                                scale,
                                alpha,
                                GetHoldStrokeDip(),
                                scaleStrokeWidth: false);
                        }
                    }
                    else
                    {
                        var progress = Math.Clamp(
                            (Stopwatch.GetTimestamp() - _animationStart)
                            / (double)Stopwatch.Frequency
                            / Math.Max(0.001, _animationDuration),
                            0,
                            1);
                        if (_finishing)
                        {
                            var eased = EvaluateEasing(progress);
                            var scale = _finishStartScale
                                + (1 - _finishStartScale) * eased;
                            var alpha = _finishStartAlpha * (1 - progress);
                            var stroke = _finishStartStroke
                                + (ClickStrokeDip - _finishStartStroke) * progress;
                            Render(scale, alpha, stroke, scaleStrokeWidth: false);
                        }
                        else
                        {
                            var scale = ClickStartScale
                                + (1 - ClickStartScale) * EvaluateEasing(progress);
                            Render(scale, 1 - progress, ClickStrokeDip, scaleStrokeWidth: false);
                        }

                        complete = progress >= 1;
                        if (complete)
                        {
                            completion = _completion;
                            _completion = null;
                        }
                    }

                    if (complete)
                    {
                        _visible = false;
                        _window.Hide();
                        Volatile.Write(ref _isIdle, 1);
                        StopTimer();
                    }
                }

                completion?.Invoke();
            }
            catch (Exception ex)
            {
                AppLog.Error("Native click indicator render failed.", ex);
                lock (_sync)
                {
                    CompleteWithoutCallback();
                }
            }
            finally
            {
                Volatile.Write(ref _tickBusy, 0);
            }
        }

        private void CompleteWithoutCallback()
        {
            _visible = false;
            _window.Hide();
            Volatile.Write(ref _isIdle, 1);
            StopTimer();
        }

        private (double Scale, double Alpha) GetHoldValues()
        {
            if (!_breathing)
            {
                return (HoldStartScale, 0.8);
            }

            var elapsed = (Stopwatch.GetTimestamp() - _animationStart)
                / (double)Stopwatch.Frequency;
            var wave = EvaluateBreathingWave(elapsed);
            var scale = HoldStartScale
                * (BreathingScaleLow + (BreathingScaleHigh - BreathingScaleLow) * wave);
            var alpha = BreathingOpacityLow
                + (BreathingOpacityHigh - BreathingOpacityLow) * wave;
            return (scale, alpha);
        }

        internal static double EvaluateBreathingWave(double elapsedSeconds)
        {
            var phase = Math.Max(0, elapsedSeconds) / BreathingPeriodSeconds;
            return 0.5 - 0.5 * Math.Cos(phase * Math.PI * 2);
        }

        internal static double EvaluateBreathingStrokeDip(
            double baseStrokeDip,
            double elapsedSeconds)
        {
            var wave = EvaluateBreathingWave(elapsedSeconds);
            return baseStrokeDip
                * (BreathingScaleLow
                   + (BreathingScaleHigh - BreathingScaleLow) * wave);
        }

        private double GetHoldStrokeDip()
        {
            if (!_breathing)
            {
                return HoldStrokeDip;
            }

            var elapsed = (Stopwatch.GetTimestamp() - _animationStart)
                / (double)Stopwatch.Frequency;
            return EvaluateBreathingStrokeDip(HoldStrokeDip, elapsed);
        }

        internal static float EvaluateStrokePixels(
            double strokeDip,
            double dpiScale,
            double scale,
            bool scaleStrokeWidth = false)
        {
            var effectiveScale = scaleStrokeWidth ? Math.Max(0.01, scale) : 1.0;
            return Math.Max(
                1f,
                (float)(strokeDip * Math.Max(0.01, dpiScale) * effectiveScale));
        }

        private double EvaluateEasing(double progress)
        {
            if (_easing == null || _easing.Length < 2)
            {
                return progress;
            }

            var position = progress * (_easing.Length - 1);
            var index = Math.Min((int)position, _easing.Length - 2);
            var fraction = position - index;
            return _easing[index] + (_easing[index + 1] - _easing[index]) * fraction;
        }

        internal static int EvaluatePixelSize(double sizeDip, double dpiScale)
        {
            return Math.Max(
                1,
                (int)Math.Round(
                    sizeDip * Math.Max(0.01, dpiScale),
                    MidpointRounding.AwayFromZero));
        }

        private void Render(
            double scale,
            double alpha,
            double strokeDip,
            bool scaleStrokeWidth)
        {
            if (_size <= 1)
            {
                return;
            }

            var effectiveAlpha = (int)Math.Clamp(
                Math.Round((( _argbColor >> 24) & 0xFF) * Math.Clamp(alpha, 0, 1)),
                0,
                255);
            var color = Color.FromArgb(
                effectiveAlpha,
                (_argbColor >> 16) & 0xFF,
                (_argbColor >> 8) & 0xFF,
                _argbColor & 0xFF);
            // Keep the stroke crisp and consistent with the WPF preview.
            var stroke = EvaluateStrokePixels(
                strokeDip,
                _dpiScale,
                scale,
                scaleStrokeWidth);

            _window.Render(_size, _size, graphics =>
            {
                graphics.Clear(Color.Transparent);
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                var diameter = Math.Max(1f, (_size - stroke * 2) * (float)scale);
                var offset = (_size - diameter) / 2f;
                using var pen = new Pen(color, stroke)
                {
                    LineJoin = LineJoin.Round,
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                graphics.DrawEllipse(pen, offset, offset, diameter, diameter);
            });
            _window.Present(_left, _top);
            _visible = true;
        }

        private int FramePeriodMs()
        {
            return Math.Clamp((int)Math.Floor(1000.0 / _frameRate), 2, 34);
        }

        private static int NormalizeFrameRate(int frameRate)
        {
            return Math.Clamp(frameRate <= 0 ? 120 : frameRate, 30, 120);
        }

        [System.Runtime.InteropServices.DllImport("winmm.dll")]
        private static extern uint timeBeginPeriod(uint period);

        [System.Runtime.InteropServices.DllImport("winmm.dll")]
        private static extern uint timeEndPeriod(uint period);
    }
}
