using Echo.Enemies;
using UnityEngine;

namespace Echo.Combat
{
    /// <summary>Snapshot of an enemy's state and orientation at the instant a hit lands, for pure-C# matchup evaluation.</summary>
    public readonly struct HitMatchupContext
    {
        public readonly Vector2 Facing;
        public readonly Vector2 BlowDirection;
        public readonly bool IsOpen;
        public readonly bool IsFlanked;
        public readonly bool IsRetreatingOrRecovering;
        public readonly bool IsWindupOrAiming;
        public readonly bool IsLurkingUnroused;
        public readonly bool HasFrontGuard;
        public readonly bool IsEchoCrossfire;

        public HitMatchupContext(
            Vector2 facing,
            Vector2 blowDirection,
            bool isOpen = false,
            bool isFlanked = false,
            bool isRetreatingOrRecovering = false,
            bool isWindupOrAiming = false,
            bool isLurkingUnroused = false,
            bool hasFrontGuard = false,
            bool isEchoCrossfire = false)
        {
            Facing = facing;
            BlowDirection = blowDirection;
            IsOpen = isOpen;
            IsFlanked = isFlanked;
            IsRetreatingOrRecovering = isRetreatingOrRecovering;
            IsWindupOrAiming = isWindupOrAiming;
            IsLurkingUnroused = isLurkingUnroused;
            HasFrontGuard = hasFrontGuard;
            IsEchoCrossfire = isEchoCrossfire;
        }
    }

    /// <summary>Outcome of evaluating a player or echo attack against an enemy's move matchup tuning (D26 + D48).</summary>
    public readonly struct HitMatchupResult
    {
        public readonly float DamageMultiplier;
        public readonly bool ForcesInterrupt;
        public readonly bool BreaksShell;
        public readonly bool PiercesFrontGuard;
        public readonly bool LongStagger;
        public readonly bool TriggeredEchoBreak;
        public readonly string CueLabel;

        public HitMatchupResult(
            float damageMultiplier,
            bool forcesInterrupt,
            bool breaksShell,
            bool piercesFrontGuard,
            bool longStagger,
            bool triggeredEchoBreak,
            string cueLabel)
        {
            DamageMultiplier = damageMultiplier;
            ForcesInterrupt = forcesInterrupt;
            BreaksShell = breaksShell;
            PiercesFrontGuard = piercesFrontGuard;
            LongStagger = longStagger;
            TriggeredEchoBreak = triggeredEchoBreak;
            CueLabel = cueLabel;
        }
    }

    /// <summary>
    /// Engine-independent evaluator for per-move enemy matchups (D26) while strictly enforcing D48 anti-plunge rules.
    /// </summary>
    public static class HitMatchup
    {
        /// <summary>Half-angle of an enemy's frontal cone (degrees); blows outside this come from the flank or rear.</summary>
        public const float DefaultFrontHalfAngle = 65f;

        /// <summary>True when <paramref name="blow"/> strikes from outside the enemy's frontal cone.</summary>
        public static bool IsFlankHit(Vector2 facing, Vector2 blow, float frontHalfAngle = DefaultFrontHalfAngle)
        {
            return facing.sqrMagnitude > 1e-6f && blow.sqrMagnitude > 1e-6f
                && Vector2.Angle(facing, -blow) > frontHalfAngle;
        }

        public static HitMatchupResult Evaluate(in HitInfo hit, EnemyConfig config, in HitMatchupContext ctx)
        {
            if (config == null)
            {
                return new HitMatchupResult(1f, false, false, false, false, false, null);
            }

            float multiplier = 1f;
            bool forcesInterrupt = false;
            bool breaksShell = false;
            bool piercesFrontGuard = false;
            bool longStagger = false;
            bool triggeredEchoBreak = false;
            string cue = null;

            bool flanked = ctx.IsFlanked || IsFlankHit(ctx.Facing, ctx.BlowDirection);

            // 1. Aerial Slash (AttackKind.Aerial)
            if (hit.IsAerialSlash)
            {
                if (config.AerialBonusDamage > 1f)
                {
                    multiplier *= config.AerialBonusDamage;
                    cue = "AIR CUT!";
                }

                if (config.AerialKnocksDown)
                {
                    forcesInterrupt = true;
                    longStagger = true;
                    piercesFrontGuard = true;
                    cue ??= "AIR CUT!";
                }
            }

            // 2. Dash Slash (AttackKind.Dash)
            if (hit.IsDashSlash)
            {
                bool dashOpening = flanked || ctx.IsRetreatingOrRecovering || ctx.IsWindupOrAiming;
                if (dashOpening && config.FlankDashBonus > 1f)
                {
                    multiplier *= config.FlankDashBonus;
                    cue = "FLANK!";
                }

                if (config.DashInterruptsTelegraph && (flanked || ctx.IsWindupOrAiming))
                {
                    forcesInterrupt = true;
                    cue ??= "FLANK!";
                }
            }

            // 3. Rolling Lunge (AttackKind.DashHeavy)
            if (hit.IsRollingLunge)
            {
                bool lungeOpening = ctx.IsWindupOrAiming || ctx.IsRetreatingOrRecovering || ctx.HasFrontGuard;
                if (lungeOpening && config.LungePierceBonus > 1f)
                {
                    multiplier *= config.LungePierceBonus;
                    cue = "PIERCE!";
                }

                if (config.LungeBreaksGuard)
                {
                    piercesFrontGuard = true;
                    forcesInterrupt = true;
                    longStagger = true;
                    cue ??= "PIERCE!";
                }
            }

            // 4. Lv2 Charged Heavy (AttackKind.Heavy with ChargeLevel >= 2)
            if (hit.IsChargedHeavy)
            {
                if (config.ChargedArmorBreak)
                {
                    breaksShell = true;
                    forcesInterrupt = true;
                    cue = "CRUSH!";
                }

                if (config.ChargedBonusDamage > 1f)
                {
                    multiplier *= config.ChargedBonusDamage;
                    cue ??= "CRUSH!";
                }
            }

            // 5. Open-Only Plunging Smash (AttackKind.AerialHeavy) — strictly D48-safe.
            if (hit.Kind == AttackKind.AerialHeavy)
            {
                piercesFrontGuard = false;
                if ((ctx.IsOpen || ctx.IsLurkingUnroused) && config.OpenSmashBonus > 1f)
                {
                    multiplier *= config.OpenSmashBonus;
                    cue = "SMASH!";
                }
            }

            // 6. Planted Echo Crossfire (Player + Echo hits within EchoCrossfireWindow in either order).
            if (ctx.IsEchoCrossfire && config.EchoCrossfireWindow > 0f && config.EchoCrossfireMultiplier > 1f)
            {
                multiplier *= config.EchoCrossfireMultiplier;
                forcesInterrupt = true;
                longStagger = true;
                triggeredEchoBreak = true;
                cue = "ECHO BREAK!";
            }

            return new HitMatchupResult(
                multiplier,
                forcesInterrupt,
                breaksShell,
                piercesFrontGuard,
                longStagger,
                triggeredEchoBreak,
                cue);
        }
    }
}
