using System;

namespace Echo.Session
{
    /// <summary>One push felt in the hand: full at once, then dying away. A stronger one takes over a weaker one, never the other way round.</summary>
    public sealed class RumblePulse
    {
        float _low;
        float _high;
        float _seconds;
        float _left;

        float Share => _left <= 0f ? 0f : Math.Min(1f, _left / (_seconds * 0.6f));

        /// <summary>The heavy motor now, 0 to 1.</summary>
        public float Low => _low * Share;

        /// <summary>The light one, 0 to 1.</summary>
        public float High => _high * Share;

        public void Play(float low, float high, float seconds)
        {
            if (seconds <= 0f || low + high < Low + High)
            {
                return;
            }

            _low = low;
            _high = high;
            _seconds = _left = seconds;
        }

        public void Tick(float deltaTime) => _left = Math.Max(0f, _left - deltaTime);

        public void Stop() => _left = 0f;
    }
}
