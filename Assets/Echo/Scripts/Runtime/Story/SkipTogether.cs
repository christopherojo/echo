using System;

namespace Echo.Story
{
    /// <summary>
    /// A story is left only when everybody wants to: each holds their own button, and it takes all of them at the same time.
    /// Somebody who has nothing to press (their pad is gone) is not waited for. Alone it is one hold, as it always was.
    /// </summary>
    public sealed class SkipTogether
    {
        readonly HoldToSkip[] _holds;
        readonly bool[] _agrees;

        public SkipTogether(int seats, float seconds)
        {
            _holds = new HoldToSkip[seats];
            _agrees = new bool[seats];
            for (int i = 0; i < seats; i++)
            {
                _holds[i] = new HoldToSkip(seconds);
            }
        }

        public int Seats => _holds.Length;

        /// <summary>How full that player's ring is; full, it waits for the other's.</summary>
        public float Share(int seat) => _holds[seat].Share;

        public void Tick(int seat, bool pressedNow, bool held, float deltaTime) => _agrees[seat] = _holds[seat].Tick(pressedNow, held, deltaTime);

        /// <param name="isHere">Whether the player of a seat has anything to press.</param>
        public bool Agreed(Func<int, bool> isHere)
        {
            bool anybody = false;
            for (int i = 0; i < _agrees.Length; i++)
            {
                if (!isHere(i))
                {
                    continue;
                }

                if (!_agrees[i])
                {
                    return false;
                }

                anybody = true;
            }

            return anybody;
        }
    }
}
