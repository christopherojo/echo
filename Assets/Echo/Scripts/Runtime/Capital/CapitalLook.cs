using Unity.Cinemachine;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>A look of the camera's own, away from the players for a few seconds and back to them.</summary>
    [RequireComponent(typeof(CinemachineCamera))]
    public sealed class CapitalLook : MonoBehaviour
    {
        const int Above = 50, Below = -50;

        CinemachineCamera _camera;
        float _left;

        public bool IsLooking => _left > 0f;

        void Awake()
        {
            _camera = GetComponent<CinemachineCamera>();
            _camera.Priority = Below;
        }

        /// <param name="hold">With the way there, but without the way back (s).</param>
        public void Show(Vector3 from, Vector3 aim, float fieldOfView, float hold)
        {
            transform.SetPositionAndRotation(from, Quaternion.LookRotation(aim - from));
            LensSettings lens = _camera.Lens;
            lens.FieldOfView = fieldOfView;
            _camera.Lens = lens;
            _camera.PreviousStateIsValid = false;
            _camera.Priority = Above;
            _left = hold;
        }

        void Update()
        {
            if (_left > 0f)
            {
                _left -= Time.deltaTime;
                if (_left <= 0f)
                {
                    _camera.Priority = Below;
                }
            }
        }
    }
}
