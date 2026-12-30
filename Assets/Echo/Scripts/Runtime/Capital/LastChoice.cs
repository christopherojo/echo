using UnityEngine;

namespace Echo.Capital
{
    public enum Side
    {
        None,
        HoldOn,
        LetGo,

        /// <summary>Neither of the two: they have thought it over for too long (<see cref="LongWait"/>). Nobody can choose this.</summary>
        Neither,
    }

    /// <summary>What a press has come to in the last choice.</summary>
    public enum SignChange
    {
        None,
        Set,
        TakenBack,
    }

    /// <summary>
    /// Hold on, or let go. Standing somewhere decides nothing: whoever stands in a place and holds the button sets their sign there, and a
    /// second press takes it back. Only when everybody has set theirs is it made, and it is seen for a moment before anything comes of it. If
    /// they want different things, all who want the one fight all who want the other (<see cref="DuelBout"/>). If they never come to it the time
    /// decides (<see cref="Miss"/>).
    /// </summary>
    public sealed class LastChoice
    {
        readonly CapitalConfig _config;
        readonly Side[] _at;
        readonly Side[] _sign;
        readonly bool[] _holding;
        readonly float[] _held;
        float _seen;

        public LastChoice(CapitalConfig config, int players)
        {
            _config = config;
            _at = new Side[players];
            _sign = new Side[players];
            _holding = new bool[players];
            _held = new float[players];
        }

        public int Players => _at.Length;

        /// <summary>Everybody has set their sign; nothing changes any more.</summary>
        public bool IsMade { get; private set; }

        /// <summary>It is made, and everybody has had the time to see it.</summary>
        public bool IsSeen => IsMade && _seen >= _config.ChoiceSeen;

        /// <summary>Nobody has made it: the time for it is over.</summary>
        public bool IsMissed => Ending == Side.Neither;

        /// <summary>Somebody is just holding the button for their sign. Nobody takes the choice out of their hands then.</summary>
        public bool IsBeingSigned
        {
            get
            {
                foreach (bool holding in _holding)
                {
                    if (holding)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>They want different things, so one of the two sides has to win first.</summary>
        public bool Divides { get; private set; }

        /// <summary>What it will be. None until it is settled.</summary>
        public Side Ending { get; private set; }

        /// <summary>Where a player stands right now.</summary>
        public Side At(int player) => _at[player];

        /// <summary>Where a player has set their sign.</summary>
        public Side Sign(int player) => _sign[player];

        /// <summary>How long they have held the button, 0 to 1.</summary>
        public float Share(int player) => Mathf.Clamp01(_held[player] / _config.SignTime);

        /// <summary>One player goes on by a frame.</summary>
        /// <param name="at">The place they stand in.</param>
        /// <param name="pressed">Their button went down in this frame. Only a fresh press starts anything.</param>
        public SignChange Tick(int player, Side at, bool pressed, bool held, float dt)
        {
            if (IsMade)
            {
                return SignChange.None;
            }

            if (at != _at[player])
            {
                _at[player] = at;
                _holding[player] = false;
                _held[player] = 0f;
            }

            if (pressed && at != Side.None)
            {
                if (_sign[player] == at)
                {
                    _sign[player] = Side.None;
                    return SignChange.TakenBack;
                }

                _holding[player] = true;
            }

            _holding[player] &= held;
            _held[player] = _holding[player] ? _held[player] + dt : Mathf.Max(0f, _held[player] - dt * 3f);
            if (!_holding[player] || _held[player] < _config.SignTime)
            {
                return SignChange.None;
            }

            _sign[player] = at;
            _holding[player] = false;
            _held[player] = 0f;
            Settle();
            return SignChange.Set;
        }

        void Settle()
        {
            foreach (Side sign in _sign)
            {
                if (sign == Side.None)
                {
                    return;
                }
            }

            IsMade = true;
            foreach (Side sign in _sign)
            {
                Divides |= sign != _sign[0];
            }

            Ending = Divides ? Side.None : _sign[0];
        }

        /// <summary>The time is over: it is decided without them. What some have already set counts no more.</summary>
        public void Miss()
        {
            if (IsMade)
            {
                return;
            }

            IsMade = true;
            Ending = Side.Neither;
            for (int i = 0; i < Players; i++)
            {
                _at[i] = _sign[i] = Side.None;
                _holding[i] = false;
                _held[i] = 0f;
            }
        }

        /// <summary>Once it is made: the moment in which everybody sees it.</summary>
        public void See(float dt)
        {
            if (IsMade)
            {
                _seen += dt;
            }
        }

        /// <summary>What the first so many players all want; None if they don't agree. Once it is made somebody may still leave.</summary>
        public Side SharedBy(int players)
        {
            for (int i = 1; i < players; i++)
            {
                if (_sign[i] != _sign[0])
                {
                    return Side.None;
                }
            }

            return _sign[0];
        }

        /// <summary>The duel is over, or whoever wanted the other thing has left.</summary>
        public void Win(Side side)
        {
            if (Divides && Ending == Side.None)
            {
                Ending = side;
            }
        }
    }
}
