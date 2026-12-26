using Echo.Combat;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>One of the two discs of an <see cref="EchoGate"/>; its collider is what blades and echoes meet.</summary>
    public sealed class EchoDisc : MonoBehaviour, IHittable
    {
        [SerializeField] EchoGate _gate;

        [Tooltip("0: the violet one, for an echo; 1: the golden one, for a living blade.")]
        [SerializeField] int _index;

        public bool IsFoe => false;

        public bool ReceiveHit(in HitInfo hit)
        {
            _gate.Strike(_index, hit.IsEcho, hit.AttackerIndex);
            return false;
        }
    }
}
