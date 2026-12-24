using UnityEngine;

namespace Echo.Capital
{
    public enum Side
    {
        None,
        HoldOn,
        LetGo,
    }

    /// <summary>
    /// Hold on, or let go: each of them walks to one side and stays there. Until everybody has chosen, anybody can think again.
    /// </summary>
    public sealed class LastChoice
    {
        readonly CapitalConfig _config;
        readonly Side[] _at;
        readonly float[] _time;

        public LastChoice(CapitalConfig config, int players)
        {
            _config = config;
            _at = new Side[players];
            _time = new float[players];
        }

        /// <summary>Everybody has chosen; nothing changes any more.</summary>
        public bool IsMade { get; private set; }

        /// <summary>They stand on different sides, so one of the two has to win first.</summary>
        public bool Divides { get; private set; }

        /// <summary>What it will be. None until it is settled.</summary>
        public Side Ending { get; private set; }

        public Side Of(int player) => _at[player];

        /// <summary>0 to 1: the ring of light round that player.</summary>
        public float Share(int player) => Mathf.Clamp01(_time[player] / _config.ChoiceTime);

        public void Stand(int player, Side side, float dt)
        {
            if (IsMade)
            {
                return;
            }

            _time[player] = side == Side.None || side != _at[player] ? 0f : _time[player] + dt;
            _at[player] = side;
            for (int i = 0; i < _at.Length; i++)
            {
                if (_time[i] < _config.ChoiceTime)
                {
                    return;
                }
            }

            IsMade = true;
            foreach (Side other in _at)
            {
                Divides |= other != _at[0];
            }

            Ending = Divides ? Side.None : _at[0];
        }

        /// <summary>The duel is over.</summary>
        public void Win(int player)
        {
            if (Divides && Ending == Side.None)
            {
                Ending = _at[player];
            }
        }
    }
}
