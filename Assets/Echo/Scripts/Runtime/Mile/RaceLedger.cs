using System;
using Echo.Session;

namespace Echo.Mile
{
    /// <summary>Who set out together, who rang the bell first, and how often each of them did while they have been here.</summary>
    public sealed class RaceLedger
    {
        readonly int[] _wins = new int[PlayerDeviceRoster.MaxPlayers];
        int _runners;
        int _rang;

        /// <summary>Who was first in this race; -1 as long as nobody is, and for whoever runs alone.</summary>
        public int First { get; private set; } = -1;

        /// <summary>How many races there were, alone or together.</summary>
        public int Races { get; private set; }

        /// <summary>Two or more set out.</summary>
        public bool IsRace => _runners > 1;

        public int WinsOf(int player) => player >= 0 && player < _wins.Length ? _wins[player] : 0;

        public void Begin(int runners)
        {
            _runners = Math.Max(1, runners);
            _rang = 0;
            First = -1;
            Races++;
        }

        /// <returns>Their place in this race, from 1.</returns>
        public int Ring(int player)
        {
            _rang++;
            if (_rang == 1 && IsRace && player >= 0 && player < _wins.Length)
            {
                First = player;
                _wins[player]++;
            }

            return _rang;
        }
    }
}
