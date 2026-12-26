using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>A paving stone the Mill Hare shot out from under its hind feet. A parry sends it back.</summary>
    public sealed class MillHareStone
    {
        public MillHareStone(int id, Vector3 position, Vector3 velocity)
        {
            Id = id;
            Position = position;
            Velocity = velocity;
        }

        public int Id { get; }

        /// <summary>Its height is above the court's floor.</summary>
        public Vector3 Position { get; internal set; }

        public Vector3 Velocity { get; internal set; }

        /// <summary>On its way back to the Hare.</summary>
        public bool Returned { get; internal set; }

        /// <summary>It met somebody; gone with the next tick, unless they parried it.</summary>
        internal bool Spent;
    }
}
