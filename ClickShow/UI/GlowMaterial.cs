using System;

namespace ClickShow
{
    // All times in seconds. The renderer passes elapsed time, never a frame count.
    internal static class GlowMaterial
    {
        public static float Smooth(float a, float b, float value)
        {
            float t = Math.Clamp((value - a) / (b - a), 0, 1);
            return t * t * (3 - 2 * t);
        }

        public static float Decay(float elapsedSeconds, float timeConstantSeconds) =>
            MathF.Exp(-Math.Max(0, elapsedSeconds) / timeConstantSeconds);

        public static float Approach(float current, float target, float dt, float tau) =>
            target + (current - target) * Decay(dt, tau);

        public static int Lift(int channel, float amount) =>
            channel + (int)MathF.Round((255 - channel) * Math.Clamp(amount, 0, 1));
    }
}
