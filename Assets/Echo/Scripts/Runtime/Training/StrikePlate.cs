using System;
using Echo.Combat;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>Something a blade can meet that decides nothing by itself: a disc, a post, a stone. Whoever it belongs to listens.</summary>
    public sealed class StrikePlate : MonoBehaviour, IHittable
    {
        /// <summary>Once for each swing that reaches it.</summary>
        public event Action<StrikePlate, HitInfo> Struck;

        public int Strikes { get; private set; }

        /// <summary>It earns no echo, and an echo keeps to its recorded path beside it.</summary>
        public bool IsFoe => false;

        public bool ReceiveHit(in HitInfo hit)
        {
            Strikes++;
            Struck?.Invoke(this, hit);
            return false;
        }
    }
}
