using UnityEngine;

namespace Echo.Greenwood
{
    /// <summary>The mill's wheel, turning on its axle.</summary>
    public sealed class Waterwheel : MonoBehaviour
    {
        [Tooltip("The axle, in the wheel's own space.")]
        [SerializeField] Vector3 _axle = Vector3.right;

        [Tooltip("Degrees per second.")]
        [SerializeField] float _speed = 26f;

        /// <summary>How far it has turned (degrees).</summary>
        public float Turned { get; private set; }

        void Update()
        {
            float turn = _speed * Time.deltaTime;
            Turned += Mathf.Abs(turn);
            transform.Rotate(_axle, turn, Space.Self);
        }
    }
}
