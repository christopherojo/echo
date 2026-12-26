using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>A ring that grows evenly from a point to its end, and is over there. Engine-free for tests.</summary>
    public sealed class RingSpread
    {
        /// <summary>Whoever stands this much higher or lower than the bell is out of it (m).</summary>
        public const float Headroom = 2.6f;

        readonly float _reach;
        readonly float _speed;

        public RingSpread(float reach, float speed)
        {
            _reach = Mathf.Max(0f, reach);
            _speed = Mathf.Max(0.1f, speed);
        }

        /// <summary>How far it has got (m).</summary>
        public float Radius { get; private set; }

        public bool IsOver => Radius >= _reach;

        public void Tick(float deltaTime) => Radius = Mathf.Min(_reach, Radius + _speed * deltaTime);

        /// <summary>Its edge has come as far as somebody there.</summary>
        /// <param name="offset">From the bell to them.</param>
        public bool Reaches(Vector3 offset) => Mathf.Abs(offset.y) <= Headroom && offset.x * offset.x + offset.z * offset.z <= Radius * Radius;
    }
}
