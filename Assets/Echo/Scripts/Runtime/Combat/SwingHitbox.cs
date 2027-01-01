using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Combat
{
    /// <summary>A swing's hitbox at one moment, in world space. Used by the sword and by an echo replaying it.</summary>
    public readonly struct SwingHitbox
    {
        /// <summary>Same for every moment of one swing, so each target is hit once per swing.</summary>
        public readonly int SwingId;
        public readonly Vector3 Center;
        public readonly Quaternion Rotation;
        public readonly Vector3 Size;
        public readonly HitInfo Hit;

        public SwingHitbox(int swingId, Vector3 center, Quaternion rotation, Vector3 size, in HitInfo hit)
        {
            SwingId = swingId;
            Center = center;
            Rotation = rotation;
            Size = size;
            Hit = hit;
        }

        /// <summary>Hits every target inside that is not in <paramref name="alreadyHit"/> yet. True if any was hit.</summary>
        /// <param name="hitFoe">True if any of them was a foe.</param>
        /// <param name="stoppedAttack">True if that stopped any target's attack.</param>
        public bool Apply(Collider[] buffer, HashSet<IHittable> alreadyHit, out bool hitFoe, out bool stoppedAttack)
        {
            return Apply(buffer, alreadyHit, out hitFoe, out _, out stoppedAttack, null);
        }

        /// <summary>Hits every target inside that is not in <paramref name="alreadyHit"/> yet and reports each landed foe hit.</summary>
        /// <param name="gotThrough">True if at least one foe had no shield in its way.</param>
        public bool Apply(Collider[] buffer, HashSet<IHittable> alreadyHit, out bool hitFoe, out bool gotThrough, out bool stoppedAttack,
            Action<IHittable, Vector3> onHitTarget)
        {
            int count = Physics.OverlapBoxNonAlloc(Center, Size * 0.5f, buffer, Rotation, Physics.AllLayers, QueryTriggerInteraction.Collide);
            bool landed = false;
            hitFoe = gotThrough = stoppedAttack = false;
            for (int i = 0; i < count; i++)
            {
                Collider col = buffer[i];
                var target = col.GetComponentInParent<IHittable>();
                if (target == null || !target.IsHitBy(Hit) || !alreadyHit.Add(target))
                {
                    continue;
                }

                Vector3 hitCenter = col.bounds.center;
                bool isFoe = target.IsFoe;
                gotThrough |= isFoe && !target.IsShieldedFrom(Hit);
                stoppedAttack |= target.ReceiveHit(Hit);
                hitFoe |= isFoe;
                landed = true;
                if (isFoe && onHitTarget != null)
                {
                    onHitTarget(target, hitCenter);
                }
            }

            if (hitFoe)
            {
                MoveLedger.Current.CountBlow(Hit.AttackerIndex, Hit, SwingId);
            }

            return landed;
        }
    }
}
