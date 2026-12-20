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

        public HitInfo(float damage, AttackKind kind, int stepIndex, Vector3 direction, float hitStop)
        {
            Damage = damage;
            Kind = kind;
            StepIndex = stepIndex;
            Direction = direction;
            HitStop = hitStop;
        }
    }
}
