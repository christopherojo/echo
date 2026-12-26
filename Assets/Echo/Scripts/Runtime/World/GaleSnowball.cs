using System;
using Echo.Combat;
using UnityEngine;

namespace Echo.World
{
    /// <summary>One snowball of the gale road: a sword goes through it and it is only snow again.</summary>
    public sealed class GaleSnowball : MonoBehaviour, IHittable
    {
        /// <summary>Somebody cut it.</summary>
        public event Action<GaleSnowball> Cut;

        public bool IsFoe => false;

        public bool ReceiveHit(in HitInfo hit)
        {
            Cut?.Invoke(this);
            return false;
        }
    }
}
