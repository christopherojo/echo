using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// Who sees the end of the journey. If the two fought over the last choice only one of them is left, and is the only one in every picture from
    /// then on: the ending, the road and the credits ask here.
    /// </summary>
    public static class WhoIsLeft
    {
        /// <summary>0: everybody. 1 or 2: only that player; the other one is gone.</summary>
        public static int Only { get; internal set; }

        /// <param name="seat">0 or 1.</param>
        public static bool Has(int seat) => Only == 0 || Only == seat + 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            Only = 0;
        }
    }
}
