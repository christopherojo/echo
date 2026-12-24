using System;
using UnityEngine;

namespace Echo.Combat
{
    /// <summary>
    /// Tuning for Dark Souls / Hob inspired Echo Flasks and healing drops. Lives in Assets/Echo/Config/EchoFlask.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Echo Flask Config", fileName = "EchoFlask")]
    public sealed class EchoFlaskConfig : ScriptableObject
    {
        [Header("Echo Flask charges")]
        [Tooltip("Charges each player begins a new run with.")]
        [Min(0)] public int StartingCharges = 2;

        [Tooltip("Maximum bankable charges a player can carry.")]
        [Min(1)] public int MaxCharges = 3;

        [Tooltip("Minimum charges restored when reaching a checkpoint (never reduces banked charges above this).")]
        [Min(0)] public int CheckpointRefillTo = 2;

        [Header("Drinking")]
        [Tooltip("Fraction of MaxHealth restored per flask sip (0.45 = 45%).")]
        [Range(0.05f, 1f)] public float HealFraction = 0.45f;

        [Tooltip("Continuous hold duration required to complete the heal (s).")]
        [Min(0.1f)] public float DrinkDuration = 1.5f;

        [Tooltip("Time inside the hold at which 1 charge is consumed and health restores (s).")]
        [Min(0.05f)] public float HealAtTime = 1.5f;

        [Tooltip("Movement speed multiplier while channeling the flask.")]
        [Range(0.1f, 1f)] public float MoveSpeedScale = 0.42f;

        /// <summary>Alias for <see cref="MoveSpeedScale"/>.</summary>
        public float MoveSpeedMultiplier => MoveSpeedScale;

        [Header("Enemy drops")]
        [Tooltip("Flat HP restored by one glowing emerald-gold HealthOrb mote.")]
        [Min(1f)] public float HealthOrbHeal = 14f;

        [Tooltip("Base chance for a regular enemy to drop a HealthOrb.")]
        [Range(0f, 1f)] public float HealthOrbDropChance = 0.35f;

        [Tooltip("Additional drop chance scaled by party missing HP (0 at full HP, +bonus at 0 HP).")]
        [Range(0f, 1f)] public float HealthOrbWoundedBonus = 0.40f;

        [Tooltip("Chance for heavy / elite enemies (non-boss) to drop a +1 Echo Flask charge crystal.")]
        [Range(0f, 1f)] public float FlaskDropChanceHeavy = 0.35f;

        [Tooltip("Enemy MaxHealth at or above which it counts as heavy/elite for guaranteed health drops and flask crystals.")]
        [Min(1f)] public float HeavyEnemyHealthThreshold = 75f;

        /// <summary>Computes the HealthOrb drop probability for the party's worst health fraction.</summary>
        public float HealthOrbChanceForParty(float worstHealthFraction, bool isHeavyOrBoss)
        {
            return ComputeHealthOrbDropChance(HealthOrbDropChance, HealthOrbWoundedBonus, worstHealthFraction, isHeavyOrBoss);
        }

        /// <summary>Pure helper computing drop chance: heavy/boss enemies always drop (1.0).</summary>
        public static float ComputeHealthOrbDropChance(float baseChance, float woundedBonus, float worstHealthFraction, bool isHeavyOrBoss)
        {
            if (isHeavyOrBoss)
            {
                return 1f;
            }

            float clampedHealth = Math.Min(1f, Math.Max(0f, worstHealthFraction));
            float missing = 1f - clampedHealth;
            return Math.Min(1f, Math.Max(0f, baseChance + woundedBonus * missing));
        }
    }
}
