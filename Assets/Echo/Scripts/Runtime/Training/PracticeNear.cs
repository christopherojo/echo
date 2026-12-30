using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>Who stands where in the training ground.</summary>
    public static class PracticeNear
    {
        /// <summary>Two storeys apart is not beside each other (m).</summary>
        const float Storey = 2.6f;

        /// <summary>Alive, and so near on the ground.</summary>
        public static bool Is(PlayerController player, Vector3 at, float within)
        {
            if (player == null || player.IsDead)
            {
                return false;
            }

            Vector3 offset = player.transform.position - at;
            return Mathf.Abs(offset.y) < Storey && offset.x * offset.x + offset.z * offset.z <= within * within;
        }

        public static bool Anybody(PlayerJoinManager party, Vector3 at, float within)
        {
            for (int i = 0; party != null && i < party.Players.Count; i++)
            {
                if (Is(party.Players[i], at, within))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The player with this index, or null.</summary>
        public static PlayerController Of(PlayerJoinManager party, int index)
        {
            for (int i = 0; party != null && i < party.Players.Count; i++)
            {
                if (party.Players[i] != null && party.Players[i].PlayerIndex == index)
                {
                    return party.Players[i];
                }
            }

            return null;
        }
    }
}
