using System;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// Feet that know where the ground ends: on the way to its prey an enemy walks along an edge or stops at it, and never
    /// goes over on its own. What pushes it still can. Engine-free: the caller says where there is ground.
    /// </summary>
    public static class EdgeSense
    {
        /// <summary>Ways round, from the straightest: degrees off the way it wants to go.</summary>
        static readonly float[] Turns = { 30f, -30f, 60f, -60f, 85f, -85f };

        /// <summary>The velocity it may take instead of <paramref name="wanted"/>; zero if every way ahead goes over.</summary>
        /// <param name="look">How far ahead its feet feel (m).</param>
        /// <param name="ground">Is there ground at this offset (x, z) from where it stands?</param>
        /// <param name="committed">In the middle of a blow it can't turn: it stops short.</param>
        public static Vector2 Keep(Vector2 wanted, float look, Func<Vector2, bool> ground, bool committed = false)
        {
            float speed = wanted.magnitude;
            if (speed < 0.05f)
            {
                return wanted;
            }

            Vector2 way = wanted / speed;
            if (ground(way * look))
            {
                return wanted;
            }

            // Already over nothing, mid-hop or on a sliver: any way back is better than standing still.
            if (committed)
            {
                return Vector2.zero;
            }

            foreach (float turn in Turns)
            {
                Vector2 round = Turn(way, turn);
                if (ground(round * look))
                {
                    return round * (speed * Mathf.Cos(turn * Mathf.Deg2Rad * 0.6f));
                }
            }

            return Vector2.zero;
        }

        static Vector2 Turn(Vector2 way, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float sin = Mathf.Sin(radians), cos = Mathf.Cos(radians);
            return new Vector2(way.x * cos - way.y * sin, way.x * sin + way.y * cos);
        }
    }
}
