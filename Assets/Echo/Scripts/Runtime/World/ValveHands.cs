using System;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Whose hands are on the two valves when there are more than two pairs of them. Turning both tires whoever holds them; hands
    /// that are spent slip off, and hold again only once they are quite rested. So nobody stands there all the time and nobody only
    /// looks on: the others fight, and take over in time. One wheel alone doesn't turn, and tires nobody. Engine-free for tests.
    /// </summary>
    public sealed class ValveHands
    {
        /// <summary>With no more left than this it is time for somebody else (0 to 1).</summary>
        public const float Weak = 0.35f;

        readonly SaltPansConfig _config;
        readonly HandPlaces _places = new HandPlaces(ValveWork.Valves);
        readonly bool[] _slipped = new bool[ValveWork.Valves];
        readonly float[] _strength;
        readonly bool[] _spent;

        public ValveHands(SaltPansConfig config, int most)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            _strength = new float[most];
            _spent = new bool[most];
            Rest();
        }

        /// <summary>Who holds this one, or <see cref="HandPlaces.Nobody"/>.</summary>
        public int HolderOf(int valve) => _places.HolderOf(valve);
        public bool IsHeld(int valve) => HolderOf(valve) != HandPlaces.Nobody;

        /// <summary>1: fresh. 0: nothing left.</summary>
        public float Strength(int player) => _strength[player];

        /// <summary>Their hands slipped off, and they aren't rested yet.</summary>
        public bool IsSpent(int player) => _spent[player];

        /// <summary>Just now somebody's hands slipped off this one.</summary>
        public bool Slipped(int valve) => _slipped[valve];

        /// <summary>Somebody holds this one, but not for much longer.</summary>
        public bool IsFailing(int valve) => IsHeld(valve) && Strength(HolderOf(valve)) <= Weak;

        /// <summary>This one could take over a wheel now.</summary>
        public bool IsFree(int player) => !_spent[player] && !Holds(player);

        bool Holds(int player)
        {
            for (int valve = 0; valve < ValveWork.Valves; valve++)
            {
                if (HolderOf(valve) == player)
                {
                    return true;
                }
            }

            return false;
        }

        /// <param name="isAt">Whether somebody (first) is at a wheel (second). Whoever lies on the ground is at none.</param>
        public void Tick(float deltaTime, int players, Func<int, int, bool> isAt)
        {
            Array.Clear(_slipped, 0, _slipped.Length);
            players = Mathf.Min(players, _strength.Length);
            _places.Tick(ValveWork.Valves, players, (one, valve) => !_spent[one] && isAt(one, valve));
            bool turning = _places.AreAllHeld;
            for (int one = 0; one < players; one++)
            {
                if (!Holds(one))
                {
                    _strength[one] = Mathf.Min(1f, _strength[one] + deltaTime / _config.ValveGripBack);
                    _spent[one] &= _strength[one] < 1f;
                    continue;
                }

                if (!turning)
                {
                    continue;
                }

                _strength[one] = Mathf.Max(0f, _strength[one] - deltaTime / _config.ValveGrip);
                if (_strength[one] <= 0f)
                {
                    _spent[one] = true;
                    _slipped[HolderOf(0) == one ? 0 : 1] = true;
                }
            }
        }

        /// <summary>Everybody is fresh again, and nobody holds anything.</summary>
        public void Rest()
        {
            _places.Clear();
            Array.Clear(_slipped, 0, _slipped.Length);
            for (int i = 0; i < _strength.Length; i++)
            {
                _strength[i] = 1f;
                _spent[i] = false;
            }
        }
    }
}
