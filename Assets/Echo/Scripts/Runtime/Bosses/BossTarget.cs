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

        /// <summary>Has a flask at the lips and can hardly walk (N416): a boss may answer it with an attack it has anyway.</summary>
        public readonly bool Drinking;

        public BossTarget(int id, Vector3 position, bool alive, bool plunging = false, bool drinking = false)
        {
            Drinking = drinking;
            Id = id;
            Position = position;
            Alive = alive;
            Plunging = plunging;
        }
    }
}
