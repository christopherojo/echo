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
        [Tooltip("Charges each player begins every stage with.")]
        [Min(0)] public int StartingCharges = 1;

        [Tooltip("Maximum bankable charges a player can carry.")]
        [Min(1)] public int MaxCharges = 3;

        [Header("Before a boss, and a new try")]
        [Tooltip("The well before a boss heals everybody and fills their flasks up to this many. Whoever has more keeps them.")]
        [Min(0)] public int BossFlasks = 2;

        [Tooltip("How near somebody has to come to it (m).")]
        [Min(0.5f)] public float WellRadius = 3.2f;

        [Tooltip("A new try from a checkpoint never begins with less health than this share, nor with fewer flasks than a stage does.")]
        [Range(0f, 1f)] public float TryAgainHealth = 0.5f;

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
        [Range(0f, 1f)] public float HealthOrbDropChance = 0.1f;

        [Tooltip("The same for a heavy or elite enemy. A boss always leaves some.")]
        [Range(0f, 1f)] public float HealthOrbChanceHeavy = 0.4f;

        [Tooltip("Additional drop chance scaled by party missing HP (0 at full HP, +bonus at 0 HP).")]
        [Range(0f, 1f)] public float HealthOrbWoundedBonus = 0.2f;

        [Tooltip("Chance for heavy / elite enemies (non-boss) to drop a +1 Echo Flask charge crystal.")]
        [Range(0f, 1f)] public float FlaskDropChanceHeavy = 0.15f;

        [Tooltip("Enemy MaxHealth at or above which it counts as heavy/elite: more likely to leave health, and now and then a flask crystal.")]
        [Min(1f)] public float HeavyEnemyHealthThreshold = 75f;

        /// <summary>How likely a fallen enemy leaves health: more so the worse off the worst off of the party is.</summary>
        /// <param name="share">What the players chose on the testing page: 0 none, 1 as usual.</param>
        public float HealthOrbChance(float worstHealthFraction, bool isHeavy, bool isBoss, float share)
        {
            if (isBoss)
            {
                return share > 0f ? 1f : 0f;
            }

            float missing = 1f - Mathf.Clamp01(worstHealthFraction);
            return Mathf.Clamp01(((isHeavy ? HealthOrbChanceHeavy : HealthOrbDropChance) + HealthOrbWoundedBonus * missing) * share);
        }

        /// <summary>How likely it leaves a drink for the flask. A boss always does, whatever the players chose.</summary>
        public float FlaskChance(bool isHeavy, bool isBoss, float share) => isBoss ? 1f : isHeavy ? Mathf.Clamp01(FlaskDropChanceHeavy * share) : 0f;
    }
}
