namespace Echo.Bosses
{
    /// <summary>
    /// Counts down to a blow whose time can only be guessed from the distance, engine-free: until shortly before it follows the guess,
    /// from then on it runs down evenly, so that the parry sign keeps its one speed. It stops when the blow has nobody left to meet.
    /// </summary>
    public sealed class SteadyCount
    {
        /// <summary>With less than this left it stops guessing (s).</summary>
        public const float SureFrom = 0.5f;

        bool _sure;

        /// <summary>Seconds until the blow lands; 0 when none is coming.</summary>
        public float Left { get; private set; }

        public void Reset()
        {
            Left = 0f;
            _sure = false;
        }

        /// <param name="guess">What the distance says now; 0 when nobody is in its way.</param>
        public void Tick(float guess, float deltaTime)
        {
            if (guess <= 0f)
            {
                Reset();
                return;
            }

            if (!_sure)
            {
                Left = guess;
                _sure = guess <= SureFrom;
                return;
            }

            Left = Left - deltaTime > 0f ? Left - deltaTime : guess;
        }
    }
}
