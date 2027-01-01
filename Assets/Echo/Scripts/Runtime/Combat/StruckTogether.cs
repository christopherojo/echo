using System.Collections.Generic;
using UnityEngine;

namespace Echo.Combat
{
    /// <summary>Which foes a living player's sword has struck just now: an echo that joins in there strikes harder (N427).</summary>
    public static class StruckTogether
    {
        /// <summary>So long after the living one's blow it counts as together (s).</summary>
        public const float Window = 1.2f;

        static readonly Dictionary<IHittable, float> Last = new Dictionary<IHittable, float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() => Last.Clear();

        public static void Note(IHittable foe, float time)
        {
            if (Last.Count > 64)
            {
                Last.Clear();
            }

            Last[foe] = time;
        }

        public static bool IsOn(IHittable foe, float time) => foe != null && Last.TryGetValue(foe, out float last) && time - last <= Window && time >= last;
    }
}
