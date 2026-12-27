using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The health each player gets from the lantern friend's lamp at one meeting (N281). Whoever isn't hurt keeps what is left of
    /// it, and gets it when they come back wounded. In kingdoms where his lamp doesn't heal it is a gift of 0 (N293).
    /// </summary>
    public sealed class LampGift
    {
        /// <summary>A scratch isn't worth a drop of light: it waits until at least this much is missing, or as much as is left.</summary>
        public const float Least = 10f;

        readonly float[] _left;

        public LampGift(int players, float each)
        {
            _left = new float[players];
            for (int i = 0; i < players; i++)
            {
                _left[i] = Mathf.Max(0f, each);
            }
        }

        public float LeftFor(int player) => player >= 0 && player < _left.Length ? _left[player] : 0f;

        /// <param name="missing">How much health they lack.</param>
        /// <returns>What flows over to them now; 0 for nothing.</returns>
        public float Take(int player, float missing)
        {
            float left = LeftFor(player);
            if (left <= 0f || missing < Mathf.Min(left, Least))
            {
                return 0f;
            }

            float given = Mathf.Min(left, missing);
            _left[player] = left - given;
            return given;
        }

        /// <summary>It didn't reach them.</summary>
        public void Return(int player, float amount) => _left[player] += amount;

        /// <summary>They met him long ago.</summary>
        public void Finish() => System.Array.Clear(_left, 0, _left.Length);
    }
}
