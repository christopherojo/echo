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

        /// <summary>Initial knockback speed (m/s), applied only if the hit staggers, throws or drags.</summary>
        public readonly float KnockbackSpeed;

        /// <summary>Whether a parry can negate it.</summary>
        public readonly bool Parryable;

        /// <summary>Called on the attacker when the hit is parried (null: nothing reacts, e.g. a laser).</summary>
        public readonly Action Parried;

        /// <summary>A heavy body blow (D41): it throws the player off their feet whatever they were doing.</summary>
        public readonly bool Throws;

        /// <summary>A hook: it moves the player along whatever they were doing, though they stay on their feet.</summary>
        public readonly bool Drags;

        /// <summary>Where the blow comes from, for one that doesn't push straight away from there, such as a sweep. A parry has to face it.</summary>
        public readonly Vector3? From;

        public IncomingHit(float damage, Vector3 direction, float knockbackSpeed, bool parryable = false, Action parried = null, bool throws = false, bool drags = false, Vector3? from = null)
        {
            Damage = damage;
            Direction = direction;
            KnockbackSpeed = knockbackSpeed;
            Parryable = parryable;
            Parried = parried;
            Throws = throws;
            Drags = drags;
            From = from;
        }
    }
}
