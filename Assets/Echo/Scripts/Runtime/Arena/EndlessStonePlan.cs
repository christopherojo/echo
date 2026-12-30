using System;
using System.Collections.Generic;
using System.Linq;

namespace Echo.Arena
{
    /// <summary>
    /// How high the eight stones of the arena stand in each wave. Their places on the ground never change: 0 the middle, 1 and 2 north
    /// west and north east of it, 3 and 4 west and east, 5 north, 6 and 7 south west and south east. Between any two there is room to walk.
    /// </summary>
    public static class EndlessStonePlan
    {
        public const int Stones = 8;

        /// <summary>One jump gets up here from the ground (m); from 3 on to 6 and from 4 on to 7 one can leap over.</summary>
        public const float OneJump = 1.35f;

        /// <summary>None stands higher than this (m): they reach 3.2 m down.</summary>
        public const float Highest = 3f;

        static readonly float[] AllDown = new float[Stones];

        static readonly float[][] All =
        {
            // Steps: up from the south on either side.
            new[] { 0f, 0f, 0f, 1.8f, 1.8f, 0f, 1.2f, 1.2f },
            // A wall across the south.
            new[] { 0f, 0f, 0f, 1.35f, 1.35f, 0f, 1.35f, 1.35f },
            // A ring round the middle.
            new[] { 0f, 1.2f, 1.2f, 1.2f, 1.2f, 1.2f, 1.2f, 1.2f },
            // Two towers to stand behind, and a step before each side.
            new[] { 0f, 3f, 3f, 0f, 0f, 0f, 0.7f, 0.7f },
            // A table with low seats round it.
            new[] { 1.3f, 0.6f, 0.6f, 0.6f, 0.6f, 0f, 0f, 0f },
            // A slope: high in the west, flat in the east.
            new[] { 0.7f, 1.3f, 0f, 1.9f, 0f, 0.7f, 1.3f, 0f },
            // One pillar in the north, wings beside it.
            new[] { 0f, 1.2f, 1.2f, 0f, 0f, 2.7f, 0f, 0f },
        };

        public static IReadOnlyList<IReadOnlyList<float>> Arrangements => All;
        public static IReadOnlyList<float> Flat => AllDown;

        /// <summary>All of them come before one comes again, and none twice running. The first wave and every boss have the flat floor.</summary>
        public static IReadOnlyList<float> For(int wave, bool boss, int seed)
        {
            if (boss || wave <= 1)
            {
                return AllDown;
            }

            int number = wave - 2, last = -1;
            int[] order = null;
            for (int round = 0; round <= number / All.Length; round++)
            {
                var random = new Random(unchecked(seed + 104729 * (round + 1)));
                order = Enumerable.Range(0, All.Length).OrderBy(_ => random.Next()).ToArray();
                if (order[0] == last)
                {
                    (order[0], order[1]) = (order[1], order[0]);
                }

                last = order[All.Length - 1];
            }

            return All[order[number % All.Length]];
        }
    }
}
