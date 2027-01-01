using UnityEngine;

namespace Echo.Combat
{
    /// <summary>What a target receives when a swing connects.</summary>
    public readonly struct HitInfo
    {
        public readonly float Damage;

        public readonly AttackKind Kind;

        /// <summary>0-based index of a light swing within its combo; -1 for other attacks.</summary>
        public readonly int StepIndex;

        /// <summary>Horizontal direction the hit pushes the target (unit vector).</summary>
        public readonly Vector3 Direction;

        /// <summary>How long the target should freeze for hit stop (s).</summary>
        public readonly float HitStop;

        /// <summary>True for the last swing of the light combo.</summary>
        public readonly bool IsFinisher;

        /// <summary>0-based player index that dealt this hit, or -1 for hazards/unattributed hits.</summary>
        public readonly int AttackerIndex;

        /// <summary>Charge level of a ground heavy (0 = tap, 1 = mid, 2 = full charged); 0 for other attacks.</summary>
        public readonly int ChargeLevel;

        /// <summary>True when this hit was delivered by a replaying planted echo.</summary>
        public readonly bool IsEcho;

        /// <summary>An echo had struck the blade for this heavy (N419).</summary>
        public readonly bool StruckByEcho;

        public HitInfo(float damage, AttackKind kind, int stepIndex, Vector3 direction, float hitStop,
            bool isFinisher = false, int attackerIndex = -1, int chargeLevel = 0, bool isEcho = false, bool struckByEcho = false)
        {
            IsFinisher = isFinisher;
            AttackerIndex = attackerIndex;
            Damage = damage;
            Kind = kind;
            StepIndex = stepIndex;
            Direction = direction;
            HitStop = hitStop;
            ChargeLevel = chargeLevel;
            IsEcho = isEcho;
            StruckByEcho = struckByEcho;
        }

        /// <summary>Heavy, plunging smash and rolling lunge: they push harder and break guards faster.</summary>
        public bool IsHeavy => Kind == AttackKind.Heavy || Kind == AttackKind.AerialHeavy || Kind == AttackKind.DashHeavy;

        /// <summary>Strong enough to stop an enemy's attack: any heavy, or finishing the light combo.</summary>
        public bool Interrupts => IsHeavy || IsFinisher;

        /// <summary>Fully charged (Lv2+) ground heavy attack.</summary>
        public bool IsChargedHeavy => Kind == AttackKind.Heavy && ChargeLevel >= 2;

        /// <summary>Light attack while airborne.</summary>
        public bool IsAerialSlash => Kind == AttackKind.Aerial;

        /// <summary>Light attack out of a roll.</summary>
        public bool IsDashSlash => Kind == AttackKind.Dash;

        /// <summary>Heavy attack out of a roll.</summary>
        public bool IsRollingLunge => Kind == AttackKind.DashHeavy;

        static readonly Color[] LightStepColors = { Color.white, new Color(1f, 0.9f, 0.4f), new Color(1f, 0.45f, 0.3f) };

        /// <summary>Colour of the damage number: one per attack kind, and per swing for the light combo.</summary>
        public Color DisplayColor
        {
            get
            {
                switch (Kind)
                {
                    case AttackKind.Heavy: return new Color(1f, 0.25f, 0.2f);
                    case AttackKind.Aerial: return new Color(0.45f, 0.85f, 1f);
                    case AttackKind.Dash: return new Color(0.55f, 1f, 0.5f);
                    case AttackKind.AerialHeavy: return new Color(1f, 0.55f, 0.15f);
                    case AttackKind.DashHeavy: return new Color(0.95f, 0.35f, 0.9f);
                    default: return LightStepColors[Mathf.Clamp(StepIndex, 0, LightStepColors.Length - 1)];
                }
            }
        }
    }
}
