using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// What is left of each of them while they fight. Over the last choice it is all who want the one thing against all who want the other. Each has a
    /// share of a life of their own, and both sides have as much in all: whoever stands alone against three has three lives in one. Over the crown
    /// (<see cref="ForTheCrown"/>) everybody is a side of their own, all with one life, until one is left, who is the king.
    /// Nobody is struck by two at once: for a moment after a blow only whoever struck it reaches them again. A side has lost when all of it are down,
    /// and nobody is helped up. It always ends, and with one side: blows that land in the same moment never take the last of all, and after a while
    /// all grow tired. If really everybody lies there it begins anew.
    /// </summary>
    public sealed class DuelBout
    {
        /// <summary>What the last of each side are left with when they would have gone down together.</summary>
        public const float Sliver = 0.04f;

        const float Nothing = 0.0001f;

        readonly CapitalConfig _config;
        readonly Side[] _side;

        /// <summary>Who fights together: the side they are on, or each for themselves.</summary>
        readonly int[] _team;
        readonly float[] _left, _hurt, _lives, _turn;
        readonly int[] _by;

        /// <summary>Whether they take part, whether they are still in the game, and whether they went down by themselves in this frame.</summary>
        readonly bool[] _takesPart, _here, _gone;
        readonly List<int> _fell = new List<int>();

        /// <param name="sides">What each of them wants, by their seats. There is somebody on both sides.</param>
        public DuelBout(CapitalConfig config, IReadOnlyList<Side> sides) : this(config, sides.Count)
        {
            for (int i = 0; i < Count; i++)
            {
                _side[i] = sides[i];
                _team[i] = (int)sides[i];
                _takesPart[i] = true;
                _left[i] = 1f;
            }

            float most = Mathf.Max(CountOf(Side.HoldOn), CountOf(Side.LetGo));
            for (int i = 0; i < Count; i++)
            {
                _lives[i] = most / CountOf(_side[i]);
            }
        }

        DuelBout(CapitalConfig config, int count)
        {
            _config = config;
            _side = new Side[count];
            _team = new int[count];
            _left = new float[count];
            _hurt = new float[count];
            _lives = new float[count];
            _turn = new float[count];
            _by = new int[count];
            _takesPart = new bool[count];
            _here = new bool[count];
            _gone = new bool[count];
            for (int i = 0; i < count; i++)
            {
                _here[i] = true;
                _lives[i] = 1f;
            }
        }

        /// <summary>Only one can be king: all who still stand for the throne fight each other for it.</summary>
        /// <param name="stands">Who takes part, by their seats. Everybody else stays as they are: they are not in it.</param>
        public static DuelBout ForTheCrown(CapitalConfig config, IReadOnlyList<bool> stands)
        {
            var bout = new DuelBout(config, stands.Count) { EachForThemselves = true };
            for (int i = 0; i < bout.Count; i++)
            {
                bout._side[i] = stands[i] ? Side.HoldOn : Side.None;
                bout._team[i] = i;
                bout._takesPart[i] = stands[i];
                bout._left[i] = stands[i] ? 1f : 0f;
            }

            return bout;
        }

        public int Count => _side.Length;
        public float Time { get; private set; }

        /// <summary>It goes for the crown, and nobody is on anybody's side.</summary>
        public bool EachForThemselves { get; private set; }

        /// <summary>None until it is over.</summary>
        public Side Winner { get; private set; }
        public bool IsOver => Winner != Side.None;

        /// <summary>The seat of the one who wears the crown, -1 before, and always if they fought side against side.</summary>
        public int King { get; private set; } = -1;

        /// <summary>None for whoever has no part in it.</summary>
        public Side SideOf(int who) => _side[who];

        public bool TakesPart(int who) => _takesPart[who];

        /// <summary>Whether that one is among those who have won. False until it is over.</summary>
        public bool HasWon(int who) => IsOver && (EachForThemselves ? who == King : _side[who] == Winner);

        /// <summary>How many fight for a side.</summary>
        public int CountOf(Side side)
        {
            int count = 0;
            foreach (Side one in _side)
            {
                count += one == side ? 1 : 0;
            }

            return count;
        }

        /// <summary>The share of their own life they have left.</summary>
        public float Left(int who) => _left[who];

        public bool Stands(int who) => _left[who] > Nothing;

        /// <summary>How many usual lives theirs is worth: one, or more for a side of fewer.</summary>
        public float Lives(int who) => _lives[who];

        /// <summary>How many of those they fight still stand.</summary>
        public int FoesOf(int who)
        {
            int count = 0;
            for (int i = 0; i < Count; i++)
            {
                count += _team[i] != _team[who] && Stands(i) ? 1 : 0;
            }

            return count;
        }

        /// <summary>What a blow takes, as a share of a usual life.</summary>
        /// <param name="damage">What it would cost an enemy.</param>
        /// <param name="max">A whole life.</param>
        /// <param name="handicap">How much damage that player takes, from the settings. 1 as usual.</param>
        public static float ShareOf(CapitalConfig config, float damage, float max, float handicap)
        {
            float share = Mathf.Min(config.DuelMost, damage * config.DuelShare / Mathf.Max(1f, max));
            return share * Mathf.Clamp(handicap, config.DuelHandicap.x, config.DuelHandicap.y);
        }

        /// <summary>Whether a blow of one reaches another: never their own side, nobody who is down, and not while it is somebody else's turn.</summary>
        public bool Reaches(int who, int whom) => !IsOver && who >= 0 && who < Count && _team[who] != _team[whom] && Stands(who) && Stands(whom)
            && (_turn[whom] <= 0f || _by[whom] == who);

        /// <summary>A blow of one has landed on another, or was parried: for a moment it is their turn.</summary>
        public void TakeTurn(int who, int whom)
        {
            _by[whom] = who;
            _turn[whom] = _config.DuelTurn;
        }

        /// <summary>Whose turn it is to strike this one, -1 for everybody's.</summary>
        public int TurnOn(int whom) => _turn[whom] > 0f ? _by[whom] : -1;

        /// <summary>How much of that turn is left, 1 to 0.</summary>
        public float TurnLeft(int whom) => Mathf.Clamp01(_turn[whom] / Mathf.Max(0.01f, _config.DuelTurn));

        /// <summary>A blow has landed. It counts when everything of this frame is in.</summary>
        /// <param name="share">Of a usual life: whoever has more than one loses less of theirs.</param>
        public void Hit(int who, float share) => _hurt[who] += Mathf.Max(0f, share) / _lives[who];

        /// <summary>They have drunk.</summary>
        /// <param name="share">Of their own life.</param>
        public void Heal(int who, float share)
        {
            if (!IsOver && Stands(who))
            {
                _left[who] = Mathf.Min(1f, _left[who] + Mathf.Max(0f, share));
            }
        }

        /// <summary>That one has gone down some other way.</summary>
        public void Down(int who) => _gone[who] = true;

        /// <summary>That one has left the game: they go down, and don't get up again if it begins anew.</summary>
        public void Leave(int who)
        {
            _here[who] = false;
            _gone[who] = true;
        }

        /// <summary>
        /// How far the crown has come down to them, 0 to 1. If nobody can win it for a long time it doesn't wait any longer: when it is down, whoever
        /// is nearest to it takes it (<see cref="Take"/>).
        /// </summary>
        public float CrownDown => EachForThemselves ? Mathf.Clamp01((Time - _config.CrownWaits) / Mathf.Max(0.1f, _config.CrownComes)) : 0f;

        /// <summary>That one is the king, whatever is left of the others.</summary>
        public void Take(int who)
        {
            if (EachForThemselves && !IsOver)
            {
                King = who;
                Winner = Side.HoldOn;
            }
        }

        /// <summary>The end of a frame.</summary>
        /// <returns>True if everybody really lies there: it begins anew. Blows of one moment leave the last of them a last bit instead, and the next one decides.</returns>
        public bool Settle(float dt)
        {
            if (IsOver)
            {
                return false;
            }

            Time += dt;
            _fell.Clear();
            bool tires = Time > _config.DuelTires, byThemselves = true;
            for (int i = 0; i < Count; i++)
            {
                _turn[i] = Mathf.Max(0f, _turn[i] - dt);
                if (Stands(i))
                {
                    if (tires && _left[i] > Sliver)
                    {
                        _left[i] = Mathf.Max(Sliver, _left[i] - _config.DuelTiring * dt);
                    }

                    _left[i] = _gone[i] ? 0f : _left[i] - _hurt[i];
                    if (!Stands(i))
                    {
                        _left[i] = 0f;
                        _fell.Add(i);
                        byThemselves &= _gone[i];
                    }
                }

                _hurt[i] = 0f;
                _gone[i] = false;
            }

            int last = -1, teams = 0;
            for (int i = 0; i < Count; i++)
            {
                if (Stands(i) && (last < 0 || _team[i] != _team[last]))
                {
                    last = i;
                    teams++;
                }
            }

            if (teams == 1)
            {
                Winner = _side[last];
                King = EachForThemselves ? last : -1;
            }

            if (teams > 0)
            {
                return false;
            }

            if (!byThemselves)
            {
                // Only those who have gone down in this moment. Whoever lay there before stays down.
                foreach (int who in _fell)
                {
                    _left[who] = _here[who] ? Sliver : 0f;
                }

                return false;
            }

            if (!Enumerable.Range(0, Count).Any(who => _takesPart[who] && _here[who]))
            {
                // All who fought for the crown have left the game. It goes to somebody who is still there.
                for (int i = 0; i < Count && EachForThemselves && !IsOver; i++)
                {
                    if (_here[i])
                    {
                        Take(i);
                    }
                }

                return false;
            }

            for (int i = 0; i < Count; i++)
            {
                _left[i] = _takesPart[i] && _here[i] ? 1f : 0f;
                _turn[i] = 0f;
            }

            Time = 0f;
            return true;
        }
    }
}
