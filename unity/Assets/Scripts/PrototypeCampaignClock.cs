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
            // The public accumulator is a float, whose resolution becomes coarser
            // than one microsecond as it grows. Millisecond quantization stays safely
            // below float precision for ordinary campaign backlogs and makes 20ms/60ms
            // frame streams exactly comparable.
            const double millisecondsPerSecond = 1000d;
            double accumulatedMillisValue = (double)accumulatedSeconds * millisecondsPerSecond;
            double elapsedMillisValue = (double)elapsedSeconds * millisecondsPerSecond;
            double durationMillisValue = (double)duration * millisecondsPerSecond;
            long accumulatedMillis = accumulatedMillisValue >= long.MaxValue
                ? long.MaxValue : (long)System.Math.Round(accumulatedMillisValue,
                    System.MidpointRounding.AwayFromZero);
            long elapsedMillis = elapsedMillisValue >= long.MaxValue
                ? long.MaxValue : (long)System.Math.Round(elapsedMillisValue,
                    System.MidpointRounding.AwayFromZero);
            long durationMillis = durationMillisValue >= long.MaxValue
                ? long.MaxValue : System.Math.Max(10L, (long)System.Math.Round(
                    durationMillisValue, System.MidpointRounding.AwayFromZero));

            long totalMillis = long.MaxValue - accumulatedMillis < elapsedMillis
                ? long.MaxValue : accumulatedMillis + elapsedMillis;
            if (totalMillis < durationMillis)
            {
                accumulatedSeconds = (float)(totalMillis / millisecondsPerSecond);
                return false;
            }

            totalMillis -= durationMillis;
            accumulatedSeconds = (float)(totalMillis / millisecondsPerSecond);
            if (accumulatedSeconds < 0f) accumulatedSeconds = 0f;
            return true;
        }
    }
}
