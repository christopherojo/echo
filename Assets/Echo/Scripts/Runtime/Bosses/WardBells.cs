using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What a blow on one of the ward's bells did.</summary>
    public enum WardStroke
    {
        /// <summary>That bell was silent already.</summary>
        Nothing,
        Silenced,

        /// <summary>Both struck together, but the ward still holds.</summary>
        Cracked,
        Broken,
    }

    /// <summary>
    /// The two bells that feed the Guard-lord's ward, engine-free. Alone: both silent at once break it. Two players must each
    /// strike one at nearly the same moment, and do it again: whoever strikes the second bell too only wakes the first.
    /// </summary>
    public sealed class WardBells
    {
        readonly GuardLordConfig _config;
        readonly float[] _left = new float[2];
        readonly float[] _length = { 1f, 1f };
        readonly int[] _striker = { -1, -1 };

        public WardBells(GuardLordConfig config)
        {
            _config = config;
        }

        /// <summary>Two stand here now. With a partner down the rule for one holds.</summary>
        public bool Together { get; set; }

        /// <summary>Joint strokes that have landed.</summary>
        public int Cracks { get; private set; }

        public bool IsSilent(int bell) => _left[bell] > 0f;

        /// <summary>How far a silent bell has come back (0 to 1).</summary>
        public float Back(int bell) => 1f - Mathf.Clamp01(_left[bell] / _length[bell]);

        /// <summary>For a new ward.</summary>
        public void Reset()
        {
            Cracks = 0;
            Wake(0);
            Wake(1);
        }

        public void Tick(float deltaTime)
        {
            for (int i = 0; i < _left.Length; i++)
            {
                _left[i] = Mathf.Max(0f, _left[i] - deltaTime);
            }
        }

        public WardStroke Strike(int bell, int player)
        {
            if (IsSilent(bell))
            {
                return WardStroke.Nothing;
            }

            int other = 1 - bell;
            if (Together && IsSilent(other) && _striker[other] == player)
            {
                Wake(other);
            }

            bool both = IsSilent(other);
            Silence(bell, player, Together ? _config.TogetherQuietTime : _config.BellQuietTime);
            if (!both)
            {
                return WardStroke.Silenced;
            }

            if (Together && ++Cracks < _config.TogetherStrokes)
            {
                // Nobody's now: neither bell answers for a while.
                Silence(0, -1, _config.TogetherRest);
                Silence(1, -1, _config.TogetherRest);
                return WardStroke.Cracked;
            }

            return WardStroke.Broken;
        }

        void Silence(int bell, int player, float seconds)
        {
            _left[bell] = _length[bell] = Mathf.Max(0.01f, seconds);
            _striker[bell] = player;
        }

        void Wake(int bell)
        {
            _left[bell] = 0f;
            _striker[bell] = -1;
        }
    }
}
