using UnityEngine;

namespace Echo.Echoes
{
    /// <summary>How far an echo should slide from its recorded path so a swing reaches a nearby enemy.</summary>
    public static class EchoAim
    {
        /// <summary>The place on a body to strike at: the side that is nearest, a little way in. Its height is that of the body where the hitbox would pass over or under it.</summary>
        public static Vector3 PlaceOn(Bounds body, Vector3 hitboxCenter, Vector3 hitboxSize)
        {
            Vector3 place = Vector3.MoveTowards(body.ClosestPoint(hitboxCenter), body.center, 0.5f);
            float half = hitboxSize.y * 0.5f - 0.2f;
            place.y = Mathf.Clamp(hitboxCenter.y, body.min.y - half, body.max.y + half);
            return place;
        }

        /// <summary>
        /// Horizontal slide that brings the hitbox onto the target, at most <paramref name="maxSlide"/>. Zero when the
        /// target is already well inside, or too far away to reach.
        /// </summary>
        public static Vector3 Slide(Vector3 hitboxCenter, Vector3 hitboxSize, Vector3 target, float maxSlide)
        {
            Vector3 toTarget = target - hitboxCenter;
            toTarget.y = 0f;
            float reach = Mathf.Min(hitboxSize.x, hitboxSize.z) * 0.25f;
            float needed = toTarget.magnitude - reach;
            // The outer part of the hitbox still connects a little past the longest slide.
            if (needed <= 0f || needed > maxSlide + reach)
            {
                return Vector3.zero;
            }

            return toTarget.normalized * Mathf.Min(needed, maxSlide);
        }
    }
}
