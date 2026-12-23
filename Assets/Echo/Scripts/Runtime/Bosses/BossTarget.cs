using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>A player as a boss's brain sees them.</summary>
    public readonly struct BossTarget
    {
        public readonly int Id;
        public readonly Vector3 Position;
        public readonly bool Alive;

        public BossTarget(int id, Vector3 position, bool alive)
        {
            Id = id;
            Position = position;
            Alive = alive;
        }
    }
}
