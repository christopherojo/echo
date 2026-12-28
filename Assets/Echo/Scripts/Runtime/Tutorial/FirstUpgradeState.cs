using System;

namespace Echo.Tutorial
{
    /// <summary>
    /// The rules of the first upgrade (N323): every lesson gives some memory until the party has its first level, the gate gives what
    /// is still missing, and it stays shut until everybody has made their first choice.
    /// </summary>
    public sealed class FirstUpgradeState
    {
        /// <summary>What was sent to them has arrived by then; if it got lost, it is sent once more (s).</summary>
        public const float Patience = 5f;

        int _learned;
        float _sent;

        public bool IsOpen { get; private set; }

        /// <summary>One bit for each lesson that has given its memory, and below them whether the gate is open.</summary>
        public int Done => _learned << 1 | (IsOpen ? 1 : 0);

        public void SetDone(int done)
        {
            _learned = done >> 1;
            IsOpen = (done & 1) != 0;
        }

        /// <summary>A lesson is learned. True once for each, and only while the party has no level yet: then it gives memory.</summary>
        public bool Learn(int lesson, int level)
        {
            int own = 1 << lesson;
            if ((_learned & own) != 0)
            {
                return false;
            }

            _learned |= own;
            return level == 0 && !IsOpen;
        }

        /// <summary>Somebody stands before the gate. True when what is missing for the first level has to be sent now.</summary>
        public bool Sends(float deltaTime, bool near, int level)
        {
            _sent = Math.Max(0f, _sent - deltaTime);
            if (IsOpen || !near || level > 0 || _sent > 0f)
            {
                return false;
            }

            _sent = Patience;
            return true;
        }

        /// <summary>True in the moment the way opens: the party has a level, and nobody still has to make their first choice.</summary>
        /// <param name="due">How many can choose and never have.</param>
        public bool Opens(int players, int level, int due)
        {
            if (IsOpen || players == 0 || level == 0 || due > 0)
            {
                return false;
            }

            IsOpen = true;
            return true;
        }
    }
}
