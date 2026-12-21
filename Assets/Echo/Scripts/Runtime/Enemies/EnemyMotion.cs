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
        public EnemyMotion(string clip, float duration = 0f, float referenceSpeed = 0f, int take = 0)
        {
            Clip = clip;
            Duration = duration;
            ReferenceSpeed = referenceSpeed;
            Take = take;
        }

        public string Clip { get; }

        /// <summary>Seconds the clip should fill; 0 plays it at its own speed.</summary>
        public float Duration { get; }

        /// <summary>For moving loops: the ground speed (m/s) at which the feet keep pace at 1x; 0 for none.</summary>
        public float ReferenceSpeed { get; }

        public int Take { get; }

        /// <summary>Playback speed that fits a clip of <paramref name="clipLength"/> seconds to the motion.</summary>
        public float SpeedFor(float clipLength, float groundSpeed)
        {
            if (Duration > 0f && clipLength > 0f)
            {
                return clipLength / Duration;
            }

            if (ReferenceSpeed > 0f)
            {
                return Mathf.Clamp(groundSpeed / ReferenceSpeed, 0.6f, 2f);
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
    /// configured time, so tuning the numbers never breaks the animation.
    /// </summary>
    public static class EnemyMotions
    {
        public const string Idle = "Idle";
        public const string Move = "Move";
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

        // Ground speeds (m/s) at which each stepping loop's feet keep pace at 1x, from the strides keyed in Blender
        // (the Bulwark's include its 1.65x scale).
        public const float LungerStride = 3.3f;
        public const float SpitterStride = 3f;
        public const float BulwarkStride = 2.3f;
        public const float BulwarkChargeStride = 8.9f;

        /// <param name="attack">Which attack it is making.</param>
        /// <param name="stagger">The current stagger's length (s).</param>
        public static EnemyMotion Melee(MeleeState state, MeleeAttackKind attack, float groundSpeed, MeleeEnemyConfig config,
            HitReaction reaction, float stagger, int take)
        {
            bool cut = attack == MeleeAttackKind.Cut;
            switch (state)
            {
                case MeleeState.Windup:
                    return new EnemyMotion(cut ? CutWindup : Windup, config.Attack(attack).WindupTime);
                case MeleeState.Strike:
                    return new EnemyMotion(cut ? Cut : Strike, config.Attack(attack).StrikeTime);
                case MeleeState.Recover:
                    return new EnemyMotion(cut ? CutRecover : Recover, config.Attack(attack).RecoverTime);
                case MeleeState.Stagger:
                    return StaggerMotion(reaction, stagger, take, Parried);
                case MeleeState.Dead:
                    return new EnemyMotion(Death);
                default:
                    return Locomotion(groundSpeed, LungerStride);
            }
        }

        public static EnemyMotion Ranged(RangedState state, float groundSpeed, RangedEnemyConfig config, HitReaction reaction, int take)
        {
            switch (state)
            {
                case RangedState.Aim:
                    return new EnemyMotion(Aim, config.AimTime);
                case RangedState.Recover:
                    // Fires on entering recovery: the snap forward and the settle are one clip.
                    return new EnemyMotion(Fire, config.RecoverTime);
                case RangedState.Stagger:
                    return StaggerMotion(reaction, reaction == HitReaction.Parried ? config.ParriedStaggerDuration : config.StaggerDuration,
                        take, StaggerHeavy);
                case RangedState.Dead:
                    return new EnemyMotion(Death);
                default:
                    return Locomotion(groundSpeed, SpitterStride);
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
                    return new EnemyMotion(SweepWindup, windup);
                case BossState.Sweep:
                    return new EnemyMotion(Sweep, config.SweepActive);
                case BossState.SlamWindup:
                    return new EnemyMotion(SlamWindup, windup);
                case BossState.SlamLeap:
                    return new EnemyMotion(SlamAir, config.SlamLeapTime);
                case BossState.ChargeWindup:
                    return new EnemyMotion(ChargeWindup, windup);
                case BossState.Charge:
                    return new EnemyMotion(Charge, 0f, BulwarkChargeStride);
                case BossState.Recover:
                    string clip = lastAttack == BossState.SlamLeap ? SlamLand : lastAttack == BossState.Charge ? ChargeRecover : SweepRecover;
                    return new EnemyMotion(clip, recoverTime);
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

        static EnemyMotion Locomotion(float groundSpeed, float stride)
        {
            return groundSpeed > MovingSpeed ? new EnemyMotion(Move, 0f, stride) : new EnemyMotion(Idle);
        }
    }
}
