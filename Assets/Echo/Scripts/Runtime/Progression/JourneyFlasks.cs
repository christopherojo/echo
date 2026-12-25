using System.Collections.Generic;
using UnityEngine;

namespace Echo.Progression
{
    /// <summary>
    /// Persists each player's banked Echo Flask charges across stage transitions in memory.
    /// Cleared when returning to the title screen alongside <see cref="JourneyProgression"/>.
    /// </summary>
    public static class JourneyFlasks
    {
        static readonly Dictionary<int, int> ChargesByPlayer = new Dictionary<int, int>();

        public static bool TryGet(int playerIndex, out int charges)
        {
            return ChargesByPlayer.TryGetValue(playerIndex, out charges);
        }

        public static int GetOrDefault(int playerIndex, int defaultCharges)
        {
            return ChargesByPlayer.TryGetValue(playerIndex, out int charges) ? charges : defaultCharges;
        }

        public static void Set(int playerIndex, int charges)
        {
            ChargesByPlayer[playerIndex] = Mathf.Max(0, charges);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            ChargesByPlayer.Clear();
        }
    }
}
