using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// The Bulwark mini-boss: armoured (hits don't stagger it until its poise breaks), with a sweep up close, a leaping
    /// slam and a charge that stuns it if it hits a wall.
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Boss Config", fileName = "Bulwark")]
    public sealed class BossConfig : EnemyConfig
    {
        public BossConfig()
        {
            MaxHealth = 320f;
            MoveSpeed = 2.6f;
            TurnSpeed = 200f;
            AggroRange = 40f;
            DisengageRange = 60f;
            StaggerDuration = 2f;
            KnockbackSpeed = 0f;
            RespawnDelay = 0f;
        }

        [Header("Pacing")]
        [Tooltip("After recovering it walks toward the target at least this long before its next attack, unless the target is in sweep range (s).")]
        [Min(0f)] public float AttackPause = 0.6f;

        [Tooltip("How fast it turns to its target between two attacks of a row (degrees/s).")]
        [Min(0f)] public float RowTurnSpeed = 420f;

        [Tooltip("With three or four on their feet it recovers after its last attack so many times as long: the last of them has a way to come.")]
        [Min(1f)] public float ManyOpen = 1.3f;

        [Header("Poise")]
        [Tooltip("Damage it absorbs before its guard breaks and it is stunned for Stagger Duration; half as much again for each player beyond two.")]
        [Min(1f)] public float Poise = 70f;

        [Tooltip("Multiplier on poise damage from heavy attacks.")]
        [Min(0f)] public float HeavyPoiseMultiplier = 2f;

        [Tooltip("Poise lost when a player parries its sweep (slam and charge can't be parried).")]
        [Min(0f)] public float ParryPoiseDamage = 35f;

        [Tooltip("Poise starts refilling this long after the last hit (s).")]
        [Min(0f)] public float PoiseRegenDelay = 2f;

        [Tooltip("Poise refilled per second once regenerating.")]
        [Min(0f)] public float PoiseRegenRate = 35f;

        [Header("Sweep (close)")]
        [Tooltip("Sweeps when the target is this close (m).")]
        [Min(0f)] public float SweepRange = 3.5f;
        [Min(0f)] public float SweepWindup = 0.9f;
        [Tooltip("Its maul glints gold this long before the sweep lands (s): the moment to parry. Its other attacks can't be parried and don't glint.")]
        [Min(0f)] public float ParryCueTime = 0.3f;
        [Min(0.01f)] public float SweepActive = 0.2f;
        [Min(0f)] public float SweepRecover = 0.9f;
        [Min(0f)] public float SweepDamage = 20f;
        [Min(0f)] public float SweepKnockback = 9f;
        public Vector3 SweepHitboxCenter = new Vector3(0f, 1f, 1.6f);
        public Vector3 SweepHitboxSize = new Vector3(4.6f, 1.6f, 3f);

        [Header("Slam (leap to the target)")]
        [Tooltip("Crouch before leaving the ground (s). The landing spot is marked from here.")]
        [Min(0f)] public float SlamWindup = 0.5f;
        [Tooltip("Time in the air (s).")]
        [Min(0.05f)] public float SlamLeapTime = 0.8f;
        [Min(0f)] public float SlamLeapHeight = 3f;
        [Tooltip("Longest leap (m).")]
        [Min(0f)] public float SlamMaxDistance = 10f;
        [Min(0f)] public float SlamRadius = 3.2f;
        [Min(0f)] public float SlamRecover = 1f;
        [Min(0f)] public float SlamDamage = 25f;
        [Min(0f)] public float SlamKnockback = 10f;

        [Header("Charge (far)")]
        [Tooltip("Only charges at targets at least this far away (m).")]
        [Min(0f)] public float ChargeMinDistance = 6f;
        [Tooltip("Lowers its head before charging (s). It stops aiming Charge Lock Time before the end.")]
        [Min(0f)] public float ChargeWindup = 0.8f;
        [Min(0f)] public float ChargeLockTime = 0.3f;
        [Min(0f)] public float ChargeSpeed = 14f;
        [Min(0f)] public float ChargeDistance = 14f;
        [Min(0f)] public float ChargeRecover = 0.8f;
        [Tooltip("Stunned this long after charging into a wall (s): the reward for baiting it.")]
        [Min(0f)] public float WallStunTime = 2.5f;
        [Min(0f)] public float ChargeDamage = 20f;
        [Min(0f)] public float ChargeKnockback = 12f;
        public Vector3 ChargeHitboxCenter = new Vector3(0f, 1f, 1.1f);
        public Vector3 ChargeHitboxSize = new Vector3(2.2f, 1.6f, 1.2f);

        [Header("Phase two")]
        [Tooltip("Below this fraction of health it gets faster and summons Lungers once.")]
        [Range(0f, 1f)] public float PhaseTwoHealthFraction = 0.5f;
        [Tooltip("Multiplier on every wind-up in phase two.")]
        [Range(0.1f, 1f)] public float PhaseTwoWindupMultiplier = 0.75f;
        [Tooltip("Lungers summoned when phase two starts; one more against three or four.")]
        [Min(0)] public int PhaseTwoSummons = 2;
    }
}
