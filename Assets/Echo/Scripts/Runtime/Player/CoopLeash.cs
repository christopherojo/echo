using System.Collections.Generic;
using UnityEngine;

namespace Echo.Player
{
    /// <summary>
    /// Optionally limits how far apart co-op players can move (see <see cref="Echo.Session.SeparationLimit"/>).
    /// Only movement that increases the separation is affected; moving back together is always allowed.
    /// </summary>
    public static class CoopLeash
    {
        /// <summary>Extra leeway (m) while airborne so a jump started near the limit finishes its arc cleanly.</summary>
        public const float AirborneAllowance = 3f;

        /// <summary>Hard limit: outward movement stops dead at <paramref name="maxDistance"/>.</summary>
        public static Vector3 Constrain(Vector3 position, Vector3 delta, IReadOnlyList<Vector3> others, float maxDistance)
        {
            return Constrain(position, delta, others, maxDistance, maxDistance, grounded: true);
        }

        /// <summary>
        /// Soft limit: outward movement is unaffected up to <paramref name="softStart"/>, then slows progressively and
        /// stops completely at <paramref name="hardStop"/>. Equal values behave as a hard limit. While airborne, jumps
        /// inside <paramref name="hardStop"/> are never stalled mid-air so nobody is dropped short of a ledge.
        /// </summary>
        public static Vector3 Constrain(Vector3 position, Vector3 delta, IReadOnlyList<Vector3> others,
            float softStart, float hardStop, bool grounded = true)
        {
            if (others == null)
            {
                return delta;
            }

            hardStop = Mathf.Max(softStart, hardStop);
            float effectiveStart = grounded ? softStart : hardStop;
            float effectiveStop = grounded ? hardStop : hardStop + AirborneAllowance;
            for (int i = 0; i < others.Count; i++)
            {
                Vector3 other = others[i];
                Vector3 next = position + delta;
                var offset = new Vector2(next.x - other.x, next.z - other.z);
                float distance = offset.magnitude;
                if (distance <= effectiveStart)
                {
                    continue;
                }

                Vector2 outwardDirection = offset / distance;
                var horizontal = new Vector2(delta.x, delta.z);
                float outward = Vector2.Dot(horizontal, outwardDirection);
                if (outward <= 0f)
                {
                    continue;
                }

                // 0 at effectiveStart (no resistance) .. 1 at effectiveStop and beyond (no outward movement).
                float resistance = effectiveStop > effectiveStart ? Mathf.InverseLerp(effectiveStart, effectiveStop, distance) : 1f;
                horizontal -= outwardDirection * (outward * resistance);
                delta.x = horizontal.x;
                delta.z = horizontal.y;
            }

            return delta;
        }
    }
}
