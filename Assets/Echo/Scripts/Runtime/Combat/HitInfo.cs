using UnityEngine;

namespace Echo.Combat
{
    /// <summary>What a target receives when a swing connects.</summary>
    public readonly struct HitInfo
    {
        public readonly float Damage;

        /// <summary>0-based index of the swing within its combo.</summary>
        public readonly int StepIndex;

        /// <summary>Horizontal direction the hit pushes the target (unit vector).</summary>
        public readonly Vector3 Direction;

        /// <summary>How long the target should freeze for hit stop (s).</summary>
        public readonly float HitStop;

        public HitInfo(float damage, int stepIndex, Vector3 direction, float hitStop)
        {
            Damage = damage;
            StepIndex = stepIndex;
            Direction = direction;
            HitStop = hitStop;
        }
    }
}
