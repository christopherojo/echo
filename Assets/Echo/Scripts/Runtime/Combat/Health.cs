using System;

namespace Echo.Combat
{
    /// <summary>Hit points for anything that can be damaged and die.</summary>
    public sealed class Health
    {
        public Health(float max)
        {
            if (max <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(max), "Max health must be positive.");
            }

            Max = max;
            Current = max;
        }

        public float Max { get; private set; }
        public float Current { get; private set; }
        public bool IsDead => Current <= 0f;
        public float Fraction => Current / Max;

        /// <summary>Updates max health (e.g. from Hardy Vessel upgrade) and optionally heals by <paramref name="healDelta"/>.</summary>
        public void SetMax(float newMax, float healDelta = 0f)
        {
            if (newMax <= 0f)
            {
                return;
            }

            Max = newMax;
            if (!IsDead && healDelta > 0f)
            {
                Current = Math.Min(Max, Current + healDelta);
            }
            else if (Current > Max)
            {
                Current = Max;
            }
        }

        /// <summary>Removes health. Returns true only if this damage killed it. Ignored once dead.</summary>
        public bool Damage(float amount)
        {
            if (IsDead || amount <= 0f)
            {
                return false;
            }

            Current = Math.Max(0f, Current - amount);
            return IsDead;
        }

        /// <summary>Carried over from another stage: anything above zero, up to the maximum.</summary>
        public void Set(float value)
        {
            if (value > 0f)
            {
                Current = Math.Min(value, Max);
            }
        }

        /// <summary>Restores up to <paramref name="amount"/> HP if alive. Returns the actual amount healed.</summary>
        public float Heal(float amount)
        {
            if (IsDead || amount <= 0f || Current >= Max)
            {
                return 0f;
            }

            float before = Current;
            Current = Math.Min(Max, Current + amount);
            return Current - before;
        }

        public void Restore()
        {
            Current = Max;
        }
    }
}
