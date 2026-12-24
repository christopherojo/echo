namespace Echo.Enemies
{
    /// <summary>
    /// Engine-independent state for world-space enemy health bars: trails damage with a 0.22 s hold and smooth 0.65/s
    /// chip drain, snaps immediately on heal, and hides full-HP bars on unhurt foes for a clean screen until struck.
    /// </summary>
    public sealed class EnemyHealthBarState
    {
        public const float DefaultChipHold = 0.22f;
        public const float DefaultChipDrainRate = 0.65f;
        const float FullThreshold = 0.9999f;

        readonly float _chipHold;
        readonly float _chipDrainRate;

        public EnemyHealthBarState(float chipHold = DefaultChipHold, float chipDrainRate = DefaultChipDrainRate)
        {
            _chipHold = chipHold >= 0f ? chipHold : 0f;
            _chipDrainRate = chipDrainRate > 0.01f ? chipDrainRate : DefaultChipDrainRate;
            CurrentFraction = 1f;
            ChipFraction = 1f;
        }

        public float CurrentFraction { get; private set; }
        public float ChipFraction { get; private set; }
        public float HoldTimer { get; private set; }
        public bool IsInitialized { get; private set; }

        /// <summary>Sets both health and trailing chip fraction immediately with no hold delay.</summary>
        public void Snap(float fraction)
        {
            float clamped = Clamp01(fraction);
            CurrentFraction = clamped;
            ChipFraction = clamped;
            HoldTimer = 0f;
            IsInitialized = true;
        }

        /// <summary>Resets to uninitialized so the next <see cref="SetFraction"/> snaps cleanly.</summary>
        public void Reset()
        {
            CurrentFraction = 1f;
            ChipFraction = 1f;
            HoldTimer = 0f;
            IsInitialized = false;
        }

        /// <summary>
        /// Updates the target health fraction (0 to 1). Damage holds the chip bar then drains smoothly; heals snap both
        /// bars immediately.
        /// </summary>
        public void SetFraction(float fraction)
        {
            float clamped = Clamp01(fraction);
            if (!IsInitialized)
            {
                Snap(clamped);
                return;
            }

            if (clamped < CurrentFraction)
            {
                if (CurrentFraction > ChipFraction)
                {
                    ChipFraction = CurrentFraction;
                }

                HoldTimer = _chipHold;
                CurrentFraction = clamped;
            }
            else if (clamped > CurrentFraction)
            {
                CurrentFraction = clamped;
                ChipFraction = clamped;
                HoldTimer = 0f;
            }
        }

        /// <summary>Advances the hold delay and smooth trailing chip drain.</summary>
        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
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
                ChipFraction = Max(CurrentFraction, ChipFraction - _chipDrainRate * drainTime);
            }
            else
            {
                ChipFraction = Max(CurrentFraction, ChipFraction - _chipDrainRate * deltaTime);
            }
        }

        /// <summary>
        /// Whether an enemy's world-space health bar should be visible. Hidden when dead or at 100% HP on unhurt foes
        /// so the scene stays clean until struck, while preserving aroused visibility for lurking/digging foes.
        /// </summary>
        public static bool ShouldShow(float fraction, bool isDead, bool isRoused, bool hidesUntilFound)
        {
            if (isDead)
            {
                return false;
            }

            if (fraction < FullThreshold)
            {
                return true;
            }

            return hidesUntilFound && isRoused;
        }

        static float Clamp01(float value) => value < 0f ? 0f : (value > 1f ? 1f : value);
        static float Max(float a, float b) => a > b ? a : b;
    }
}
