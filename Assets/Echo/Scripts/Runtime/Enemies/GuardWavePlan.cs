using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// Pure-C# 2P encounter pacing rules (Issue 5 / D62 / D53): caps simultaneous active enemies so two players have room
    /// to move, builds mixed-archetype opening waves instead of homogeneous clumps, and staggers remaining reinforcements
    /// as enemies fall. Solo encounters remain unchanged.
    /// </summary>
    public static class GuardWavePlan
    {
        public const int DefaultMaxActiveTogether = 4;
        public const int DefaultMaxExtrasTogether = 4;
        public const int HardActiveCeilingTogether = 5;

        /// <summary>How many more may stand at once against three or four who really play: one, and none where five already stand, or the fight is a crowd (D62).</summary>
        /// <param name="most">So many stand at once against two.</param>
        public static int RoomForMany(int players, int most) => players > 2 && most < HardActiveCeilingTogether ? 1 : 0;

        /// <summary>So many have to fall before the next come: two, or one while the fight is denser (<see cref="Session.Difficulty.Pressure"/>).</summary>
        public static int FallenFirst(int pressure) => pressure > 0 ? 1 : 2;

        /// <summary>With more of another group than this still fighting two players, the next group waits.</summary>
        public const int MostLeftOver = 1;

        /// <summary>May a group join while so many of other groups still fight the party? Two groups at once are a crowd (D62).</summary>
        public static bool MayJoin(int othersFighting, bool together) => !together || othersFighting <= MostLeftOver;

        /// <summary>Those of other groups take up places in the same fight: so many fewer come after the fallen.</summary>
        public static int RoomLeft(int reinforcements, int alive, int othersFighting, int activeCap, bool together) =>
            !together || othersFighting <= 0 ? reinforcements : Math.Clamp(activeCap - alive - othersFighting, 0, Math.Max(0, reinforcements));

        /// <summary>How many total guards a post will field across all waves.</summary>
        public static int TotalCount(int soloCount, int authoredExtras, bool together, int maxExtrasTogether = DefaultMaxExtrasTogether)
        {
            int solo = Math.Max(0, soloCount);
            if (!together)
            {
                return solo;
            }

            int extras = Math.Max(0, authoredExtras);
            int cappedExtras = maxExtrasTogether > 0 ? Math.Min(extras, maxExtrasTogether) : extras;
            return solo + cappedExtras;
        }

        /// <summary>Maximum guards allowed on the field at once for this post.</summary>
        public static int ActiveCap(int soloCount, int totalCount, bool together, int maxActiveTogether = DefaultMaxActiveTogether)
        {
            int total = Math.Max(0, totalCount);
            if (!together)
            {
                return Math.Min(Math.Max(0, soloCount), total);
            }

            int baseCap = Math.Max(1, maxActiveTogether);
            int cap = Math.Max(baseCap, Math.Min(Math.Max(0, soloCount), HardActiveCeilingTogether));
            return Math.Min(total, cap);
        }

        /// <summary>
        /// Orders guard indices for spawning. Solo keeps original order. In 2P, selects an archetype-diverse opening wave
        /// first (prioritising distinct kinds across solo + 2P extras) and queues remaining guards as staggered reinforcements.
        /// </summary>
        public static int[] OrderForMix(IReadOnlyList<string> kinds, int soloCount, int authoredExtras, bool together,
            int maxActiveTogether = DefaultMaxActiveTogether, int maxExtrasTogether = DefaultMaxExtrasTogether)
        {
            if (kinds == null || kinds.Count == 0)
            {
                return Array.Empty<int>();
            }

            int solo = Math.Clamp(soloCount, 0, kinds.Count);
            if (!together)
            {
                var soloOrder = new int[solo];
                for (int i = 0; i < solo; i++)
                {
                    soloOrder[i] = i;
                }

                return soloOrder;
            }

            int availExtras = Math.Min(Math.Max(0, authoredExtras), Math.Max(0, kinds.Count - solo));
            int extrasToUse = maxExtrasTogether > 0 ? Math.Min(availExtras, maxExtrasTogether) : availExtras;

            // Choose which extras to keep by round-robin across distinct kinds so trimming preserves enemy variety.
            List<int> pool = new List<int>(solo + extrasToUse);
            for (int i = 0; i < solo; i++)
            {
                pool.Add(i);
            }

            if (extrasToUse > 0)
            {
                var extraCandidates = new List<int>(availExtras);
                for (int i = solo; i < solo + availExtras; i++)
                {
                    extraCandidates.Add(i);
                }

                List<int> pickedExtras = PickDiverse(kinds, extraCandidates, extrasToUse);
                pool.AddRange(pickedExtras);
            }

            int cap = ActiveCap(solo, pool.Count, together: true, maxActiveTogether);
            if (pool.Count <= cap)
            {
                return pool.ToArray();
            }

            // Pick a mixed-archetype opening wave up to cap, keeping remaining guards in reserve order.
            List<int> opening = PickDiverse(kinds, pool, cap);
            var inOpening = new HashSet<int>(opening);
            var result = new List<int>(pool.Count);
            result.AddRange(opening);
            for (int i = 0; i < pool.Count; i++)
            {
                if (!inOpening.Contains(pool[i]))
                {
                    result.Add(pool[i]);
                }
            }

            return result.ToArray();
        }

        /// <summary>
        /// The fight is meant for more or fewer than when it began: those who have come stay in the order, and behind them come those of
        /// the new plan who haven't been here yet.
        /// </summary>
        /// <param name="come">So many of the order have come already, fallen or not.</param>
        /// <param name="plan">The whole order as it would be now.</param>
        public static void GoOnWith(List<int> order, int come, IReadOnlyList<int> plan)
        {
            var left = new List<int>(plan);
            for (int i = 0; i < come; i++)
            {
                left.Remove(order[i]);
            }

            order.RemoveRange(come, order.Count - come);
            order.AddRange(left);
        }

        /// <summary>
        /// How many reserve guards should rise out of shards now. Waits until at least two guards have fallen (or the
        /// field is empty) so reinforcements arrive as clean waves instead of one-by-one trickles.
        /// </summary>
        public static int ReinforcementsToSpawn(int aliveCount, int remainingReserve, int activeCap, int fallenFirst = 2)
        {
            if (remainingReserve <= 0 || activeCap <= 0 || aliveCount >= activeCap)
            {
                return 0;
            }

            int trigger = Math.Max(1, activeCap - fallenFirst);
            if (aliveCount > trigger && aliveCount > 0)
            {
                return 0;
            }

            int room = activeCap - Math.Max(0, aliveCount);
            return Math.Min(remainingReserve, Math.Max(1, room));
        }

        static List<int> PickDiverse(IReadOnlyList<string> kinds, List<int> candidates, int count)
        {
            var result = new List<int>(count);
            var used = new bool[candidates.Count];
            var seenInRound = new HashSet<string>(StringComparer.Ordinal);

            while (result.Count < count)
            {
                seenInRound.Clear();
                bool pickedAny = false;
                for (int i = 0; i < candidates.Count && result.Count < count; i++)
                {
                    if (used[i])
                    {
                        continue;
                    }

                    string kind = kinds[candidates[i]] ?? "";
                    if (seenInRound.Add(kind))
                    {
                        used[i] = true;
                        result.Add(candidates[i]);
                        pickedAny = true;
                    }
                }

                if (!pickedAny)
                {
                    break;
                }
            }

            return result;
        }
    }
}
