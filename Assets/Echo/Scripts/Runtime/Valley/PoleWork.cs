using UnityEngine;

namespace Echo.Valley
{
    /// <summary>
    /// A long pole on the ground plan (x, z): two carry it between them, one drags it behind them by an end. Ends are 0 and 1.
    /// </summary>
    public sealed class PoleWork
    {
        readonly float _grip;

        public PoleWork(Vector2 middle, Vector2 along, float grip)
        {
            Middle = middle;
            Along = along.normalized;
            _grip = grip;
        }

        public Vector2 Middle { get; private set; }

        /// <summary>From end 0 to end 1.</summary>
        public Vector2 Along { get; private set; }

        public Vector2 Hand(int end) => Middle + Along * (end == 1 ? _grip : -_grip);

        public int NearestEnd(Vector2 at) => (Hand(0) - at).sqrMagnitude <= (Hand(1) - at).sqrMagnitude ? 0 : 1;

        /// <summary>It lies here now.</summary>
        public void Put(Vector2 middle, Vector2 along)
        {
            Middle = middle;
            Along = along.normalized;
        }

        /// <summary>One pulls it by this end, and the other end trails.</summary>
        public void Drag(int end, Vector2 hand)
        {
            Vector2 trail = Hand(1 - end);
            Vector2 way = hand - trail;
            way = way.sqrMagnitude > 1e-4f ? way.normalized : (end == 1 ? Along : -Along);
            Middle = hand - way * _grip;
            Along = end == 1 ? way : -way;
        }

        /// <summary>Two carry it. False: they are too far apart, and it slips.</summary>
        public bool Carry(Vector2 hand0, Vector2 hand1, float slack)
        {
            Vector2 way = hand1 - hand0;
            if (way.magnitude > 2f * _grip + slack)
            {
                return false;
            }

            if (way.sqrMagnitude > 0.05f)
            {
                Along = way.normalized;
            }

            Middle = (hand0 + hand1) / 2f;
            return true;
        }
    }
}
