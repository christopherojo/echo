using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// What is left of each of the two while they fight over the last choice, as shares of a life. It always ends, and with one of them: blows
    /// that land in the same moment never take both, and after a while both grow tired. If both really lie there it begins anew.
    /// </summary>
    public sealed class DuelBout
    {
        /// <summary>What one is left with when both would have gone down together.</summary>
        public const float Sliver = 0.04f;

        readonly CapitalConfig _config;
        readonly float[] _left = { 1f, 1f };
        readonly float[] _hurt = new float[2];
        readonly bool[] _down = new bool[2];

        public DuelBout(CapitalConfig config)
        {
            _config = config;
        }

        public float Time { get; private set; }

        /// <summary>-1 until it is over.</summary>
        public int Winner { get; private set; } = -1;
        public bool IsOver => Winner >= 0;

        public float Left(int who) => _left[who];

        /// <summary>What a blow takes, as a share of a life.</summary>
        /// <param name="damage">What it would cost an enemy.</param>
        /// <param name="max">A whole life.</param>
        /// <param name="handicap">How much damage that player takes, from the settings. 1 as usual.</param>
        public static float ShareOf(CapitalConfig config, float damage, float max, float handicap)
        {
            float share = Mathf.Min(config.DuelMost, damage * config.DuelShare / Mathf.Max(1f, max));
            return share * Mathf.Clamp(handicap, config.DuelHandicap.x, config.DuelHandicap.y);
        }

        /// <summary>A blow has landed. It counts when everything of this frame is in.</summary>
        public void Hit(int who, float share) => _hurt[who] += Mathf.Max(0f, share);

        /// <summary>They have drunk.</summary>
        public void Heal(int who, float share)
        {
            if (!IsOver)
            {
                _left[who] = Mathf.Min(1f, _left[who] + Mathf.Max(0f, share));
            }
        }

        /// <summary>That one has gone down some other way, or has left: the other one has won, unless they are both gone.</summary>
        public void Down(int who) => _down[who] = true;

        /// <summary>The end of a frame.</summary>
        /// <returns>True if both really lie there: it begins anew. Blows of one moment leave each a last bit instead, and the next one decides.</returns>
        public bool Settle(float dt)
        {
            if (IsOver)
            {
                return false;
            }

            Time += dt;
            bool tires = Time > _config.DuelTires;
            for (int i = 0; i < 2; i++)
            {
                if (tires && _left[i] > Sliver)
                {
                    _left[i] = Mathf.Max(Sliver, _left[i] - _config.DuelTiring * dt);
                }

                _left[i] = _down[i] ? 0f : _left[i] - _hurt[i];
                _hurt[i] = 0f;
            }

            bool first = _left[0] <= 0.0001f, second = _left[1] <= 0.0001f, fell = _down[0] && _down[1];
            _down[0] = _down[1] = false;
            if (first && second)
            {
                _left[0] = _left[1] = fell ? 1f : Sliver;
                Time = fell ? 0f : Time;
                return fell;
            }

            if (first || second)
            {
                Winner = first ? 1 : 0;
                _left[1 - Winner] = 0f;
            }

            return false;
        }
    }
}
