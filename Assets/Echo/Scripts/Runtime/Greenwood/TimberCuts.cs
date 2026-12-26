namespace Echo.Greenwood
{
    /// <summary>
    /// Engine-independent rules of cutting through a piece of wood. Two people have to bring the axe to either half of it, each half
    /// taking its share of the strokes; alone it is all the same where they go in.
    /// </summary>
    public sealed class TimberCuts
    {
        readonly int[] _sides = new int[2];

        /// <summary>Strokes that have gone into the one half (0) or the other (1).</summary>
        public int On(int side) => _sides[side];

        public int Total => _sides[0] + _sides[1];

        /// <summary>So many have gone into either half already.</summary>
        public void Restore(int first, int second)
        {
            _sides[0] = first;
            _sides[1] = second;
        }

        /// <summary>Whether a stroke would still go into that half.</summary>
        public bool Takes(int side, int needed, bool bothSides) => !bothSides || _sides[side] < Share(needed);

        /// <summary>Counts a stroke, and returns the half it went into: -1 if that half has had its share.</summary>
        /// <param name="where">Below 0 the first half, above it the second; at 0, in the middle, the one that has had fewer.</param>
        public int Take(float where, int needed, bool bothSides)
        {
            int side = where < 0f || where == 0f && _sides[0] <= _sides[1] ? 0 : 1;
            if (!Takes(side, needed, bothSides))
            {
                return -1;
            }

            _sides[side]++;
            return side;
        }

        public bool IsThrough(int needed, bool bothSides) => bothSides ? !Takes(0, needed, true) && !Takes(1, needed, true) : Total >= needed;

        static int Share(int needed) => (needed + 1) / 2;
    }
}
