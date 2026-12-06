using System;

namespace ClickShow
{
    internal sealed class ScrollMotionState
    {
        private const double VelocityDecaySeconds = 0.11;
        private const double IdleBeforeFadeSeconds = 0.20;
        private const double FadeOutSeconds = 0.18;

        private double _velocity;
        private double _idleSeconds;

        public ScrollDirection Direction { get; private set; }

        public double Offset { get; private set; }

        public double MaximumOffset { get; private set; } = 18;

        public double Opacity { get; private set; }

        public bool IsActive { get; private set; }

        public double PlaybackRate { get; set; } = 1.0;

        public void Begin(ScrollDirection direction, int maximumOffset)
        {
            Direction = direction;
            MaximumOffset = Math.Clamp(maximumOffset, 4, 30);
            Offset = 0;
            Opacity = 0.95;
            _velocity = 0;
            _idleSeconds = 0;
            IsActive = true;
        }

        public void AddImpulse(int delta)
        {
            if (!IsActive)
            {
                return;
            }

            var notchCount = Math.Clamp(Math.Abs(delta) / 120.0, 0.25, 4.0);
            _velocity = Math.Min(520, _velocity + notchCount * 120);
            _idleSeconds = 0;
            Opacity = Math.Max(Opacity, 0.95);
        }

        public void End()
        {
            _velocity = 0;
            _idleSeconds = 0;
            Offset = 0;
            Opacity = 0;
            IsActive = false;
        }

        public void Advance(double dt)
        {
            if (!IsActive)
            {
                return;
            }

            // 卡顿后不要一次补跳太多，避免视觉上突然飞出。
            dt = Math.Min(dt, 0.04) * Math.Max(0.05, PlaybackRate);
            _velocity *= Math.Exp(-dt / VelocityDecaySeconds);
            Offset = Math.Min(MaximumOffset, Offset + _velocity * dt);
            _idleSeconds += dt;

            Opacity = _idleSeconds <= IdleBeforeFadeSeconds
                ? 0.95
                : Math.Max(0, 0.95 * (1 - (_idleSeconds - IdleBeforeFadeSeconds) / FadeOutSeconds));
            if (Opacity <= 0.01 && _velocity < 1)
            {
                Opacity = 0;
                Offset = 0;
                IsActive = false;
            }
        }
    }
}
