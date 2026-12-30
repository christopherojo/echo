using System.Collections.Generic;

namespace Echo.Level
{
    /// <summary>A riddle as the order along its stage sees it.</summary>
    public readonly struct RiddleSpot
    {
        /// <param name="step">See <see cref="Step"/>.</param>
        /// <param name="along">How far north it is (m): every stage leads that way.</param>
        /// <param name="away">How far the nearest of the party still has to go to it (m).</param>
        public RiddleSpot(int step, float along, float away, bool isSolved)
        {
            Step = step;
            Along = along;
            Away = away;
            IsSolved = isSolved;
        }

        /// <summary>
        /// 0: its place on the way north says when it comes. From 1 on, after all those: the stage winds, or several are open at
        /// once. Those that share a number stand side by side, and may be done in any order. Whoever has done one of a later number
        /// has all of the earlier ones behind them.
        /// </summary>
        public int Step { get; }
        public float Along { get; }
        public float Away { get; }
        public bool IsSolved { get; }
    }

    /// <summary>
    /// Which riddle of a stage comes next (N376): the first unsolved one along the way as it is played, so that never one is done
    /// while another still bars the way to it. Of those that stand side by side it is the one the party is at. Engine-free for tests.
    /// </summary>
    public static class RiddleOrder
    {
        /// <returns>Its place in the list; -1 once nothing is left.</returns>
        public static int Next(IReadOnlyList<RiddleSpot> riddles)
        {
            int next = -1, reached = 0;
            foreach (RiddleSpot riddle in riddles)
            {
                reached = riddle.IsSolved && riddle.Step > reached ? riddle.Step : reached;
            }

            for (int i = 0; i < riddles.Count; i++)
            {
                if (!riddles[i].IsSolved && riddles[i].Step >= reached && (next < 0 || ComesBefore(riddles[i], riddles[next])))
                {
                    next = i;
                }
            }

            return next;
        }

        static bool ComesBefore(in RiddleSpot one, in RiddleSpot other)
        {
            if (one.Step != other.Step)
            {
                return one.Step < other.Step;
            }

            return one.Step == 0 ? one.Along < other.Along : one.Away < other.Away;
        }
    }
}
