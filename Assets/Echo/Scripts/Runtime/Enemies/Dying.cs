using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// How an enemy goes down before it breaks to pieces: the first and best part of its own death, quickly, for the many; all of it,
    /// down on the ground and a moment more, for the guards. All times count from the end of the hit stop (s).
    /// </summary>
    public readonly struct Dying
    {
        /// <summary>The push from the last blow is spent after this long.</summary>
        public const float PushTime = 0.4f;

        // The smallest and the largest of the many (m tall), and how long each is seen falling.
        const float Small = 0.8f, Large = 2.2f, ShortFall = 0.28f, LongFall = 0.45f;

        /// <summary>Every take has done its falling half way through; the rest is lying there.</summary>
        const float Falls = 0.5f;

        const float LiesThere = 0.35f;

        Dying(float breaksAt, float downAt, float take, float push)
        {
            Push = push;
            BreaksAt = breaksAt;
            DownAt = downAt;
            Motion = new EnemyMotion(EnemyMotions.Death, take);
        }

        /// <summary>When it breaks.</summary>
        public float BreaksAt { get; }

        /// <summary>When it reaches the ground.</summary>
        public float DownAt { get; }

        /// <summary>How fast the last blow sends it off (m/s).</summary>
        public float Push { get; }

        public EnemyMotion Motion { get; }

        /// <summary>One of the many. <paramref name="height"/>: how tall it is (m).</summary>
        public static Dying Breaking(float height)
        {
            float seen = Mathf.Lerp(ShortFall, LongFall, Mathf.InverseLerp(Small, Large, height));
            return new Dying(seen, seen, seen / Falls, 4.5f);
        }

        /// <summary>A guard goes down as a guard.</summary>
        public static Dying Kneeling(bool large)
        {
            float take = large ? 2.2f : 1.45f;
            return new Dying(take + LiesThere, take * (large ? 0.45f : 0.3f), take, large ? 1.2f : 2.2f);
        }
    }
}
