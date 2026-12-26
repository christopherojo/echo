using UnityEngine;

namespace Echo.Valley
{
    /// <summary>
    /// Taking something up by standing still beside it: it goes on while somebody stands there, and back again when they step away.
    /// Its ring (<see cref="Echo.World.StandRing"/>) shows how far it is.
    /// </summary>
    public sealed class StandWork
    {
        /// <summary>0 to 1.</summary>
        public float Share { get; private set; }

        /// <param name="somebody">Whoever wants it stands there now.</param>
        /// <param name="time">So long until they have it (s).</param>
        /// <returns>True once: they have it.</returns>
        public bool Tick(float dt, bool somebody, float time)
        {
            Share = Mathf.MoveTowards(Share, somebody ? 1f : 0f, dt / Mathf.Max(0.001f, time));
            if (!somebody || Share < 1f)
            {
                return false;
            }

            Share = 0f;
            return true;
        }
    }
}
