using Echo.Session;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>How often in a row each player got it right at one place, and their best.</summary>
    public sealed class Streak
    {
        readonly int[] _now = new int[PlayerDeviceRoster.MaxPlayers];
        readonly int[] _best = new int[PlayerDeviceRoster.MaxPlayers];
        readonly int _good;

        /// <param name="good">So many are a good one.</param>
        public Streak(int good)
        {
            _good = Mathf.Max(1, good);
        }

        public int Good => _good;

        public int Now(int player) => Knows(player) ? _now[player] : 0;

        public int Best(int player) => Knows(player) ? _best[player] : 0;

        /// <summary>The longest that runs now, of anybody.</summary>
        public int Longest => Mathf.Max(_now);

        /// <summary>Whose best is the best of all; -1 before there is one. Whoever had it first keeps it.</summary>
        public int Leader
        {
            get
            {
                int leader = -1;
                for (int i = 0; i < _best.Length; i++)
                {
                    leader = _best[i] > (leader < 0 ? 0 : _best[leader]) ? i : leader;
                }

                return leader;
            }
        }

        /// <summary>Done right once more. True when that made it a good one, and with every further one as long.</summary>
        public bool Right(int player)
        {
            if (!Knows(player))
            {
                return false;
            }

            _now[player]++;
            _best[player] = Mathf.Max(_best[player], _now[player]);
            return _now[player] % _good == 0;
        }

        public void Wrong(int player)
        {
            if (Knows(player))
            {
                _now[player] = 0;
            }
        }

        static bool Knows(int player) => player >= 0 && player < PlayerDeviceRoster.MaxPlayers;
    }
}
