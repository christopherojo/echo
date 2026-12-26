namespace Echo.Tutorial
{
    /// <summary>
    /// When to show that a lesson waits for one certain player: they have got no further for a while, and sooner when their
    /// partner is through already.
    /// </summary>
    public sealed class PupilCall
    {
        float _waited;
        int _got;

        public bool IsOn { get; private set; }

        /// <param name="wanted">A lesson here still needs this player.</param>
        /// <param name="got">How far they are; any step resets the wait.</param>
        /// <param name="after">How long they may take (s).</param>
        public void Tick(float deltaTime, bool wanted, int got, float after)
        {
            if (!wanted || got > _got)
            {
                _waited = 0f;
            }

            _got = wanted ? got : 0;
            _waited += wanted ? deltaTime : 0f;
            IsOn = wanted && _waited >= after;
        }
    }
}
