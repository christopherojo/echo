using UnityEngine;

namespace Echo.UI
{
    /// <summary>
    /// Engine-independent state for a boss health bar with a trailing damage-drain chip bar (Dark Souls / Elden Ring
    /// style) and a brief white-gold flash when a large chunk is taken off.
    /// </summary>
    public sealed class BossBarState
    {
        public const float DefaultChipHold = 0.28f;
        public const float DefaultChipDrainRate = 0.45f;
        public const float DefaultBigHitThreshold = 0.08f;
        public const float DefaultFlashDuration = 0.22f;
        public const float DefaultFlashPeakAlpha = 0.65f;

        readonly float _chipHold;
        readonly float _chipDrainRate;
        readonly float _bigHitThreshold;
        readonly float _flashDuration;
        readonly float _flashPeakAlpha;

        public BossBarState(
            float chipHold = DefaultChipHold,
            float chipDrainRate = DefaultChipDrainRate,
            float bigHitThreshold = DefaultBigHitThreshold,
            float flashDuration = DefaultFlashDuration,
            float flashPeakAlpha = DefaultFlashPeakAlpha)
        {
            _chipHold = Mathf.Max(0f, chipHold);
            _chipDrainRate = Mathf.Max(0.01f, chipDrainRate);
            _bigHitThreshold = Mathf.Clamp01(bigHitThreshold);
            _flashDuration = Mathf.Max(0.01f, flashDuration);
            _flashPeakAlpha = Mathf.Clamp01(flashPeakAlpha);
            CurrentFraction = 1f;
            ChipFraction = 1f;
        }

        public float CurrentFraction { get; private set; }
        public float ChipFraction { get; private set; }
        public float HoldTimer { get; private set; }
        public float FlashAlpha { get; private set; }
        public bool IsInitialized { get; private set; }

        /// <summary>Immediately sets both health and trailing chip bars to <paramref name="fraction"/> with no hold or flash.</summary>
        public void Snap(float fraction)
        {
            float clamped = Mathf.Clamp01(fraction);
            CurrentFraction = clamped;
            ChipFraction = clamped;
            HoldTimer = 0f;
            FlashAlpha = 0f;
            IsInitialized = true;
        }

        /// <summary>Resets to uninitialized so the next <see cref="SetFraction"/> snaps cleanly.</summary>
        public void Reset()
        {
            CurrentFraction = 1f;
            ChipFraction = 1f;
            HoldTimer = 0f;
            FlashAlpha = 0f;
            IsInitialized = false;
        }

        /// <summary>
        /// Updates the target health fraction (0 to 1). Damage holds the chip bar then drains it smoothly, and hits
        /// removing at least <see cref="DefaultBigHitThreshold"/> trigger a flash. Healing snaps both bars up.
        /// </summary>
        public void SetFraction(float fraction)
        {
            float clamped = Mathf.Clamp01(fraction);
            if (!IsInitialized)
            {
                Snap(clamped);
                return;
            }

            if (clamped < CurrentFraction)
            {
                float drop = CurrentFraction - clamped;
                ChipFraction = Mathf.Max(ChipFraction, CurrentFraction);
                HoldTimer = _chipHold;
                if (drop >= _bigHitThreshold)
                {
                    FlashAlpha = _flashPeakAlpha;
                }

                CurrentFraction = clamped;
            }
            else if (clamped > CurrentFraction)
            {
                CurrentFraction = clamped;
                ChipFraction = clamped;
                HoldTimer = 0f;
            }
        }

        /// <summary>Advances the hold delay, chip drain and big-hit flash decay.</summary>
        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            if (FlashAlpha > 0f)
            {
                FlashAlpha = Mathf.Max(0f, FlashAlpha - (_flashPeakAlpha / _flashDuration) * deltaTime);
            }

            if (ChipFraction <= CurrentFraction)
            {
                ChipFraction = CurrentFraction;
                HoldTimer = 0f;
                return;
            }

            if (HoldTimer > 0f)
            {
                float drainTime = deltaTime - HoldTimer;
                if (drainTime <= 0f)
                {
                    HoldTimer -= deltaTime;
                    return;
                }

                HoldTimer = 0f;
                ChipFraction = Mathf.Max(CurrentFraction, ChipFraction - _chipDrainRate * drainTime);
            }
            else
            {
                ChipFraction = Mathf.Max(CurrentFraction, ChipFraction - _chipDrainRate * deltaTime);
            }
        }
    }
}
