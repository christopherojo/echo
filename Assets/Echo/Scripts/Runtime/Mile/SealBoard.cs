using System;

namespace Echo.Mile
{
    /// <summary>The three seals over the gate to Ashforge: which burn, and who won each of them. Bronze opens the gate, for everybody and for good.</summary>
    public sealed class SealBoard
    {
        const int Seals = 3, Bits = 3, Mask = (1 << Bits) - 1, OpenBit = 1 << (Seals * Bits);

        readonly int[] _winners = new int[Seals];
        bool _opened;

        public bool IsOpen => _opened || _winners[0] > 0;

        /// <summary>The best medal that hangs there.</summary>
        public CourseMedal Best
        {
            get
            {
                for (int i = Seals; i > 0; i--)
                {
                    if (_winners[i - 1] > 0)
                    {
                        return (CourseMedal)i;
                    }
                }

                return CourseMedal.None;
            }
        }

        public bool Burns(CourseMedal medal) => medal != CourseMedal.None && _winners[(int)medal - 1] > 0;

        /// <summary>Who won it first; -1 for nobody yet.</summary>
        public int WinnerOf(CourseMedal medal) => medal == CourseMedal.None ? -1 : _winners[(int)medal - 1] - 1;

        /// <summary>A medal counts for the lesser ones, too, as far as nobody has them yet.</summary>
        /// <returns>How many seals this lights.</returns>
        public int Win(CourseMedal medal, int player)
        {
            int lit = 0;
            for (int i = 0; i < (int)medal; i++)
            {
                if (_winners[i] == 0)
                {
                    _winners[i] = Math.Clamp(player + 1, 1, Mask);
                    lit++;
                }
            }

            return lit;
        }

        /// <summary>Opens without a medal: for the testing page.</summary>
        public void Open() => _opened = true;

        /// <summary>All of it in one number, for the save.</summary>
        public int Done
        {
            get
            {
                int done = _opened ? OpenBit : 0;
                for (int i = 0; i < Seals; i++)
                {
                    done |= _winners[i] << (i * Bits);
                }

                return done;
            }
        }

        public void PutAt(int done)
        {
            _opened = (done & OpenBit) != 0;
            for (int i = 0; i < Seals; i++)
            {
                _winners[i] = (done >> (i * Bits)) & Mask;
            }
        }
    }
}
