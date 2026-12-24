using System;

namespace Echo.Audio
{
    /// <summary>
    /// Pure-C# Soulslike low-HP heartbeat gating, interval, and quiet-volume math.
    /// Pulses gently whenever any living local player drops below 28% HP (~1.05–1.35 s cadence, 0.28–0.42 volume)
    /// and signals immediate stop when paused, dead, or healed above the critical threshold.
    /// </summary>
    public sealed class LowHealthHeartbeatLogic
    {
        /// <summary>Living player HP fraction strictly below which the heartbeat engages (28%).</summary>
        public const float CriticalThreshold = 0.28f;

        /// <summary>Shortest beat interval at near-death HP (seconds).</summary>
        public const float MinInterval = 1.05f;

        /// <summary>Longest beat interval just below the 28% threshold (seconds).</summary>
        public const float MaxInterval = 1.35f;

        /// <summary>Quiet base heartbeat volume just below the 28% threshold.</summary>
        public const float MinVolume = 0.28f;

        /// <summary>Capped heartbeat volume at near-death HP (non-fatiguing).</summary>
        public const float MaxVolume = 0.42f;

        bool _active;
        float _cooldown;

        public bool IsActive => _active;
        public float TimeUntilNextBeat => _active ? Math.Max(0f, _cooldown) : 0f;

        /// <summary>True when a living player is strictly below <see cref="CriticalThreshold"/> and not paused.</summary>
        public static bool ShouldBeat(float minLivingFraction, bool paused)
        {
            return !paused && minLivingFraction > 0f && minLivingFraction < CriticalThreshold;
        }

        /// <summary>Normalized critical severity in [0, 1] (0 at >= 28% HP or dead, approaches 1 near 0% HP).</summary>
        public static float ComputeSeverity(float minLivingFraction)
        {
            if (minLivingFraction <= 0f || minLivingFraction >= CriticalThreshold)
            {
                return 0f;
            }

            float raw = (CriticalThreshold - minLivingFraction) / CriticalThreshold;
            return raw < 0f ? 0f : (raw > 1f ? 1f : raw);
        }

        /// <summary>Seconds between heartbeat pulses in [<see cref="MinInterval"/>, <see cref="MaxInterval"/>].</summary>
        public static float ComputeInterval(float minLivingFraction)
        {
            float severity = ComputeSeverity(minLivingFraction);
            return MaxInterval + (MinInterval - MaxInterval) * severity;
        }

        /// <summary>Quiet playback volume in [<see cref="MinVolume"/>, <see cref="MaxVolume"/>].</summary>
        public static float ComputeVolume(float minLivingFraction)
        {
            float severity = ComputeSeverity(minLivingFraction);
            return MinVolume + (MaxVolume - MinVolume) * severity;
        }

        /// <summary>Resets internal cadence state (e.g. on disable, destroy, or scene exit).</summary>
        public void Reset()
        {
            _active = false;
            _cooldown = 0f;
        }

        /// <summary>
        /// Advances the heartbeat timer by <paramref name="deltaTime"/>.
        /// Returns true on frames where <c>Sfx_Heartbeat</c> should play at <paramref name="volume"/>.
        /// Sets <paramref name="shouldStop"/> to true when transitioning out of low-HP (paused, dead, or healed)
        /// so the caller immediately halts any currently playing beat.
        /// </summary>
        public bool Tick(float deltaTime, float minLivingFraction, bool paused, out float volume, out bool shouldStop)
        {
            volume = 0f;
            shouldStop = false;

            if (!ShouldBeat(minLivingFraction, paused))
            {
                if (_active)
                {
                    shouldStop = true;
                    _active = false;
                }

                _cooldown = 0f;
                return false;
            }

            float interval = ComputeInterval(minLivingFraction);

            if (!_active)
            {
                _active = true;
                _cooldown = interval;
                volume = ComputeVolume(minLivingFraction);
                return true;
            }

            if (deltaTime <= 0f)
            {
                return false;
            }

            // If HP dropped further, clamp remaining wait so urgency responds promptly.
            if (_cooldown > interval)
            {
                _cooldown = interval;
            }

            _cooldown -= deltaTime;
            if (_cooldown <= 0f)
            {
                _cooldown = interval;
                volume = ComputeVolume(minLivingFraction);
                return true;
            }

            return false;
        }
    }
}
