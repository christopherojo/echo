using System.Collections.Generic;
using Echo.Session;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// Who sees the end of the journey. If they fought over the last choice only those of one side are left, and are the only ones in every
    /// picture from then on: the ending, the road and the credits ask here.
    /// </summary>
    public static class WhoIsLeft
    {
        /// <summary>
        /// 0: everybody. Otherwise the sum of those who are left: 1 for the first player, 2 for the second, 4 for the third, 8 for the fourth.
        /// So 1 or 2 is that player alone, as it has always been in the saves.
        /// </summary>
        public static int Only { get; internal set; }

        /// <summary>The first number that is no such sum.</summary>
        public const int Most = 1 << PlayerDeviceRoster.MaxPlayers;

        /// <param name="seat">0 to 3.</param>
        public static bool Has(int seat) => Has(Only, seat);

        /// <summary>The same for any such sum, as for one that was saved.</summary>
        public static bool Has(int left, int seat) => left == 0 || (left & 1 << seat) != 0;

        /// <summary>These and nobody else.</summary>
        public static int Of(IEnumerable<int> seats)
        {
            int left = 0;
            foreach (int seat in seats)
            {
                left |= 1 << seat;
            }

            return left;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            Only = 0;
        }
    }
}
