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

        public float Max { get; }
        public float Current { get; private set; }
        public bool IsDead => Current <= 0f;
        public float Fraction => Current / Max;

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

        public void Restore()
        {
            Current = Max;
        }
    }
}
