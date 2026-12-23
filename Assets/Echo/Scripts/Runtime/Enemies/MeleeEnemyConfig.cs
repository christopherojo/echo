using System;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>Which of its two attacks a melee enemy is using.</summary>
    public enum MeleeAttackKind
    {
        /// <summary>Long and narrow: step aside.</summary>
        Lunge,

        /// <summary>Short and wide: back away, or parry.</summary>
        Cut,
    }

    /// <summary>Timing, reach and damage of one melee attack.</summary>
    [Serializable]
    public struct MeleeAttack
    {
        [Tooltip("Telegraph before the hit (s).")]
        [Min(0f)] public float WindupTime;

        [Tooltip("It stops turning toward the target this long before the hit (s).")]
        [Min(0f)] public float WindupLockTime;

        [Tooltip("How long the hitbox is live (s).")]
        [Min(0.01f)] public float StrikeTime;

        [Tooltip("Distance it moves forward while the hitbox is live (m).")]
        [Min(0f)] public float StepDistance;

        [Tooltip("Stands still afterwards (s): the opening to punish it.")]
        [Min(0f)] public float RecoverTime;

        [Tooltip("Damage to a player.")]
        [Min(0f)] public float Damage;

        [Tooltip("Knockback speed on the player (m/s).")]
        [Min(0f)] public float PlayerKnockbackSpeed;

        [Tooltip("Hitbox centre relative to its feet, in its local space (m).")]
        public Vector3 HitboxCenter;

        [Tooltip("Hitbox size (m).")]
        public Vector3 HitboxSize;
    }

    /// <summary>
    /// The Lunger: chases, winds up with a visible tell, then either lunges (long, narrow) or cuts wide (short, broad).
    /// Each has its own answer, so the player has to read which one is coming. Long recoveries to punish.
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Melee Enemy Config", fileName = "Lunger")]
    public sealed class MeleeEnemyConfig : EnemyConfig
    {
        [Header("Lunge")]
        [Tooltip("Starts winding up when the target is this close (m).")]
        [Min(0f)] public float AttackRange = 2.2f;

        [Tooltip("Telegraph before the lunge (s). It glows during this time.")]
        [Min(0f)] public float WindupTime = 0.6f;

        [Tooltip("It stops turning toward the target this long before the lunge (s), so a late dodge works.")]
        [Min(0f)] public float WindupLockTime = 0.25f;

        [Tooltip("How long the lunge's hitbox is live (s).")]
        [Min(0.01f)] public float StrikeTime = 0.15f;

        [Tooltip("Distance covered by the lunge (m).")]
        [Min(0f)] public float StrikeLungeDistance = 1.4f;

        [Tooltip("Stands still after the lunge (s): the opening to punish it.")]
        [Min(0f)] public float RecoverTime = 0.8f;

        [Tooltip("Damage to a player.")]
        [Min(0f)] public float Damage = 15f;

        [Tooltip("Knockback speed on the player (m/s).")]
        [Min(0f)] public float PlayerKnockbackSpeed = 7f;

        [Tooltip("Hitbox centre relative to its feet, in its local space (m).")]
        public Vector3 HitboxCenter = new Vector3(0f, 0.7f, 0.9f);

        [Tooltip("Hitbox size (m).")]
        public Vector3 HitboxSize = new Vector3(1.4f, 1.2f, 1.4f);

        [Header("Wide cut")]
        [Tooltip("Prefers the wide cut when the target is this close (m), and the lunge beyond it. Never the same attack three times in a row.")]
        [Min(0f)] public float CutRange = 1.7f;

        public MeleeAttack Cut = new MeleeAttack
        {
            WindupTime = 0.75f,
            WindupLockTime = 0.15f,
            StrikeTime = 0.2f,
            StepDistance = 0.3f,
            RecoverTime = 0.7f,
            Damage = 12f,
            PlayerKnockbackSpeed = 6f,
            HitboxCenter = new Vector3(0f, 0.8f, 0.7f),
            HitboxSize = new Vector3(3.4f, 1.2f, 1.9f),
        };

        [Header("Swing feel")]
        [Tooltip("It gathers itself with a step back this far during a wind-up (m).")]
        [Min(0f)] public float WindupStepBack = 0.2f;

        [Tooltip("Its blade glints gold this long before either attack lands (s): the moment to parry. 0 for no glint.")]
        [Min(0f)] public float ParryCueTime = 0.3f;

        [Header("Light hits")]
        [Tooltip("On: light hits never interrupt an attack; only heavies, the combo finisher and parries do. Off: every hit interrupts it.")]
        public bool ResistLightHits = true;

        [Tooltip("With ResistLightHits: how long a light hit makes it flinch when it isn't attacking (s).")]
        [Min(0f)] public float LightFlinchDuration = 0.2f;

        [Header("Waiting for its turn")]
        [Tooltip("While another enemy is attacking the same player, it circles at about this distance (m).")]
        [Min(0f)] public float WaitDistance = 3.4f;

        [Tooltip("Speed while circling or backing off (m/s).")]
        [Min(0f)] public float CircleSpeed = 1.6f;

        [Tooltip("Ground speed at which its walking take keeps pace (m/s).")]
        [Min(0.1f)] public float Stride = EnemyMotions.LungerStride;

        [Header("Shell")]
        [Tooltip("Share of a blow's damage that gets through while it is on its feet. 1: it has no shell. A heavy blow from the ground, " +
            "a parry or a wave tips a shelled one over; a plunging smash only lands on its lid.")]
        [Range(0f, 1f)] public float ShellDamage = 1f;

        [Tooltip("How long it lies on its back, rocking up again included (s).")]
        [Min(0f)] public float TippedTime = 2.8f;

        [Tooltip("The last part of that: rocking back onto its feet (s).")]
        [Min(0f)] public float RightingTime = 0.5f;

        [Tooltip("Blows on its belly do this many times their damage.")]
        [Min(0f)] public float BellyDamage = 1.5f;

        public bool HasShell => ShellDamage < 1f;

        public MeleeAttack Lunge => new MeleeAttack
        {
            WindupTime = WindupTime,
            WindupLockTime = WindupLockTime,
            StrikeTime = StrikeTime,
            StepDistance = StrikeLungeDistance,
            RecoverTime = RecoverTime,
            Damage = Damage,
            PlayerKnockbackSpeed = PlayerKnockbackSpeed,
            HitboxCenter = HitboxCenter,
            HitboxSize = HitboxSize,
        };

        public MeleeAttack Attack(MeleeAttackKind kind) => kind == MeleeAttackKind.Cut ? Cut : Lunge;
    }
}
