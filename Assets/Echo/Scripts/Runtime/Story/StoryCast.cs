using System;
using Echo.Capital;

namespace Echo.Story
{
    /// <summary>
    /// Who stands for each of the figures in a picture. Most pictures are drawn for two: the first figure is the first player, the second the
    /// second. If only some are left of a larger party (<see cref="WhoIsLeft"/>), those the picture has no figure for take the places that are
    /// empty, in their own colours, so that a picture for two is right for any one or two of four.
    /// </summary>
    public static class StoryCast
    {
        /// <summary>The figures most pictures have.</summary>
        public const int Usual = 2;

        /// <summary>
        /// Who is in the pictures of the end: those who are left, and if nobody had to go, all who play. So whoever plays alone is alone in them,
        /// while on the way the two of the story are always there.
        /// </summary>
        /// <param name="left">As <see cref="WhoIsLeft.Only"/>.</param>
        public static int AtTheEnd(int left, int players) => left != 0 ? left : (1 << players) - 1;

        /// <summary>How many of them that are.</summary>
        public static int Count(int left)
        {
            int count = 0;
            for (; left > 0; left >>= 1)
            {
                count += left & 1;
            }

            return count;
        }

        /// <summary>The seat of whoever is each figure, -1 for one that isn't there.</summary>
        /// <param name="figures">How many the picture is drawn for.</param>
        /// <param name="left">Who is left, as <see cref="WhoIsLeft.Only"/>.</param>
        /// <param name="players">How many play. The two of the story are always there: somebody alone sees them both.</param>
        public static int[] Of(int figures, int left, int players)
        {
            var cast = new int[figures];
            for (int i = 0; i < figures; i++)
            {
                cast[i] = left != 0 ? WhoIsLeft.Has(left, i) ? i : -1 : i < Math.Max(Usual, players) ? i : -1;
            }

            for (int seat = figures; left != 0 && 1 << seat < WhoIsLeft.Most; seat++)
            {
                int free = Array.IndexOf(cast, -1);
                if (free >= 0 && WhoIsLeft.Has(left, seat))
                {
                    cast[free] = seat;
                }
            }

            return cast;
        }

        /// <summary>
        /// For the pages of the end, which are drawn for one to four: those who are there are the first figures, in the order of their seats,
        /// whoever they are.
        /// </summary>
        public static int[] InOrder(int figures, int left, int players)
        {
            int there = AtTheEnd(left, players > 0 ? players : Usual);
            var cast = new int[figures];
            Array.Fill(cast, -1);
            for (int seat = 0, next = 0; 1 << seat < WhoIsLeft.Most && next < figures; seat++)
            {
                if (WhoIsLeft.Has(there, seat))
                {
                    cast[next++] = seat;
                }
            }

            return cast;
        }

        /// <summary>Who stands for the figures of a panel. One whose layers ask how many there are is drawn for the end.</summary>
        public static int[] For(StoryPageConfig.Panel panel, int left, int players)
        {
            bool counts = Array.Exists(panel.Layers, layer => (layer.Needs | layer.Lacks) != 0);
            return counts ? InOrder(panel.Figures, left, players) : Of(panel.Figures, left, players);
        }
    }
}
