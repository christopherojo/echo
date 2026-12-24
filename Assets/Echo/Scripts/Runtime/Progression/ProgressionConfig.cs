using UnityEngine;

namespace Echo.Progression
{
    /// <summary>
    /// Tuning for D63 shared levelling and individual 1-of-3 upgrades. Lives in Assets/Echo/Config/Progression.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Progression Config", fileName = "Progression")]
    public sealed class ProgressionConfig : ScriptableObject
    {
        [Header("Shared level bar")]
        [Tooltip("Memory needed to reach Level 2 from Level 1.")]
        [Min(10)] public int BaseMemoryPerLevel = 60;

        [Tooltip("Extra memory required for each subsequent level.")]
        [Min(0)] public int MemoryPerLevelStep = 35;

        [Tooltip("Maximum shared level reachable in a run.")]
        [Min(2)] public int MaxLevel = 10;

        [Header("Memory drops")]
        [Tooltip("Minimum memory dropped by a beaten ordinary enemy.")]
        [Min(1)] public int MinEnemyMemory = 12;

        [Tooltip("Maximum memory dropped by a beaten ordinary enemy.")]
        [Min(1)] public int MaxEnemyMemory = 32;

        [Tooltip("Enemy max health divided by this determines its memory drop (clamped to min..max).")]
        [Min(0.5f)] public float HealthPerMemory = 3f;

        [Tooltip("Memory dropped by a beaten boss.")]
        [Min(10)] public int BossMemory = 80;

        [Tooltip("How many flying memory pieces burst out of a beaten enemy.")]
        [Min(1)] public int MinOrbs = 3;
        [Min(1)] public int MaxOrbs = 6;

        [Tooltip("Initial outward scatter duration before memory pieces home to players (s).")]
        [Min(0.05f)] public float OrbScatterTime = 0.42f;

        [Tooltip("Speed at which memory pieces fly toward players (m/s).")]
        [Min(2f)] public float OrbSeekSpeed = 13f;

        [Tooltip("Distance at which a player absorbs a flying memory piece (m).")]
        [Min(0.2f)] public float OrbPickupRadius = 1.1f;

        [Tooltip("Safety timeout so a piece is always absorbed even if players teleport away (s).")]
        [Min(0.5f)] public float OrbMaxLifetime = 3.2f;

        [Header("Per-player upgrade steps")]
        [Tooltip("Added sword damage multiplier per Keen Edge pick (0.15 = +15%).")]
        [Min(0.01f)] public float DamageStep = 0.15f;

        [Tooltip("Added max health (and immediate heal) per Hardy Vessel pick.")]
        [Min(1f)] public float HealthStep = 20f;

        [Tooltip("Added attack speed multiplier per Swift Stance pick (0.12 = +12%).")]
        [Min(0.01f)] public float AttackSpeedStep = 0.12f;

        [Tooltip("Added planted echo recording duration per Longer Echo pick (s).")]
        [Min(0.1f)] public float EchoLengthStep = 0.5f;

        [Tooltip("Maximum extra echo charges one player can add beyond the base cap.")]
        [Min(1)] public int MaxExtraEchoCharges = 2;

        /// <summary>Memory needed to advance from <paramref name="level"/> to <paramref name="level"/> + 1.</summary>
        public int MemoryForLevel(int level)
        {
            int step = Mathf.Max(0, level - 1);
            return BaseMemoryPerLevel + step * MemoryPerLevelStep;
        }

        /// <summary>Memory granted by beating an enemy with the given max health.</summary>
        public int MemoryForEnemy(float enemyMaxHealth, bool isBoss)
        {
            if (isBoss)
            {
                return BossMemory;
            }

            int scaled = Mathf.RoundToInt(enemyMaxHealth / Mathf.Max(0.5f, HealthPerMemory));
            return Mathf.Clamp(scaled, MinEnemyMemory, MaxEnemyMemory);
        }
    }
}
