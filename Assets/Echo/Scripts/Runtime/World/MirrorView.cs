using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// What still water mirrors: this camera looks at the scene from under the water, as far below it as the players' camera
    /// is above, and Echo/Water shows the picture turned back on its surface.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(1000)] // after the shared camera has moved
    public sealed class MirrorView : MonoBehaviour
    {
        const float Clear = 0.04f;
        static readonly int MirrorId = Shader.PropertyToID("_EchoMirror");
        static readonly int MirrorOnId = Shader.PropertyToID("_EchoMirrorOn");

        [SerializeField] Camera _main;

        [Tooltip("The water's height.")]
        [SerializeField] float _level;

        [Tooltip("The picture's size as a share of the screen.")]
        [SerializeField, Range(0.1f, 1f)] float _detail = 0.5f;

        Camera _camera;
        RenderTexture _picture;

        /// <summary>The water's height (m).</summary>
        public float Level
        {
            get => _level;
            set => _level = value;
        }

        void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        void OnEnable() => Shader.SetGlobalFloat(MirrorOnId, 1f);

        void OnDisable()
        {
            Shader.SetGlobalFloat(MirrorOnId, 0f);
            _camera.targetTexture = null;
            if (_picture != null)
            {
                _picture.Release();
                Destroy(_picture);
            }
        }

        void LateUpdate()
        {
            Aim();
        }

        /// <summary>Puts the camera where the water sees the players' camera.</summary>
        public void Aim()
        {
            Fit();
            Transform eye = _main.transform;
            Vector3 at = eye.position, forward = eye.forward, up = eye.up;
            at.y = 2f * _level - at.y;
            forward.y = -forward.y;
            up.y = -up.y;
            transform.SetPositionAndRotation(at, Quaternion.LookRotation(forward, up));

            _camera.fieldOfView = _main.fieldOfView;
            _camera.nearClipPlane = _main.nearClipPlane;
            _camera.farClipPlane = _main.farClipPlane;
            _camera.backgroundColor = _main.backgroundColor;
            _camera.ResetProjectionMatrix();
            _camera.ResetCullingMatrix();
            _camera.cullingMatrix = _camera.projectionMatrix * _camera.worldToCameraMatrix;

            // Nothing under the water may stand in the way, nor the water itself: seen from below it would hide everything.
            Matrix4x4 toCamera = _camera.worldToCameraMatrix;
            Vector3 normal = toCamera.MultiplyVector(Vector3.up).normalized;
            Vector3 point = toCamera.MultiplyPoint(new Vector3(0f, _level + Clear, 0f));
            _camera.projectionMatrix = _camera.CalculateObliqueMatrix(new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(point, normal)));
        }

        void Fit()
        {
            int width = Mathf.Max(16, Mathf.RoundToInt(_main.pixelWidth * _detail)), height = Mathf.Max(16, Mathf.RoundToInt(_main.pixelHeight * _detail));
            if (_picture != null && _picture.width == width && _picture.height == height)
            {
                return;
            }

            if (_picture != null)
            {
                _camera.targetTexture = null;
                _picture.Release();
                Destroy(_picture);
            }

            _picture = new RenderTexture(width, height, 24) { name = "Mirror", filterMode = FilterMode.Bilinear };
            _camera.targetTexture = _picture;
            _camera.aspect = width / (float)height;
            Shader.SetGlobalTexture(MirrorId, _picture);
        }
    }
}
