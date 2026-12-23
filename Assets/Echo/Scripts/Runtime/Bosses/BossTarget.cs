using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>A player as a boss's brain sees them.</summary>
    public readonly struct BossTarget
    {
        public readonly int Id;
        public readonly Vector3 Position;
        public readonly bool Alive;

        /// <summary>In the air with a plunging smash on its way down.</summary>
        public readonly bool Plunging;

        public BossTarget(int id, Vector3 position, bool alive, bool plunging = false)
        {
            Id = id;
            Position = position;
            Alive = alive;
            Plunging = plunging;
        }
    }
}
