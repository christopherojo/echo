using System;
using System.Collections.Generic;

namespace Echo.Tutorial
{
    /// <summary>How much each player has done of something that all of them have to do.</summary>
    public sealed class PupilParts
    {
        /// <summary>A blow of nobody in particular. It counts for everyone; and before anyone is known, everyone counts as one.</summary>
        public const int Nobody = -1;

        readonly List<int> _pupils = new List<int> { Nobody };
        readonly Dictionary<int, int> _done = new Dictionary<int, int>();

        public int Pupils => _pupils.Count;

        /// <summary>Parts done by those who play now.</summary>
        public int Sum
        {
            get
            {
                int sum = 0;
                foreach (int pupil in _pupils)
                {
                    sum += Of(pupil);
                }

                return sum;
            }
        }

        public int Of(int player) => _done.TryGetValue(player, out int done) ? done : 0;

        /// <summary>True when somebody came or went. An empty list changes nothing.</summary>
        public bool SetPupils(IReadOnlyList<int> players)
        {
            bool same = players.Count == _pupils.Count;
            for (int i = 0; same && i < players.Count; i++)
            {
                same = _pupils.Contains(players[i]);
            }

            if (same || players.Count == 0)
            {
                return false;
            }

            _pupils.Clear();
            _pupils.AddRange(players);
            return true;
        }

        /// <summary>One more part by this player, who owes no more than <paramref name="most"/>. False when they had done theirs.</summary>
        public bool Add(int player, int most)
        {
            bool known = player != Nobody && _pupils.Contains(player);
            bool added = false;
            foreach (int pupil in _pupils)
            {
                if ((!known || pupil == player) && Of(pupil) < most)
                {
                    _done[pupil] = Math.Min(most, Of(pupil) + 1);
                    added = true;
                }
            }

            return added;
        }

        public bool AllAt(int most)
        {
            foreach (int pupil in _pupils)
            {
                if (Of(pupil) < most)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
