using System.Collections.Generic;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// Engine-independent rules for when a <see cref="GuardPost"/> group arrives and how an ambush avoids spawning right
    /// on top of a player.
    /// </summary>
    public static class GuardArrival
    {
        /// <summary>Distance (m) at which a waiting guard group visibly arrives ahead of the party.</summary>
        public const float DefaultArriveRange = 15.5f;

        /// <summary>Maximum elevation gap (m) between player and guard before an adjacent terrace post triggers.</summary>
        public const float MaxVerticalArriveDelta = 6.5f;

        /// <summary>Minimum horizontal clearance (m) from any living player for an on-call ambush spot.</summary>
        public const float MinAmbushClearance = 4.5f;

        /// <summary>True when any living player is within <paramref name="arriveRange"/> of any guard's place.</summary>
        public static bool ShouldArrive(IReadOnlyList<Vector3> livingPlayers, IReadOnlyList<Vector3> places, float arriveRange)
        {
            return ShouldArrive(livingPlayers, places, arriveRange, MaxVerticalArriveDelta);
        }

        /// <summary>
        /// True when any living player is within <paramref name="arriveRange"/> and within
        /// <paramref name="maxVerticalDelta"/> vertically (if &gt; 0) of any guard's place.
        /// </summary>
        public static bool ShouldArrive(
            IReadOnlyList<Vector3> livingPlayers,
            IReadOnlyList<Vector3> places,
            float arriveRange,
            float maxVerticalDelta)
        {
            if (livingPlayers == null || places == null || livingPlayers.Count == 0 || places.Count == 0)
            {
                return false;
            }

            float limitSq = arriveRange * arriveRange;
            for (int p = 0; p < livingPlayers.Count; p++)
            {
                Vector3 player = livingPlayers[p];
                for (int i = 0; i < places.Count; i++)
                {
                    Vector3 delta = player - places[i];
                    if (maxVerticalDelta > 0f && Mathf.Abs(delta.y) > maxVerticalDelta)
                    {
                        continue;
                    }

                    if (delta.sqrMagnitude <= limitSq)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// If a living player is standing right on <paramref name="authored"/>, shifts the arrival point horizontally
        /// away from the nearest player to at least <paramref name="minClearance"/> so nobody materializes on top of them.
        /// </summary>
        public static Vector3 PickSafeSpot(Vector3 authored, Vector3 groupCenter, IReadOnlyList<Vector3> livingPlayers, float minClearance)
        {
            if (livingPlayers == null || livingPlayers.Count == 0 || minClearance <= 0f)
            {
                return authored;
            }

            float minSq = minClearance * minClearance;
            Vector3 nearest = default;
            float bestSq = float.MaxValue;
            for (int i = 0; i < livingPlayers.Count; i++)
            {
                Vector3 delta = authored - livingPlayers[i];
                delta.y = 0f;
                float sq = delta.sqrMagnitude;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    nearest = livingPlayers[i];
                }
            }

            if (bestSq >= minSq)
            {
                return authored;
            }

            Vector3 away = authored - nearest;
            away.y = 0f;
            if (away.sqrMagnitude < 1e-4f)
            {
                away = groupCenter - nearest;
                away.y = 0f;
            }

            if (away.sqrMagnitude < 1e-4f)
            {
                away = Vector3.forward;
            }

            Vector3 shifted = nearest + away.normalized * minClearance;
            shifted.y = authored.y;
            return shifted;
        }
    }
}
