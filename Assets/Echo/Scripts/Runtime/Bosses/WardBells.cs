using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What a blow on one of the ward's bells did.</summary>
    public enum WardStroke
    {
        /// <summary>That bell doesn't answer now: silent already, resting, or not in use.</summary>
        Nothing,

        /// <summary>It waits for somebody else.</summary>
        NotTheirs,

        /// <summary>It is silent now, and the time runs for the others.</summary>
        Silenced,

        /// <summary>All of them struck together, but the ward still holds.</summary>
        Cracked,
        Broken,
    }

    /// <summary>
    /// The bells that feed the Guard-lord's ward, engine-free. Alone: two bells, and both silent at once break it. Two, three or four players
    /// have a bell each, and all of them must be struck at nearly the same moment. Then everybody's bell is the next one round, and struck together
    /// once more they break the ward. Up to that first joint stroke the bells go by who stands where, after it they stay whose they are. Somebody who
    /// is down has none: the others share out as many bells as they are.
    /// </summary>
    public sealed class WardBells
    {
        /// <summary>One player has two bells to strike.</summary>
        const int Fewest = 2;

        readonly GuardLordConfig _config;
        readonly Vector2[] _places;
        readonly int[] _whose, _trial, _best;
        readonly bool[] _struck, _late;
        readonly List<int> _ids = new List<int>();
        readonly List<Vector2> _at = new List<Vector2>();
        float _shortest;
        float _time = 1f;
        float _left;

        /// <param name="places">Where the bells hang (x, z), once round the court. The first two are the ones for one and for two players.</param>
        public WardBells(GuardLordConfig config, IReadOnlyList<Vector2> places)
        {
            _config = config;
            _places = new Vector2[places.Count];
            for (int i = 0; i < _places.Length; i++)
            {
                _places[i] = places[i];
            }

            _whose = new int[_places.Length];
            _trial = new int[_places.Length];
            _best = new int[_places.Length];
            _struck = new bool[_places.Length];
            _late = new bool[_places.Length];
            Reset();
        }

        /// <summary>How many stand here now.</summary>
        public int Hands => _ids.Count;

        /// <summary>Two or more stand here. With everybody else down the rule for one holds.</summary>
        public bool Together => Hands > 1;

        /// <summary>So many bells feed the ward, the first ones: one for each who stands here, and two for one.</summary>
        public int Count => Mathf.Clamp(Hands, Fewest, _places.Length);

        /// <summary>Joint strokes that have landed.</summary>
        public int Cracks { get; private set; }

        /// <summary>It feeds the ward no longer, or not again yet.</summary>
        public bool IsSilent(int bell) => bell >= Count || RestLeft > 0f || _struck[bell];

        /// <summary>It has been struck, and waits for the others.</summary>
        public bool IsStruck(int bell) => bell < Count && _struck[bell];

        /// <summary>How many of them feed it now.</summary>
        public int Feeding
        {
            get
            {
                int feeding = 0;
                for (int i = 0; i < Count; i++)
                {
                    feeding += IsSilent(i) ? 0 : 1;
                }

                return feeding;
            }
        }

        /// <summary>Whose bell it is; -1 for nobody's.</summary>
        public int Whose(int bell) => bell < Count ? _whose[bell] : -1;

        /// <summary>The bell this player has to strike, now or after the rest; -1 if there is none for them at the moment.</summary>
        public int BellOf(int player)
        {
            for (int i = 0; i < Count; i++)
            {
                if (_whose[i] == player && !_struck[i])
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>One of them has been struck, and the time for the others runs.</summary>
        public bool IsRunning => _left > 0f;

        /// <summary>How much of that time is gone (0 to 1).</summary>
        public float Gone => IsRunning ? 1f - _left / _time : 0f;

        /// <summary>The one that was struck first.</summary>
        public int First { get; private set; }

        /// <summary>After a joint stroke none of them answers for this much longer (s).</summary>
        public float RestLeft { get; private set; }

        /// <summary>Nobody had struck this one when the time last ran out.</summary>
        public bool WasLate(int bell) => _late[bell];

        /// <summary>For a new ward.</summary>
        public void Reset()
        {
            Cracks = First = 0;
            RestLeft = 0f;
            _ids.Clear();
            Wake();
            for (int i = 0; i < _whose.Length; i++)
            {
                _whose[i] = -1;
                _late[i] = false;
            }
        }

        /// <summary>Before each tick: who is here, and where. Only who still stands counts.</summary>
        public void Stand(IReadOnlyList<BossTarget> players)
        {
            bool same = true;
            int standing = 0;
            _at.Clear();
            foreach (BossTarget player in players)
            {
                if (!player.Alive)
                {
                    continue;
                }

                if (standing == _ids.Count)
                {
                    _ids.Add(player.Id);
                    same = false;
                }

                same &= _ids[standing] == player.Id;
                _ids[standing] = player.Id;
                _at.Add(new Vector2(player.Position.x, player.Position.z));
                standing++;
            }

            same &= standing == _ids.Count;
            _ids.RemoveRange(standing, _ids.Count - standing);
            if (!same)
            {
                // Somebody went down, was helped up or has come. What has cracked stays cracked.
                Wake();
                Share(float.MaxValue);
            }
            else if (Together && Cracks == 0 && !IsRunning)
            {
                Share(WayNow() - _config.BellSwap);
            }
        }

        /// <summary>True if the time has just run out and one of them wasn't struck: all of them ring again.</summary>
        public bool Tick(float deltaTime)
        {
            RestLeft = Mathf.Max(0f, RestLeft - deltaTime);
            if (!IsRunning || (_left -= deltaTime) > 0f)
            {
                return false;
            }

            for (int i = 0; i < _late.Length; i++)
            {
                _late[i] = i < Count && !_struck[i];
            }

            Wake();
            return true;
        }

        public WardStroke Strike(int bell, int player)
        {
            if (IsSilent(bell))
            {
                return WardStroke.Nothing;
            }

            if (Together && player != _whose[bell])
            {
                return WardStroke.NotTheirs;
            }

            _struck[bell] = true;
            if (Feeding > 0)
            {
                if (!IsRunning)
                {
                    First = bell;
                    _time = _left = Mathf.Max(0.01f, Together ? _config.TogetherQuietTime + _config.QuietTimeEach * (Hands - 2) : _config.BellQuietTime);
                }

                return WardStroke.Silenced;
            }

            _left = 0f;
            if (!Together || ++Cracks >= _config.TogetherStrokes)
            {
                return WardStroke.Broken;
            }

            // Everybody one further round. None of the bells answers for a while.
            Wake();
            RestLeft = _config.TogetherRest;
            int last = _whose[Count - 1];
            for (int i = Count - 1; i > 0; i--)
            {
                _whose[i] = _whose[i - 1];
            }

            _whose[0] = last;
            return WardStroke.Cracked;
        }

        void Wake()
        {
            _left = 0f;
            System.Array.Clear(_struck, 0, _struck.Length);
        }

        // ---- Whose bell is which ----------------------------------------------------------------------------------

        /// <summary>To each a bell, so that all of them together have the shortest way. Nothing changes unless that is shorter than <paramref name="way"/>.</summary>
        void Share(float way)
        {
            if (!Together)
            {
                for (int i = 0; i < _whose.Length; i++)
                {
                    _whose[i] = i < Count && Hands > 0 ? _ids[0] : -1;
                }

                return;
            }

            _shortest = way;
            Try(0, 0f);
            for (int i = 0; _shortest < way && i < _whose.Length; i++)
            {
                _whose[i] = i < Count ? _best[i] : -1;
            }
        }

        /// <summary>How far all of them together have to go now.</summary>
        float WayNow()
        {
            float way = 0f;
            for (int i = 0; i < Count; i++)
            {
                way += (_at[_ids.IndexOf(_whose[i])] - _places[i]).magnitude;
            }

            return way;
        }

        void Try(int bell, float way)
        {
            if (way >= _shortest)
            {
                return;
            }

            if (bell == Count)
            {
                _shortest = way;
                System.Array.Copy(_trial, _best, _trial.Length);
                return;
            }

            for (int i = 0; i < _ids.Count; i++)
            {
                if (System.Array.IndexOf(_trial, _ids[i], 0, bell) < 0)
                {
                    _trial[bell] = _ids[i];
                    Try(bell + 1, way + (_at[i] - _places[bell]).magnitude);
                }
            }
        }
    }
}
