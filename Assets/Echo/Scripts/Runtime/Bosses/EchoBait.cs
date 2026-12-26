namespace Echo.Bosses
{
    /// <summary>
    /// How easily a boss takes a player's planted echo for the player. Once fooled it knows the trick for a while, and for longer each
    /// time, so that no fight is won by echoes alone (D48). Engine-free for tests.
    /// </summary>
    public sealed class EchoBait
    {
        float _left;

        /// <summary>How often it has been fooled.</summary>
        public int Taken { get; private set; }

        /// <summary>It would fall for one now.</summary>
        public bool Tempts => _left <= 0f;

        public void Reset()
        {
            _left = 0f;
            Taken = 0;
        }

        public void Tick(float deltaTime) => _left -= deltaTime;

        /// <summary>It falls for one.</summary>
        /// <param name="rest">It falls for no other for so long (s), and for so much longer after each time before (s).</param>
        public void Take(float rest, float more)
        {
            _left = rest + more * Taken;
            Taken++;
        }
    }
}
