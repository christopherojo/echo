using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Tuning for the Old Capital's final boss, the Lantern Keeper (docs/design/enemies/old-capital.md).
    /// Phase 1 fights with measured pole-and-lantern sweeps, telegraphed thrusts, and radiant slams;
    /// below <see cref="Phase2Threshold"/> he enters Phase 2 with abyssal echo afterimages and twin lantern waves.
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Bosses/Lantern Keeper Config", fileName = "LanternKeeper")]
    public sealed class LanternKeeperConfig : ScriptableObject
    {
        [Header("Health & Phases")]
        [Min(1f)] public float MaxHealth = 420f;
        [Min(0f)] public float PartnerHealth = 220f;
        [Range(0.2f, 0.85f)] public float Phase2Threshold = 0.55f;
        [Range(0.4f, 1f)] public float AloneDamage = 0.78f;
        [Min(1f)] public float OpenDamageMultiplier = 1.35f;

        [Header("Movement & Court")]
        [Min(0.5f)] public float Phase1MoveSpeed = 3.2f;
        [Min(0.5f)] public float Phase2MoveSpeed = 5.4f;
        [Min(30f)] public float TurnSpeed = 320f;
        [Min(1f)] public float PreferredRange = 3.6f;
        [Min(0.2f)] public float BodyRadius = 0.65f;
        [Min(0.2f)] public float EntranceTime = 2.6f;
        [Min(0.5f)] public float PhaseTransitionTime = 2.0f;
        [Min(0.1f)] public float Phase1AttackCooldown = 0.85f;
        [Min(0.1f)] public float Phase2AttackCooldown = 0.52f;

        [Header("Phase 1: Lantern Sweep")]
        [Min(0.1f)] public float SweepWindup = 0.72f;
        [Min(0.05f)] public float SweepContact = 0.24f;
        [Min(0.1f)] public float SweepRecover = 0.72f;
        [Min(0.5f)] public float SweepReach = 3.4f;
        [Range(30f, 360f)] public float SweepArcDegrees = 140f;
        [Min(1f)] public float SweepDamage = 18f;
        [Min(0f)] public float SweepKnockback = 7.5f;

        [Header("Phase 1: Telegraphed Staff Thrust")]
        [Min(0.1f)] public float ThrustWindup = 0.52f;
        [Min(0.05f)] public float ThrustContact = 0.16f;
        [Min(0.1f)] public float ThrustRecover = 0.62f;
        [Min(0.5f)] public float ThrustReach = 3.2f;
        [Min(0.2f)] public float ThrustHalfWidth = 0.95f;
        [Min(0f)] public float ThrustLungeSpeed = 7.2f;
        [Min(1f)] public float ThrustDamage = 14f;
        [Min(0f)] public float ThrustKnockback = 8.5f;

        [Header("Phase 1: Radiant Lantern Slam")]
        [Min(0.1f)] public float SlamWindup = 0.92f;
        [Min(0.05f)] public float SlamContact = 0.16f;
        [Min(0.1f)] public float SlamRecover = 0.95f;
        [Min(0.5f)] public float SlamReach = 2.6f;
        [Min(0.5f)] public float SlamRadius = 2.8f;
        [Min(1f)] public float SlamDamage = 22f;
        [Min(0f)] public float SlamKnockback = 10f;

        [Header("Phase 2: Twin Lantern Wave")]
        [Min(0.1f)] public float WaveWindup = 0.92f;
        [Min(0.1f)] public float WaveCastTime = 1.25f;
        [Min(0.1f)] public float WaveRecover = 0.9f;
        [Min(2f)] public float WaveSpeed = 12.5f;
        [Min(2f)] public float WaveRange = 17f;
        [Min(0.2f)] public float WaveHalfWidth = 0.95f;
        [Min(1f)] public float WaveDamage = 18f;
        [Min(0f)] public float WaveKnockback = 9f;

        [Header("Phase 2: Abyssal Echo Rush & Afterimage")]
        [Min(0.1f)] public float EchoWindup = 0.62f;
        [Min(0.05f)] public float EchoContact = 0.36f;
        [Min(0.1f)] public float EchoRecover = 0.82f;
        [Min(0.5f)] public float EchoReach = 2.9f;
        [Min(0f)] public float EchoDashSpeed = 8.5f;
        [Min(1f)] public float EchoDamage = 16f;
        [Min(0f)] public float EchoKnockback = 7.5f;
        [Min(0.15f)] public float AfterimageDelay = 0.58f;
        [Min(0.5f)] public float AfterimageRadius = 2.6f;
        [Min(1f)] public float AfterimageDamage = 13f;

        [Header("Parry & Openings")]
        [Min(0.1f)] public float ParryCueTime = 0.35f;
        [Min(0.2f)] public float ParryOpenTime = 2.2f;
        [Min(0.5f)] public float PhaseBurstRadius = 4.2f;
        [Min(0f)] public float PhaseBurstKnockback = 8f;
    }
}
