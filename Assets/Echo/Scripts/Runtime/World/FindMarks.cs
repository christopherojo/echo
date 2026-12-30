namespace Echo.World
{
    /// <summary>
    /// What the save remembers of a stage's things to find, in one number: two bits for each (0 it lies where it was put, 1 and 2 who
    /// found it, 3 out of its box or the ground, and nobody has it), and above those one more for each that player 3 or 4 has found.
    /// So what one and two have saved still means the same.
    /// </summary>
    public static class FindMarks
    {
        const int Bits = 2, Out = 3, Pair = 2;

        /// <summary>More things than these don't fit into one number.</summary>
        public const int Most = 31 / (Bits + 1);

        /// <summary>Whether it was the second pair of players: from here on, one bit for each thing.</summary>
        const int Later = Bits * Most;

        /// <param name="finder">Which player has it, or -1.</param>
        /// <param name="isOut">Nobody has it, but it no longer lies where it was put.</param>
        public static int Of(int thing, int finder, bool isOut)
        {
            if (finder < 0)
            {
                return isOut ? Out << Bits * thing : 0;
            }

            return finder % Pair + 1 << Bits * thing | finder / Pair << Later + thing;
        }

        public static bool IsOut(int done, int thing) => (done >> Bits * thing & Out) == Out;

        /// <summary>Which player has it, or -1.</summary>
        public static int Finder(int done, int thing)
        {
            int how = done >> Bits * thing & Out;
            return how == 0 || how == Out ? -1 : how - 1 + Pair * (done >> Later + thing & 1);
        }
    }
}
