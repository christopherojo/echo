using UnityEngine;

namespace Echo.Training
{
    /// <summary>What may stand in the ring at once.</summary>
    public static class RingRules
    {
        /// <summary>How many of those who were called may come.</summary>
        /// <param name="here">Everybody who is there already, a boss among them.</param>
        /// <param name="most">Never more than this altogether.</param>
        /// <param name="sameHere">Of this kind.</param>
        /// <param name="mostSame">Never more of this kind; 0 for any number.</param>
        /// <param name="shooters">Of those that strike from afar, if this kind does.</param>
        public static int MayCome(int called, int here, int most, int sameHere, int mostSame, bool shoots, int shooters, int mostShooters)
        {
            int room = Mathf.Min(called, most - here);
            room = mostSame > 0 ? Mathf.Min(room, mostSame - sameHere) : room;
            room = shoots ? Mathf.Min(room, mostShooters - shooters) : room;
            return Mathf.Max(0, room);
        }

        /// <summary>The places they come at: evenly round the ring.</summary>
        public static Vector3 Spot(Vector3 centre, float radius, int index, int count)
        {
            float angle = index * Mathf.PI * 2f / Mathf.Max(1, count);
            return centre + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius;
        }
    }
}
