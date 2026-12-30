using System.Collections.Generic;
using UnityEngine;

namespace Echo.Arena
{
    /// <summary>What an endless fight came to, for its page.</summary>
    public sealed class EndlessResult
    {
        /// <summary>What one player did in it.</summary>
        public readonly struct Share
        {
            public Share(int player, Color color, int dealt, int taken, int beaten)
            {
                Player = player;
                Color = color;
                Dealt = dealt;
                Taken = taken;
                Beaten = beaten;
            }

            public int Player { get; }
            public Color Color { get; }
            public int Dealt { get; }
            public int Taken { get; }
            public int Beaten { get; }
        }

        public ArenaRecord Run;

        /// <summary>The best until now of a party as large.</summary>
        public ArenaRecord Best;

        /// <summary>It is better than that, and there was one to be better than.</summary>
        public bool BeatsBest;

        /// <summary>From the first step to the last fall (s).</summary>
        public float Time;

        /// <summary>The beaten bosses by their titles, in the order in which they fell.</summary>
        public readonly List<string> Bosses = new List<string>();
        public readonly List<Share> Shares = new List<Share>();
    }
}
