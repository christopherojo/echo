using Echo.Combat;
using UnityEngine;

namespace Echo.Greenwood
{
    /// <summary>The surface of a <see cref="Timber"/> that people can strike: a sword only rings on it.</summary>
    public sealed class HardWood : MonoBehaviour, IHittable
    {
        [SerializeField] Timber _timber;

        public bool IsFoe => false;

        public bool IsHitBy(in HitInfo hit) => !_timber.IsFelled;

        public bool ReceiveHit(in HitInfo hit)
        {
            _timber.Ring(hit);
            return false;
        }
    }
}
