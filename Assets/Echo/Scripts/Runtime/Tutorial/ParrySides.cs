using System.Collections.Generic;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// Where the parry lesson's blows come from: another side each time, so far round that whoever still looks at the last one
    /// has to turn. Never straight from behind the player as the camera sees them, where their body would hide the blade.
    /// </summary>
    public static class ParrySides
    {
        /// <summary>An attacker needs so much room to the next player (m).</summary>
        const float Room = 1.4f;

        /// <summary>From the player to the attacker: right, left, and nearest to the camera.</summary>
        static readonly Vector3[] Sides =
        {
            new Vector3(0.85f, 0f, 0.5f).normalized, new Vector3(-0.85f, 0f, 0.5f).normalized, new Vector3(0.25f, 0f, -0.97f).normalized,
        };

        public static int Count => Sides.Length;

        public static Vector3 Toward(int side) => Sides[side];

        /// <summary>The next side in turn on which none of the others stands; if they stand everywhere, the one with the most room.</summary>
        /// <param name="last">The side of the last blow; -1 before the first. Never that one again.</param>
        /// <param name="others">Everybody else who is about; null for nobody.</param>
        public static int Next(int last, Vector3 player, IReadOnlyList<Vector3> others, float distance)
        {
            int widest = (last + 1) % Sides.Length;
            float most = -1f;
            for (int step = 1; step <= Sides.Length; step++)
            {
                int side = (last + step) % Sides.Length;
                float room = side != last ? RoomAt(player + Sides[side] * distance, others) : -1f;
                if (room > Room)
                {
                    return side;
                }

                if (room > most)
                {
                    widest = side;
                    most = room;
                }
            }

            return widest;
        }

        /// <summary>How far the nearest of them is from there.</summary>
        static float RoomAt(Vector3 place, IReadOnlyList<Vector3> others)
        {
            float room = float.PositiveInfinity;
            for (int i = 0; others != null && i < others.Count; i++)
            {
                Vector3 apart = others[i] - place;
                apart.y = 0f;
                room = Mathf.Min(room, apart.magnitude);
            }

            return room;
        }
    }
}
