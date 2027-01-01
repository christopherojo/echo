using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>One of the two brass relays on the Mirror Ray's flanks: the only thing on it a sword can hurt, while its lid is up.</summary>
    public sealed class RayRelay : MonoBehaviour, IHittable
    {
        [SerializeField] MirrorRay _ray;

        [Tooltip("0 left, 1 right.")]
        [SerializeField] int _side;

        public bool IsFoe => _ray.Brain.IsOpen(_side);

        /// <summary>While its lid is shut an echo meets the <see cref="RayMark"/> instead.</summary>
        public bool IsHitBy(in HitInfo hit) => !hit.IsEcho || _ray.Brain.IsOpen(_side);
        public bool ReceiveHit(in HitInfo hit) => _ray.StrikeRelay(_side, hit);
    }
}
