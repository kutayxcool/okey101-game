using System.Collections.Generic;

namespace Okey.Game.Audio
{
    /// <summary>
    /// Enforces minimum spacing and concurrent voice limits on rapid-fire tile SFX
    /// to prevent overlapping audio chaos during dealing or rapid bot turns.
    /// </summary>
    public sealed class AudioVoiceLimiter
    {
        readonly float minInterval;
        readonly float windowSeconds;
        readonly int maxVoicesInWindow;
        readonly Queue<float> recentTimestamps = new();
        float lastAccepted = -999f;

        public AudioVoiceLimiter(float minIntervalSeconds = 0.055f, float windowSeconds = 0.35f, int maxVoicesInWindow = 4)
        {
            this.minInterval = minIntervalSeconds;
            this.windowSeconds = windowSeconds;
            this.maxVoicesInWindow = maxVoicesInWindow;
        }

        public bool TryAcquire(float now)
        {
            if (now - lastAccepted < minInterval) return false;

            while (recentTimestamps.Count > 0 && now - recentTimestamps.Peek() > windowSeconds)
                recentTimestamps.Dequeue();

            if (recentTimestamps.Count >= maxVoicesInWindow) return false;

            lastAccepted = now;
            recentTimestamps.Enqueue(now);
            return true;
        }

        public void Reset()
        {
            recentTimestamps.Clear();
            lastAccepted = -999f;
        }
    }
}
