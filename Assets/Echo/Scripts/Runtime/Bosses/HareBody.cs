using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Hare's solid shape on the ground, engine-free: a long capsule for the body and head plus a circle under each
    /// planted paw. Players inside it are pushed to its edge, so nobody walks through the legs, and nobody can be
    /// trapped by a landing either (a wall of colliders could do that).
    /// </summary>
    public static class HareBody
    {
        /// <param name="local">The player relative to the Hare: x to its right, y ahead of it (m).</param>
        /// <param name="paws">Planted paws in the same space.</param>
        /// <returns>How far to move the player, in the same space; zero when clear.</returns>
        public static Vector2 PushOut(Vector2 local, float playerRadius, MillHareConfig config, IReadOnlyList<Vector2> paws)
        {
            Vector2 at = local;
            // Twice: leaving a paw may lead into the body, and the other way round.
            for (int pass = 0; pass < 2; pass++)
            {
                if (paws != null)
                {
                    for (int i = 0; i < paws.Count; i++)
                    {
                        at = Outside(at, paws[i], config.PawRadius + playerRadius, at.x < 0f ? Vector2.left : Vector2.right);
                    }
                }

                var spine = new Vector2(0f, Mathf.Clamp(at.y, -config.BodyBack, config.BodyFront));
                at = Outside(at, spine, config.BodyRadius + playerRadius, at.x < 0f ? Vector2.left : Vector2.right);
            }

            return at - local;
        }

        static Vector2 Outside(Vector2 point, Vector2 centre, float radius, Vector2 fallback)
        {
            Vector2 offset = point - centre;
            float distance = offset.magnitude;
            if (distance >= radius)
            {
                return point;
            }

            return centre + (distance > 0.001f ? offset / distance : fallback) * radius;
        }
    }
}
