namespace Echo.Story
{
    /// <summary>A button held long enough leaves the story for good; let go early, the ring empties again. Only a fresh press starts it.</summary>
    public sealed class HoldToSkip
    {
        readonly float _seconds;
        bool _holding;
        float _held;

        public HoldToSkip(float seconds)
        {
            _seconds = seconds;
        }

        /// <summary>How full the ring is.</summary>
        public float Share => _held >= _seconds ? 1f : _held / _seconds;

        /// <summary>True once it has been held for the whole time.</summary>
        public bool Tick(bool pressedNow, bool held, float deltaTime)
        {
            _holding = held && (_holding || pressedNow);
            // Never fuller than full: whoever waits for the other one and lets go sees it at once.
            _held = _holding ? System.Math.Min(_seconds, _held + deltaTime) : System.Math.Max(0f, _held - deltaTime * 3f);
            return Share >= 1f;
        }
    }
}
