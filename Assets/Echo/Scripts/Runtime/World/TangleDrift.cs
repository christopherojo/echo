using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Gentle ethereal float/sway for tangled-zone drift pieces, rising water, and conflicting memory architecture so
    /// the First Tangle feels actively leaked into the present rather than frozen in place.
    /// </summary>
    public sealed class TangleDrift : MonoBehaviour
    {
        [SerializeField] float _amplitude = 0.14f;
        [SerializeField] float _speed = 1.15f;
        [SerializeField] float _swayDegrees = 1.8f;

        Vector3 _origin;
        Quaternion _rest;
        float _phase;

        public void Configure(float amplitude, float speed, float swayDegrees)
        {
            _amplitude = amplitude;
            _speed = speed;
            _swayDegrees = swayDegrees;
        }

        void Awake()
        {
            _origin = transform.localPosition;
            _rest = transform.localRotation;
            _phase = (transform.position.x * 0.37f + transform.position.z * 0.23f) % (Mathf.PI * 2f);
        }

        void Update()
        {
            float t = Time.time * _speed + _phase;
            transform.localPosition = _origin + Vector3.up * (Mathf.Sin(t) * _amplitude);
            if (_swayDegrees > 0.01f)
            {
                transform.localRotation = _rest * Quaternion.Euler(Mathf.Sin(t * 0.7f) * _swayDegrees, 0f, Mathf.Cos(t * 0.55f) * _swayDegrees);
            }
        }
    }
}
