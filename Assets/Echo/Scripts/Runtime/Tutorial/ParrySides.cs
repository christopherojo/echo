using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// Where the parry lesson's blows come from: another side each time, so far round that whoever still looks at the last one
    /// has to turn. Never straight from behind the player as the camera sees them, where their body would hide the blade.
    /// </summary>
    public static class ParrySides
    {
        /// <summary>From the player to the attacker: right, left, and nearest to the camera.</summary>
        static readonly Vector3[] Sides =
        {
            new Vector3(0.85f, 0f, 0.5f).normalized, new Vector3(-0.85f, 0f, 0.5f).normalized, new Vector3(0.25f, 0f, -0.97f).normalized,
        };

        public static int Count => Sides.Length;

        public static Vector3 Toward(int side) => Sides[side];

        /// <summary>The next side in turn on which the partner doesn't stand.</summary>
        /// <param name="last">The side of the last blow; -1 before the first.</param>
        public static int Next(int last, Vector3 player, Vector3? partner, float distance)
        {
            for (int step = 1; step <= Sides.Length; step++)
            {
                int side = (last + step) % Sides.Length;
                if (side != last && (partner == null || IsFree(player, partner.Value, Sides[side], distance)))
                {
                    return side;
                }
            }

            return (last + 1) % Sides.Length;
        }

        static bool IsFree(Vector3 player, Vector3 partner, Vector3 toward, float distance)
        {
            Vector3 apart = partner - (player + toward * distance);
            apart.y = 0f;
            return apart.magnitude > 1.4f;
        }
    }
}
