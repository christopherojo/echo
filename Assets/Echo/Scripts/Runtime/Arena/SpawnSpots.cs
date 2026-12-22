using System.Collections.Generic;
using UnityEngine;

namespace Echo.Arena
{
    /// <summary>Picks where the next enemy of a wave appears, so nobody is ambushed by one arriving beside them.</summary>
    public static class SpawnSpots
    {
        /// <summary>
        /// The next spot in order (from <paramref name="next"/>) with no living player within
        /// <paramref name="clearance"/>; when every spot is that close, the one farthest from its nearest player.
        /// </summary>
        public static int Choose(IReadOnlyList<Vector3> spots, IReadOnlyList<Vector3> players, int next, float clearance)
        {
            int farthest = 0;
            float best = -1f;
            for (int i = 0; i < spots.Count; i++)
            {
                int index = (next + i) % spots.Count;
                float nearest = float.PositiveInfinity;
                for (int p = 0; p < players.Count; p++)
                {
                    Vector3 offset = players[p] - spots[index];
                    offset.y = 0f;
                    nearest = Mathf.Min(nearest, offset.magnitude);
                }

                if (nearest >= clearance)
                {
                    return index;
                }

                if (nearest > best)
                {
                    best = nearest;
                    farthest = index;
                }
            }

            return farthest;
        }
    }
}
