using UnityEngine;

namespace Eldoria.WorldPrototype
{
    /// <summary>
    /// Deterministic accumulator for fixed one-hour campaign ticks.
    /// Elapsed time is never discarded when a frame cannot process its full backlog.
    /// </summary>
    public static class PrototypeCampaignClock
    {
        public static bool TryConsumeHour(
            ref float accumulatedSeconds,
            float elapsedSeconds,
            float hourDurationSeconds)
        {
            if (float.IsNaN(accumulatedSeconds) || float.IsInfinity(accumulatedSeconds) ||
                accumulatedSeconds < 0f)
                accumulatedSeconds = 0f;

            if (float.IsNaN(elapsedSeconds) || float.IsInfinity(elapsedSeconds) ||
                elapsedSeconds < 0f)
                elapsedSeconds = 0f;

            float duration = float.IsNaN(hourDurationSeconds) ||
                float.IsInfinity(hourDurationSeconds)
                ? 0.01f : Mathf.Max(0.01f, hourDurationSeconds);
            // Quantize each input to microseconds before accumulation. Repeated float
            // additions otherwise drift differently at 1x and 3x frame rates even
            // when both streams represent the same elapsed campaign time.
            const double microsecondsPerSecond = 1000000d;
            double accumulatedMicrosValue = (double)accumulatedSeconds * microsecondsPerSecond;
            double elapsedMicrosValue = (double)elapsedSeconds * microsecondsPerSecond;
            double durationMicrosValue = (double)duration * microsecondsPerSecond;
            long accumulatedMicros = accumulatedMicrosValue >= long.MaxValue
                ? long.MaxValue : (long)System.Math.Round(accumulatedMicrosValue,
                    System.MidpointRounding.AwayFromZero);
            long elapsedMicros = elapsedMicrosValue >= long.MaxValue
                ? long.MaxValue : (long)System.Math.Round(elapsedMicrosValue,
                    System.MidpointRounding.AwayFromZero);
            long durationMicros = durationMicrosValue >= long.MaxValue
                ? long.MaxValue : System.Math.Max(10000L, (long)System.Math.Round(
                    durationMicrosValue, System.MidpointRounding.AwayFromZero));

            long totalMicros = long.MaxValue - accumulatedMicros < elapsedMicros
                ? long.MaxValue : accumulatedMicros + elapsedMicros;
            if (totalMicros < durationMicros)
            {
                accumulatedSeconds = (float)(totalMicros / microsecondsPerSecond);
                return false;
            }

            totalMicros -= durationMicros;
            accumulatedSeconds = (float)(totalMicros / microsecondsPerSecond);
            if (accumulatedSeconds < 0f) accumulatedSeconds = 0f;
            return true;
        }
    }
}
