using System;
using System.Collections.Generic;

namespace Echo.Audio
{
    /// <summary>
    /// Engine-free per-cue cooldown and voice limiter so overlapping co-op hits never double-clip or flood the mix.
    /// </summary>
    public sealed class CueLimiter
    {
        readonly float _defaultCooldown;
        readonly int _maxVoicesPerCue;
        readonly Dictionary<int, CueSlot> _slots = new Dictionary<int, CueSlot>();

        sealed class CueSlot
        {
            public float LastPlayed = float.NegativeInfinity;
            public readonly List<float> ActiveEnds = new List<float>(4);
        }

        public CueLimiter(float defaultCooldown = 0.04f, int maxVoicesPerCue = 2)
        {
            if (defaultCooldown < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(defaultCooldown));
            }

            if (maxVoicesPerCue < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxVoicesPerCue));
            }

            _defaultCooldown = defaultCooldown;
            _maxVoicesPerCue = maxVoicesPerCue;
        }

        /// <summary>
        /// Attempts to reserve a voice for <paramref name="cueId"/> at <paramref name="now"/> (unscaled seconds).
        /// Returns false if the cue is still in cooldown or at its simultaneous voice cap.
        /// </summary>
        public bool TryAcquire(int cueId, float now, float duration, float cooldown = -1f)
        {
            if (!_slots.TryGetValue(cueId, out CueSlot slot))
            {
                slot = new CueSlot();
                _slots[cueId] = slot;
            }

            PruneExpired(slot, now);

            float effectiveCooldown = cooldown >= 0f ? cooldown : _defaultCooldown;
            if (now - slot.LastPlayed < effectiveCooldown)
            {
                return false;
            }

            if (slot.ActiveEnds.Count >= _maxVoicesPerCue)
            {
                return false;
            }

            slot.LastPlayed = now;
            slot.ActiveEnds.Add(now + Math.Max(0f, duration));
            return true;
        }

        /// <summary>It was heard so short a time ago that hearing it again would only be louder.</summary>
        public bool IsCooling(int cueId, float now, float cooldown = -1f)
        {
            return _slots.TryGetValue(cueId, out CueSlot slot) && now - slot.LastPlayed < (cooldown >= 0f ? cooldown : _defaultCooldown);
        }

        /// <summary>Frees one active voice slot for <paramref name="cueId"/> when a sound is stopped early.</summary>
        public void Release(int cueId, float now)
        {
            if (!_slots.TryGetValue(cueId, out CueSlot slot))
            {
                return;
            }

            PruneExpired(slot, now);
            if (slot.ActiveEnds.Count > 0)
            {
                slot.ActiveEnds.RemoveAt(0);
            }
        }

        /// <summary>Number of currently active voices for <paramref name="cueId"/> at <paramref name="now"/>.</summary>
        public int ActiveVoices(int cueId, float now)
        {
            if (!_slots.TryGetValue(cueId, out CueSlot slot))
            {
                return 0;
            }

            PruneExpired(slot, now);
            return slot.ActiveEnds.Count;
        }

        /// <summary>Resets all cooldown and active-voice tracking.</summary>
        public void Clear()
        {
            _slots.Clear();
        }

        static void PruneExpired(CueSlot slot, float now)
        {
            for (int i = slot.ActiveEnds.Count - 1; i >= 0; i--)
            {
                if (slot.ActiveEnds[i] <= now)
                {
                    slot.ActiveEnds.RemoveAt(i);
                }
            }
        }
    }
}
