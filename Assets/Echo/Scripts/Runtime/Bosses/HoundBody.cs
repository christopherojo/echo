using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>One of the two Hounds as the swords and its prisoner meet it: it hands both to <see cref="ValleyHounds"/>.</summary>
    public sealed class HoundBody : MonoBehaviour, IHittable, IHolder
    {
        [SerializeField] ValleyHounds _pair;
        [SerializeField] int _index;

        public int Index => _index;
        public ValleyHounds Pair => _pair;

        public bool ReceiveHit(in HitInfo hit) => _pair.Receive(_index, hit);

        void IHolder.Struggle(PlayerController player) => _pair.Struggled(_index, player);
    }
}
