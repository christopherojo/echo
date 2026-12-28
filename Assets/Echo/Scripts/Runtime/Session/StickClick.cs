namespace Echo.Session
{
    /// <summary>
    /// Whether a press means something when it may be on the stick somebody walks with. Whoever runs hard presses the stick in
    /// without wanting to (N336): on that stick a press counts only as a click of its own, let go again without having been
    /// pushed. Any other button counts at once.
    /// </summary>
    public sealed class StickClick
    {
        /// <summary>Pushed further than this it is walking; a thumb that presses straight down stays below it.</summary>
        public const float Calm = 0.4f;

        bool _waits;

        /// <param name="push">How far the stick is pushed, 0 to 1.</param>
        /// <returns>True in the one frame in which it counts.</returns>
        public bool Tick(bool pressed, bool held, bool onStick, float push)
        {
            if (pressed)
            {
                if (!onStick)
                {
                    _waits = false;
                    return true;
                }

                _waits = true;
            }

            _waits &= push <= Calm;
            if (!_waits || held)
            {
                return false;
            }

            _waits = false;
            return true;
        }

        /// <summary>What was pressed until now means nothing any more.</summary>
        public void Forget() => _waits = false;
    }
}
