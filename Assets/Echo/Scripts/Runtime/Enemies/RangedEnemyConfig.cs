using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>The Spitter: keeps its distance, aims with a visible line, then fires a slow projectile.</summary>
    [CreateAssetMenu(menuName = "Echo/Ranged Enemy Config", fileName = "Spitter")]
    public sealed class RangedEnemyConfig : EnemyConfig
    {
        public RangedEnemyConfig()
        {
            // Frailer than the Lunger: it relies on distance.
            MaxHealth = 30f;
            MaxAttackers = 2;
        }

        [Header("Spacing")]
        [Tooltip("Backs away when a player is closer than this (m).")]
        [Min(0f)] public float PreferredMinDistance = 6f;

        [Tooltip("Walks closer when the target is farther than this (m). Only shoots within this distance.")]
        [Min(0f)] public float PreferredMaxDistance = 11f;

        [Header("Shot")]
        [Tooltip("Aim telegraph before firing (s). An aim line shows during this time.")]
        [Min(0f)] public float AimTime = 0.7f;

        [Tooltip("It stops tracking the target this long before firing (s).")]
        [Min(0f)] public float AimLockTime = 0.2f;

        [Tooltip("Stands still after firing (s).")]
        [Min(0f)] public float RecoverTime = 0.5f;

        [Tooltip("Time from one shot to the next aim, at the earliest (s). The first shot comes half this long after it notices you.")]
        [Min(0f)] public float ShotInterval = 2f;

        [Tooltip("Projectile speed (m/s). Slow enough to dodge or outrun.")]
        [Min(0.1f)] public float ProjectileSpeed = 9f;

        [Tooltip("Projectile damage to a player.")]
        [Min(0f)] public float ProjectileDamage = 10f;

        [Tooltip("Knockback speed on the player (m/s).")]
        [Min(0f)] public float PlayerKnockbackSpeed = 4f;

        [Tooltip("Projectile radius (m).")]
        [Min(0.01f)] public float ProjectileRadius = 0.3f;

        [Tooltip("Projectile disappears after this long (s).")]
        [Min(0.1f)] public float ProjectileLifetime = 3f;
    }
}
