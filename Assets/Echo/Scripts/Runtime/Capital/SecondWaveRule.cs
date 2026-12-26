namespace Echo.Capital
{
    /// <summary>
    /// When a second, smaller group comes after the first one at a place: once each time the first has stood there, only for two players,
    /// never more than <see cref="AtOnce"/> foes together, and never while somebody lies down or has only just come back.
    /// </summary>
    public sealed class SecondWaveRule
    {
        /// <summary>Foes at once, whatever they belong to.</summary>
        public const int AtOnce = 5;

        /// <summary>Of the first group nobody but one may be left.</summary>
        const int FewLeft = 1;

        /// <summary>A breath after the first group, and after somebody was down or was put somewhere else (s).</summary>
        const float Breath = 0.9f, Calm = 3f;

        readonly int _coming;
        float _quiet, _calm;
        bool _sent;

        /// <param name="coming">How many the second group has.</param>
        public SecondWaveRule(int coming)
        {
            _coming = coming;
        }

        /// <summary>They have come already.</summary>
        public bool Sent => _sent;

        /// <summary>They came long ago, and don't again.</summary>
        public void Finish() => _sent = true;

        /// <param name="arrived">The first group has come and hasn't been set back.</param>
        /// <param name="left">How many of it are still standing or on their way.</param>
        /// <param name="others">Any other foes at the place.</param>
        /// <param name="together">Two or more play.</param>
        /// <param name="unhurt">Everybody is up, and nobody has been put anywhere since the last call.</param>
        /// <param name="open">Somebody is near enough to see them come, and nobody stands where they do.</param>
        /// <returns>True once: call them now.</returns>
        public bool Tick(float deltaTime, bool arrived, int left, int others, bool together, bool unhurt, bool open)
        {
            _calm = unhurt ? _calm + deltaTime : 0f;
            if (!arrived)
            {
                _sent = false;
                _quiet = 0f;
                return false;
            }

            _quiet = left <= FewLeft ? _quiet + deltaTime : 0f;
            if (_sent || !together || !open || _quiet < Breath || _calm < Calm || left + others + _coming > AtOnce)
            {
                return false;
            }

            _sent = true;
            return true;
        }
    }
}
