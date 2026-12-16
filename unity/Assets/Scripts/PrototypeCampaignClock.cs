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

            if (float.IsNaN(hourDurationSeconds) || float.IsInfinity(hourDurationSeconds))
                return false;

            float duration = Mathf.Max(0.01f, hourDurationSeconds);
            accumulatedSeconds += elapsedSeconds;
            if (float.IsInfinity(accumulatedSeconds))
                accumulatedSeconds = float.MaxValue;
            if (accumulatedSeconds < duration) return false;

            accumulatedSeconds -= duration;
            if (accumulatedSeconds < 0f) accumulatedSeconds = 0f;
            return true;
        }
    }
}
