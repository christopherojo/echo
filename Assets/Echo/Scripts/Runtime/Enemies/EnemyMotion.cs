using System;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>How hard the last hit landed, which picks the stagger animation.</summary>
    public enum HitReaction
    {
        Light,
        Heavy,
        Parried,
    }

    /// <summary>
    /// The animation an enemy should be playing: a clip, how long to stretch it over, and for loops the ground speed that
    /// plays it at normal speed. A new <see cref="Take"/> restarts the same clip (a second stagger, say).
    /// </summary>
    public readonly struct EnemyMotion : IEquatable<EnemyMotion>
    {
        public EnemyMotion(string clip, float duration = 0f, float referenceSpeed = 0f, int take = 0, float rush = 0f, StepWay way = StepWay.Ahead)
        {
            Clip = clip;
            Duration = duration;
            ReferenceSpeed = referenceSpeed;
            Take = take;
            Rush = rush;
            Way = way;
        }

        /// <summary>How far a walk may be slowed down and hurried to keep up with the ground.</summary>
        const float SlowestPace = 0.3f, FastestPace = 2.6f;

        public string Clip { get; }

        /// <summary>Seconds the clip should fill; 0 plays it at its own speed.</summary>
        public float Duration { get; }

        /// <summary>For moving loops: the ground speed (m/s) at which the feet keep pace at 1x; 0 for none.</summary>
        public float ReferenceSpeed { get; }

        public int Take { get; }

        /// <summary>
        /// Bends the clip's time over its duration without changing its length. Above 0 it starts fast and settles (a coil
        /// that is reached early and held, a strike that is out at once); below 0 it hangs, then goes.
        /// </summary>
        public float Rush { get; }

        /// <summary>For the walk: which way it goes, seen from the one walking.</summary>
        public StepWay Way { get; }

        /// <summary>
        /// Playback speed that fits a clip of <paramref name="clipLength"/> seconds to the motion,
        /// <paramref name="elapsed"/> seconds into it.
        /// </summary>
        public float SpeedFor(float clipLength, float groundSpeed, float elapsed = 0f)
        {
            if (Duration > 0f && clipLength > 0f)
            {
                float t = Mathf.Clamp01(elapsed / Duration);
                float bend = Rush == 0f ? 1f : (1f + Mathf.Abs(Rush)) * Mathf.Pow(Rush > 0f ? 1f - t : t, Mathf.Abs(Rush));
                return clipLength / Duration * bend;
            }

            if (ReferenceSpeed > 0f)
            {
                // Barely moving: it turns on the spot, or gathers itself for a run.
                float pace = groundSpeed < EnemyMotions.MovingSpeed ? 0.6f : Mathf.Clamp(groundSpeed / ReferenceSpeed, SlowestPace, FastestPace);
                return Way == StepWay.Back ? -pace : pace;
            }

            return 1f;
        }

        public bool Equals(EnemyMotion other)
        {
            return Clip == other.Clip && Mathf.Approximately(Duration, other.Duration) && Take == other.Take;
        }

        public override bool Equals(object obj) => obj is EnemyMotion other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Clip, Take);

        public override string ToString() => $"{Clip} ({Duration:0.##} s, take {Take})";
    }

    /// <summary>
    /// Picks each enemy's animation from its brain's state. Clip names match the clips exported from
    /// Art/Blender/build_hollow_echoes.py and build_spitter.py. Every attack phase plays its own clip stretched to the
    /// configured time, so tuning the numbers never breaks the animation. Wind-ups rush to their coil and hold it,
    /// strikes burst out, and recoveries hang before they gather themselves.
    /// </summary>
    public static class EnemyMotions
    {
        public const string Idle = "Idle";
        public const string Move = "Move";

        // Stepping aside with the face to the enemy, for those that have it; the others use their walk.
        public const string MoveLeft = "Move_Left";
        public const string MoveRight = "Move_Right";

        // For those that arrive in a way of their own.
        public const string Appear = "Appear";
        public const string Stagger = "Stagger";
        public const string StaggerHeavy = "Stagger_Heavy";
        public const string Parried = "Parried";
        public const string Death = "Death";

        // The Lunger.
        public const string Windup = "Windup";
        public const string Strike = "Strike";
        public const string Recover = "Recover";
        public const string CutWindup = "Cut_Windup";
        public const string Cut = "Cut";
        public const string CutRecover = "Cut_Recover";

        // The quay crab, thrown on its back.
        public const string Tip = "Tip";
        public const string Flipped = "Flipped";
        public const string Right = "Right";

        // The Ramkin run into a wall, and the Wayguard under a smash.
        public const string Dazed = "Dazed";
        public const string Catch = "Catch";

        // The Stumplash, running along under the ground.
        public const string Under = "Under";

        // The Spitter.
        public const string Aim = "Aim";
        public const string Fire = "Fire";

        // The Bulwark.
        public const string SweepWindup = "Sweep_Windup";
        public const string Sweep = "Sweep";
        public const string SweepRecover = "Sweep_Recover";
        public const string SlamWindup = "Slam_Windup";
        public const string SlamAir = "Slam_Air";
        public const string SlamLand = "Slam_Land";
        public const string ChargeWindup = "Charge_Windup";
        public const string Charge = "Charge";
        public const string ChargeRecover = "Charge_Recover";
        public const string Stunned = "Stunned";

        /// <summary>Below this ground speed (m/s) it stands rather than walks.</summary>
        public const float MovingSpeed = 0.2f;

        // Ground speeds (m/s) at which each stepping loop's feet keep pace at 1x, measured on the feet while they stand
        // (the Bulwark's include its 1.65x scale). The Spitter's own would be 0.85: it scuttles as fast as it may and still slides a little.
        public const float LungerStride = 2.26f;
        public const float SpitterStride = 1.35f;
        public const float BulwarkStride = 1.65f;
        public const float BulwarkChargeStride = 7.8f;

        // How long the crab takes to land on its shell (s).
        const float TipTime = 0.4f;

        const float WindupRush = 0.9f;
        const float StrikeRush = 0.6f;
        const float RecoverRush = -0.5f;
        const float AimRush = 0.5f;

        /// <param name="attack">Which attack it is making.</param>
        /// <param name="stagger">The current stagger's length (s).</param>
        /// <param name="windup">The current wind-up's length (s); 0: the config's.</param>
        /// <param name="way">Which way it walks, if it walks.</param>
        public static EnemyMotion Melee(MeleeState state, MeleeAttackKind attack, float groundSpeed, MeleeEnemyConfig config,
            HitReaction reaction, float stagger, int take, float windup = 0f, StepWay way = StepWay.Ahead)
        {
            bool cut = attack == MeleeAttackKind.Cut;
            bool charge = config.Charges && !cut;
            switch (state)
            {
                case MeleeState.Windup:
                    return new EnemyMotion(cut ? CutWindup : Windup, windup > 0f ? windup : config.Attack(attack).WindupTime, rush: charge ? 0f : WindupRush);
                case MeleeState.Strike:
                    return charge ? new EnemyMotion(Charge, 0f, config.ChargeStride) : new EnemyMotion(cut ? Cut : Strike, config.Attack(attack).StrikeTime, rush: config.Attack(attack).Round > 0f ? 0f : StrikeRush);
                case MeleeState.Recover:
                    return new EnemyMotion(cut ? CutRecover : Recover, config.Attack(attack).RecoverTime, rush: RecoverRush);
                case MeleeState.Stagger:
                    return StaggerMotion(reaction, stagger, take, Parried);
                case MeleeState.Catch:
                    return new EnemyMotion(Catch, config.CatchTime, 0f, take);
                case MeleeState.Under:
                    return new EnemyMotion(Under);
                case MeleeState.Dead:
                    return new EnemyMotion(Death);
                default:
                    return Locomotion(groundSpeed, config.Stride, way);
            }
        }

        /// <summary>A crab on its back: it goes over, lies there rowing, and rocks up again at the end.</summary>
        /// <param name="time">Since it was tipped (s).</param>
        /// <param name="left">Until it stands (s).</param>
        public static EnemyMotion Tipped(float time, float left, float righting, int take)
        {
            return left <= righting ? new EnemyMotion(Right, righting, 0f, take)
                : time < TipTime ? new EnemyMotion(Tip, TipTime, 0f, take)
                : new EnemyMotion(Flipped);
        }

        public static EnemyMotion Ranged(RangedState state, float groundSpeed, RangedEnemyConfig config, HitReaction reaction, int take,
            StepWay way = StepWay.Ahead)
        {
            switch (state)
            {
                case RangedState.Aim:
                    return new EnemyMotion(Aim, config.AimTime, rush: AimRush);
                case RangedState.Recover:
                    // Fires on entering recovery: the snap forward and the settle are one clip.
                    return new EnemyMotion(Fire, config.RecoverTime);
                case RangedState.Stagger:
                    return StaggerMotion(reaction, reaction == HitReaction.Parried ? config.ParriedStaggerDuration : config.StaggerDuration,
                        take, StaggerHeavy);
                case RangedState.Dead:
                    return new EnemyMotion(Death);
                default:
                    return Locomotion(groundSpeed, config.Stride, way);
            }
        }

        /// <param name="lastAttack">The attack state it was in most recently (Sweep, SlamLeap or Charge), which picks the recovery.</param>
        /// <param name="windup">The current wind-up's length (shorter in phase two).</param>
        /// <param name="recoverTime">The current recovery's or stun's length.</param>
        public static EnemyMotion Boss(BossState state, BossState lastAttack, float groundSpeed, float windup, float recoverTime, BossConfig config)
        {
            switch (state)
            {
                case BossState.SweepWindup:
                    return new EnemyMotion(SweepWindup, windup, rush: WindupRush);
                case BossState.Sweep:
                    return new EnemyMotion(Sweep, config.SweepActive, rush: StrikeRush);
                case BossState.SlamWindup:
                    return new EnemyMotion(SlamWindup, windup, rush: WindupRush);
                case BossState.SlamLeap:
                    return new EnemyMotion(SlamAir, config.SlamLeapTime);
                case BossState.ChargeWindup:
                    return new EnemyMotion(ChargeWindup, windup, rush: WindupRush);
                case BossState.Charge:
                    return new EnemyMotion(Charge, 0f, BulwarkChargeStride);
                case BossState.Recover:
                    string clip = lastAttack == BossState.SlamLeap ? SlamLand : lastAttack == BossState.Charge ? ChargeRecover : SweepRecover;
                    return new EnemyMotion(clip, recoverTime, rush: lastAttack == BossState.SlamLeap ? 0f : RecoverRush);
                case BossState.Stunned:
                    // Drops to a knee at its own pace and holds it.
                    return new EnemyMotion(Stunned);
                case BossState.Dead:
                    return new EnemyMotion(Death);
                default:
                    return Locomotion(groundSpeed, BulwarkStride);
            }
        }

        static EnemyMotion StaggerMotion(HitReaction reaction, float duration, int take, string parriedClip)
        {
            switch (reaction)
            {
                case HitReaction.Parried:
                    return new EnemyMotion(parriedClip, duration, 0f, take);
                case HitReaction.Heavy:
                    return new EnemyMotion(StaggerHeavy, duration, 0f, take);
                default:
                    return new EnemyMotion(Stagger, duration, 0f, take);
            }
        }

        internal static EnemyMotion Locomotion(float groundSpeed, float stride, StepWay way = StepWay.Ahead)
        {
            return groundSpeed > MovingSpeed ? new EnemyMotion(Move, 0f, stride, way: way) : new EnemyMotion(Idle);
        }
    }
}
