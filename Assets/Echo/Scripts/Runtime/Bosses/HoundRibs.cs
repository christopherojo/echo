using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The open ribs of a Hound, which stick out to both sides. The rest of it is <see cref="ValleyHound"/> itself, and that says whether a blade counts.</summary>
    public sealed class HoundRibs : MonoBehaviour, IHittable
    {
        [SerializeField] ValleyHound _hound;

        public bool ReceiveHit(in HitInfo hit) => _hound.ReceiveHit(hit);
    }
}
