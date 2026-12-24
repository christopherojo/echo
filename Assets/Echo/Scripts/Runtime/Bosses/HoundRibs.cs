using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The open ribs of a Hound: the only place a blade can get in. The rest of it is <see cref="ValleyHound"/> itself.</summary>
    public sealed class HoundRibs : MonoBehaviour, IHittable
    {
        [SerializeField] ValleyHound _hound;

        public bool ReceiveHit(in HitInfo hit) => _hound.ReceiveInTheRibs(hit);
    }
}
