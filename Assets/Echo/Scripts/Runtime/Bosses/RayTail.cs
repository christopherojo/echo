using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The line of the Ray's tail as <see cref="RayBody"/> draws it, engine-free: from its root at the rear of the body over six links to its
    /// fins, each turned a little farther than the one before. Whoever it hurts is measured by this line, so that what is seen is what strikes
    /// (N406). Places are as the Ray sees them: to its right, ahead.
    /// </summary>
    public static class RayTail
    {
        public const int Links = 6;

        /// <summary>How far behind the middle of its body the tail begins (m).</summary>
        public const float Root = 3.5f;

        // From Art/Blender/Claude/MirrorRay/build.py: every link, and the fins on the last one (m).
        const float Link = 0.98f, Fins = 0.45f;

        /// <summary>From its root to the end of its fins, stretched out (m).</summary>
        public const float Length = Links * Link + Fins;

        /// <summary>How far a link is turned from straight behind, as a share of the tail's angle.</summary>
        public static float Bend(int link) => Mathf.Lerp(0.45f, 1.15f, (link + 1f) / Links);

        /// <summary>A place on it.</summary>
        /// <param name="angle">Of the tail, to its right (degrees).</param>
        /// <param name="share">0 its root, 1 the end of its fins.</param>
        public static Vector2 At(float angle, float share)
        {
            float left = Mathf.Clamp01(share) * Length;
            var at = new Vector2(0f, -Root);
            for (int link = 0; link < Links && left > 0f; link++)
            {
                at += Way(angle, link) * Mathf.Min(left, Long(link));
                left -= Long(link);
            }

            return at;
        }

        /// <summary>The way its last link points.</summary>
        public static Vector2 Out(float angle) => Way(angle, Links - 1);

        /// <summary>How far a place is from its line (m).</summary>
        public static float Away(Vector2 place, float angle)
        {
            var from = new Vector2(0f, -Root);
            float nearest = float.MaxValue;
            for (int link = 0; link < Links; link++)
            {
                Vector2 way = Way(angle, link);
                float along = Mathf.Clamp(Vector2.Dot(place - from, way), 0f, Long(link));
                nearest = Mathf.Min(nearest, (place - from - way * along).magnitude);
                from += way * Long(link);
            }

            return nearest;
        }

        static float Long(int link) => link == Links - 1 ? Link + Fins : Link;

        static Vector2 Way(float angle, int link)
        {
            float turned = angle * Bend(link) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(turned), -Mathf.Cos(turned));
        }
    }
}
