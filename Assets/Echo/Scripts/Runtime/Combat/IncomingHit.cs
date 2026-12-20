using System;
using UnityEngine;

namespace Echo.Combat
{
    /// <summary>What a player receives when an enemy attack connects.</summary>
    public readonly struct IncomingHit
    {
        public readonly float Damage;

        /// <summary>Horizontal direction the hit pushes the player (unit vector).</summary>
        public readonly Vector3 Direction;

        /// <summary>Initial knockback speed (m/s), applied only if the hit staggers.</summary>
        public readonly float KnockbackSpeed;

        /// <summary>Whether a parry can negate it.</summary>
        public readonly bool Parryable;

        /// <summary>Called on the attacker when the hit is parried (null: nothing reacts, e.g. a projectile).</summary>
        public readonly Action Parried;

        public IncomingHit(float damage, Vector3 direction, float knockbackSpeed, bool parryable = false, Action parried = null)
        {
            Damage = damage;
            Direction = direction;
            KnockbackSpeed = knockbackSpeed;
            Parryable = parryable;
            Parried = parried;
        }
    }
}
