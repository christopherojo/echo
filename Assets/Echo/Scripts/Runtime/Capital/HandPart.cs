using Echo.Combat;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>A pillar in the water or the ring under a finger: tells the hand who struck it.</summary>
    public sealed class HandPart : MonoBehaviour, IHittable
    {
        [SerializeField] CapitalHand _hand;
        [SerializeField] int _index;

        [Tooltip("A pillar, which only stands in the water; else the ring above.")]
        [SerializeField] bool _inTheWater;

        [Tooltip("What beats while it is this one's turn.")]
        [SerializeField] Transform _heart;

        float _shaken;

        public bool IsFoe => false;

        public Vector3 Heart => _heart.position;

        public bool ReceiveHit(in HitInfo hit)
        {
            if (_hand.Struck(this, _index, _inTheWater, hit))
            {
                _shaken = 1f;
            }

            return false;
        }

        /// <param name="turn">It can be struck now.</param>
        public void Present(bool turn, float dt)
        {
            _shaken = Mathf.MoveTowards(_shaken, 0f, dt * 4f);
            _heart.localScale = Vector3.MoveTowards(_heart.localScale, Vector3.one * (turn ? 1.1f + 0.22f * Mathf.Sin(Time.time * 7f) + 0.35f * _shaken : 0f), dt * 5f);
        }
    }
}
