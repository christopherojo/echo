using System;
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
        [Tooltip("Memory for level 1: the journey begins at 0, and the lessons of the first stage give this much (N323).")]
        [Min(1)] public int FirstLevelMemory = 60;

        [Tooltip("Memory needed to reach Level 2 from Level 1.")]
        [Min(10)] public int BaseMemoryPerLevel = 60;

        [Tooltip("Extra memory required for each subsequent level.")]
        [Min(0)] public int MemoryPerLevelStep = 35;

        [Tooltip("Memory for each step up, from level 1 on. Levels past the end of the list follow the two numbers above.")]
        public int[] MemorySteps = Array.Empty<int>();

        [Tooltip("Maximum shared level reachable in a run.")]
        [Min(2)] public int MaxLevel = 15;

        [Header("How high along the way")]
        [Tooltip("The highest level until the first of the bosses below is beaten.")]
        [Min(2)] public int FirstCap = 5;

        [Tooltip("Each lets the party grow further. Empty: only the maximum level counts.")]
        public LevelCap[] Caps = Array.Empty<LevelCap>();

        [Header("Memory drops")]
        [Tooltip("Minimum memory dropped by a beaten ordinary enemy.")]
        [Min(1)] public int MinEnemyMemory = 12;

        [Tooltip("Maximum memory dropped by a beaten ordinary enemy.")]
        [Min(1)] public int MaxEnemyMemory = 32;

        [Tooltip("Enemy max health divided by this determines its memory drop (clamped to min..max).")]
        [Min(0.5f)] public float HealthPerMemory = 3f;

        [Tooltip("Memory dropped by a beaten boss.")]
        [Min(10)] public int BossMemory = 80;

        [Tooltip("In a fight meant for one there are only half as many enemies: what each gives is this many times as much.")]
        [Min(1f)] public float AloneMemory = 1f;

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

        [Header("The first choice of all")]
        [Tooltip("Who hasn't made their first choice after so long sees it glow (s, N323).")]
        [Min(1f)] public float GlowAfter = 30f;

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

        [Tooltip("Added running speed per Fleet Foot pick (0.08 = +8%).")]
        [Min(0.01f)] public float RunSpeedStep = 0.08f;

        [Tooltip("Added roll distance per Long Roll pick (0.15 = +15%). A roll takes as long as before.")]
        [Min(0.01f)] public float RollReachStep = 0.15f;

        [Tooltip("How much longer a parry catches a blow per Steady Guard pick (s). A press on the star has 0.07 s to spare without any: a little more is a help, twice as much made every parry easy (N314).")]
        [Min(0.005f)] public float ParryWindowStep = 0.015f;

        [Tooltip("Health that comes back with every enemy this player beats, per Lifeblood pick.")]
        [Min(1f)] public float LifebloodStep = 4f;

        [Header("The most of each that one player can have")]
        [Min(1)] public int MostSwordDamage = 4;
        [Min(1)] public int MostMaxHealth = 4;
        [Min(1)] public int MostAttackSpeed = 3;
        [Min(1)] public int MostEchoLength = 3;
        [Min(1)] public int MostRunSpeed = 3;
        [Min(1)] public int MostRollReach = 2;
        [Min(1)] public int MostParryWindow = 2;
        [Min(1)] public int MostLifeblood = 3;

        /// <summary>How often one player can choose <paramref name="kind"/>.</summary>
        public int MostOf(UpgradeKind kind) => kind switch
        {
            UpgradeKind.SwordDamage => MostSwordDamage,
            UpgradeKind.MaxHealth => MostMaxHealth,
            UpgradeKind.AttackSpeed => MostAttackSpeed,
            UpgradeKind.EchoLength => MostEchoLength,
            UpgradeKind.EchoCharge => MaxExtraEchoCharges,
            UpgradeKind.RunSpeed => MostRunSpeed,
            UpgradeKind.RollReach => MostRollReach,
            UpgradeKind.ParryWindow => MostParryWindow,
            UpgradeKind.Lifeblood => MostLifeblood,
            _ => 0,
        };

        /// <summary>Memory needed to advance from <paramref name="level"/> to <paramref name="level"/> + 1.</summary>
        public int MemoryForLevel(int level)
        {
            if (level <= 0)
            {
                return FirstLevelMemory;
            }

            int step = level - 1;
            if (step < MemorySteps.Length)
            {
                return MemorySteps[step];
            }

            return BaseMemoryPerLevel + step * MemoryPerLevelStep;
        }

        /// <summary>The highest level in the stage with this place on the journey (-1: not on it, so only the first cap is sure).</summary>
        /// <param name="bossBeaten">Whether that stage's own boss is beaten.</param>
        public int CapAt(int stage, bool bossBeaten)
        {
            if (Caps.Length == 0)
            {
                return MaxLevel;
            }

            int cap = FirstCap;
            foreach (LevelCap step in Caps)
            {
                int boss = JourneySaveData.StageIndexFor(step.AfterStage);
                if (stage > boss || stage == boss && bossBeaten)
                {
                    cap = Mathf.Max(cap, step.Level);
                }
            }

            return cap;
        }

        /// <summary>Memory granted by beating an enemy with the given max health.</summary>
        /// <param name="alone">The fight is one for a single player: half as many come.</param>
        /// <param name="share">Less than 1 where more come than for two, so that the whole fight gives the same (N325).</param>
        public int MemoryForEnemy(float enemyMaxHealth, bool isBoss, bool alone = false, float share = 1f)
        {
            int memory = isBoss
                ? BossMemory
                : Mathf.Clamp(Mathf.RoundToInt(enemyMaxHealth / Mathf.Max(0.5f, HealthPerMemory)), MinEnemyMemory, MaxEnemyMemory);
            return Mathf.Max(1, Mathf.RoundToInt(memory * (alone ? AloneMemory : 1f) * share));
        }
    }
}
