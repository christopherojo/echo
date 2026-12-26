using UnityEngine;
using UnityEngine.Serialization;

namespace Echo.Enemies
{
    /// <summary>The Spitter: keeps its distance, aims with a thin line while a violet star glints at its muzzle, then fires a laser. With shards, the Rimebell: rooted, it throws a fan of them instead.</summary>
    [CreateAssetMenu(menuName = "Echo/Ranged Enemy Config", fileName = "Spitter")]
    public sealed class RangedEnemyConfig : EnemyConfig
    {
        public RangedEnemyConfig()
        {
            // Frailer than the Lunger: it relies on distance.
            MaxHealth = 30f;
            MaxAttackers = 2;
            Voice = EnemyVoice.Bud;
        }

        [Header("Spacing")]
        [Tooltip("Backs away when a player is closer than this (m).")]
        [Min(0f)] public float PreferredMinDistance = 6f;

        [Tooltip("Walks closer when the target is farther than this (m). Only shoots within this distance.")]
        [Min(0f)] public float PreferredMaxDistance = 11f;

        [Header("Shot")]
        [Tooltip("Aim telegraph before firing (s). An aim line shows during this time. At least GlintTime + FlareTime.")]
        [Min(0f)] public float AimTime = 0.7f;

        [Tooltip("The small star glints for this long (s)...")]
        [Min(0f)] public float GlintTime = 0.5f;

        [Tooltip("...then spins up to full size in this long (s), and it fires.")]
        [Min(0f)] public float FlareTime = 0.1f;

        [Tooltip("The star at full size, centre to tip (m).")]
        [Min(0f)] public float StarSize = 1.15f;

        [Tooltip("How much the body swells while it charges (0.16 = 16% bigger).")]
        [Range(0f, 0.5f)] public float ChargeSwell = 0.16f;

        [Tooltip("It stops tracking the target this long before firing (s).")]
        [Min(0f)] public float AimLockTime = 0.2f;

        [Tooltip("Stands still after firing (s).")]
        [Min(0f)] public float RecoverTime = 0.5f;

        [Tooltip("Time from one shot to the next aim, at the earliest (s). The first shot comes half this long after it notices you.")]
        [Min(0f)] public float ShotInterval = 2f;

        [Tooltip("Damage of its laser, or of each of its shards, to a player.")]
        [FormerlySerializedAs("ProjectileDamage")]
        [Min(0f)] public float LaserDamage = 10f;

        [Tooltip("Knockback speed on the player (m/s).")]
        [Min(0f)] public float PlayerKnockbackSpeed = 4f;

        [Tooltip("The beam's radius (m): what hits is what shows.")]
        [Min(0.01f)] public float LaserRadius = 0.22f;

        [Tooltip("How far the beam reaches if nothing solid stops it (m).")]
        [Min(0.1f)] public float LaserRange = 16f;

        [Tooltip("How long the beam can hit (s). Each player at most once.")]
        [Min(0f)] public float LaserActiveTime = 0.12f;

        [Tooltip("How long it takes to thin away after that (s). Harmless.")]
        [Min(0.01f)] public float LaserFadeTime = 0.22f;

        [Header("Shards")]
        [Tooltip("How many shards it throws in a fan instead of the laser. 0: the laser.")]
        [Min(0)] public int ShardCount = 0;

        [Tooltip("Angle between one shard and the next (degrees): wide enough to stand between them.")]
        [Min(0f)] public float ShardSpread = 22f;

        [Tooltip("How fast they fly (m/s). Players run at 7.")]
        [Min(0.1f)] public float ShardSpeed = 6.2f;

        [Tooltip("A shard hits within this distance of its middle (m).")]
        [Min(0.01f)] public float ShardRadius = 0.26f;

        [Tooltip("How far they fly before they fall to pieces (m).")]
        [Min(0.1f)] public float ShardRange = 13f;

        [Header("Lob")]
        [Tooltip("It throws a lump of molten metal in an arc instead of the laser, to where its target stands. With two players standing, one at each.")]
        public bool Lobs;

        [Tooltip("How long a lump is in the air (s).")]
        [Min(0.1f)] public float LobTime = 0.95f;

        [Tooltip("How high it goes above the straight line (m).")]
        [Min(0f)] public float LobHeight = 3.2f;

        [Tooltip("It aims this share of the way ahead of a running target. 0: at where they are.")]
        [Range(0f, 1f)] public float LobLead = 0.4f;

        [Tooltip("Coming down it hurts within this distance (m), as much as LaserDamage...")]
        [Min(0f)] public float LobRadius = 1.2f;

        [Tooltip("...and leaves a pool this big (m) that burns this long (s) and bites this hard.")]
        [Min(0f)] public float PoolRadius = 1.35f;
        [Min(0f)] public float PoolTime = 3.6f;
        [Min(0f)] public float PoolDamage = 6f;

        [Tooltip("Dying, it runs out into a pool this big (m).")]
        [Min(0f)] public float SpillRadius = 1.6f;

        [Header("Feet")]
        [Tooltip("Ground speed at which its walking take keeps pace (m/s).")]
        [Min(0.1f)] public float Stride = EnemyMotions.SpitterStride;

        [Header("Guard")]
        [Tooltip("Its closed bell is hard: a plunging smash only lands while it is open (aiming, or just after it threw).")]
        public bool ClosedTurnsSmashes;
    }
}
