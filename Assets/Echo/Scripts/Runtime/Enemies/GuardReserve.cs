using System.Collections.Generic;
using Echo.Session;

namespace Echo.Enemies
{
    /// <summary>
    /// What a post adds to its reserve when a fight is meant for three or four (<see cref="Difficulty"/>). They come after the fallen, one
    /// group after another, so that no more stand on the floor at a time than against two (D62).
    /// </summary>
    public static class GuardReserve
    {
        /// <param name="order">The plan for two (<see cref="GuardWavePlan.OrderForMix"/>); those who come on top are added at its end.</param>
        /// <param name="authored">How many guards the post has places for.</param>
        /// <param name="players">How many are really playing.</param>
        public static void Add(List<int> order, int authored, int players)
        {
            int planned = order.Count, more = Difficulty.More(planned, players);

            // First those the plan for two had no room for: they have places of their own.
            for (int i = 0; i < authored && more > 0; i++)
            {
                if (order.IndexOf(i) < 0)
                {
                    order.Add(i);
                    more--;
                }
            }

            for (int i = 0; i < more; i++)
            {
                order.Add(order[i % planned]);
            }
        }
    }
}
