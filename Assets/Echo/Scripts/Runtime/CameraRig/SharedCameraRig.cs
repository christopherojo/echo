using Echo.Session;
using Unity.Cinemachine;
using UnityEngine;

namespace Echo.CameraRig
{
    /// <summary>
    /// Applies the shared camera's distance range and framing from <see cref="PartyConfig"/> every frame, so they can be
    /// tuned live. The camera never comes closer than the closest distance and pulls back up to the farthest one to keep
    /// every player in frame.
    /// </summary>
    public sealed class SharedCameraRig : MonoBehaviour
    {
        [SerializeField] PartyConfig _config;
        [SerializeField] CinemachineFollow _follow;
        [SerializeField] CinemachineGroupFraming _framing;

        [Tooltip("This scene's own closest distance (m); 0 keeps the Party value.")]
        [SerializeField, Min(0f)] float _closestOverride;

        Vector2 _centerOffset, _tight;
        float _tightened;

        /// <summary>
        /// A scene's own framing, without changing the shared Party asset: a closest distance (0 keeps the Party value)
        /// and where the group sits in the frame (Cinemachine's group CenterOffset; 0 is the middle, 1 the edge).
        /// </summary>
        public void SetSceneFraming(float closestDistance, Vector2 centerOffset)
        {
            _closestOverride = closestDistance;
            _centerOffset = centerOffset;
            Apply();
        }

        public Vector2 CenterOffset => _centerOffset;

        /// <summary>Somebody huge is in the picture: the group fills so much of it, from no further away than this. Share 0 is the Party's own again.</summary>
        public void Tighten(float framingSize, float farthest, float share)
        {
            _tight = new Vector2(framingSize, farthest);
            _tightened = share;
            Apply();
        }

        /// <summary>The party has been put somewhere else: be there at once instead of travelling the distance.</summary>
        public void Cut() => GetComponent<CinemachineVirtualCameraBase>().PreviousStateIsValid = false;

        /// <summary>The closest distance in use (m).</summary>
        public float Closest => _closestOverride > 0f ? _closestOverride : _config.CameraClosestDistance;

        void OnEnable()
        {
            Apply();
        }

        void LateUpdate()
        {
            Apply();
        }

        /// <summary>
        /// Group framing dolly range for a closest/farthest distance pair. Cinemachine moves the camera along its forward
        /// axis by the dolly amount, so negative values pull back (despite its tooltip saying the opposite).
        /// </summary>
        public static Vector2 DollyRangeFor(float closest, float farthest)
        {
            return new Vector2(-(Mathf.Max(closest, farthest) - closest), 0f);
        }

        void Apply()
        {
            if (_config == null || _follow == null || _framing == null)
            {
                return;
            }

            float closest = Closest;
            float farthest = Mathf.Max(closest, Mathf.Lerp(_config.CameraFarthestDistance, _tight.y, _tightened));

            // Nothing aims the camera (only a CameraOverlook tilts it), so "back" is simply its reverse forward.
            _follow.FollowOffset = -transform.forward * closest;

            _framing.DollyRange = DollyRangeFor(closest, farthest);
            _framing.FramingSize = Mathf.Lerp(_config.CameraFramingSize, _tight.x, _tightened);
            _framing.CenterOffset = _centerOffset;
        }
    }
}
