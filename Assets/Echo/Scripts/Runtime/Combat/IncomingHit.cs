using UnityEngine;

namespace Echo.Combat
{
    /// <summary>What a player receives when an enemy attack connects.</summary>
    public readonly struct IncomingHit
    {
        public readonly float Damage;

        /// <summary>Horizontal direction the hit pushes the player (unit vector).</summary>
        public readonly Vector3 Direction;

        /// <summary>Initial knockback speed (m/s).</summary>
        public readonly float KnockbackSpeed;

        public IncomingHit(float damage, Vector3 direction, float knockbackSpeed)
        {
            Damage = damage;
            Direction = direction;
            KnockbackSpeed = knockbackSpeed;
        }
    }
}
