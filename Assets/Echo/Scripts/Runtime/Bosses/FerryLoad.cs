using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    public enum FerryLoadState
    {
        /// <summary>Tied down.</summary>
        Lashed,

        /// <summary>Goes where the deck goes down.</summary>
        Loose,

        /// <summary>In pieces, or in the water.</summary>
        Gone,
    }

    /// <summary>One bale or crate on the ferry's deck. Loose, it slides to whatever side is down.</summary>
    public sealed class FerryLoad
    {
        internal FerryLoad(int id, Vector2 home)
        {
            Id = id;
            Home = Position = home;
        }

        public readonly int Id;
        public readonly Vector2 Home;
        public Vector2 Position { get; internal set; }
        public Vector2 Velocity { get; internal set; }
        public FerryLoadState State { get; internal set; }

        /// <summary>The Warden has just thrown her weight against it; until it slows down it is her blow (s).</summary>
        public float Sent { get; internal set; }
        public bool Slides => State == FerryLoadState.Loose && Velocity.sqrMagnitude > 0.09f;
        internal readonly Dictionary<int, float> Spared = new Dictionary<int, float>();

        internal void Reset()
        {
            Position = Home;
            Velocity = Vector2.zero;
            State = FerryLoadState.Lashed;
            Sent = 0f;
            Spared.Clear();
        }
    }
}
