using Echo.Session;
using UnityEngine;

namespace Echo.CameraRig
{
    /// <summary>
    /// Shakes the shared camera on heavy impacts with omnidirectional noise, directional strike impulses and subtle
    /// micro-FOV punches. Runs after Cinemachine places the camera for the frame and caps combined intensity so 2-player
    /// co-op stays readable and comfortable.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class CameraShake : MonoBehaviour
    {
        public const float ImpulseDuration = 0.16f;
        public const float FovPunchDuration = 0.22f;
        public const float MaxFovPunch = 2.5f;
        public const float MaxImpulseStrength = 1f;
        public const float ImpulseDistanceScale = 0.9f;
        public const float MaxCombinedOffsetScale = 1.25f;

        [SerializeField] PartyConfig _config;

        static float _amount;
        static Vector3 _impulseVector;
        static float _impulseTimer;
        static float _fovStart;
        static float _fovTimer;

        Camera _camera;
        Vector3 _lastBasePosition;
        Vector3 _lastAppliedPositionOffset;
        bool _hasAppliedPosition;
        float _lastBaseFov;
        float _lastAppliedFovOffset;

        /// <summary>How shaken the camera is from omnidirectional noise, 0 to 1.</summary>
        public static float Amount => _amount;

        /// <summary>Current directional impulse magnitude after decay, 0 to 1.</summary>
        public static float ImpulseAmount =>
            _impulseTimer > 0f ? EvaluateImpulseVector(_impulseVector, ImpulseDuration - _impulseTimer, ImpulseDuration).magnitude : 0f;

        /// <summary>Current directional impulse vector after decay.</summary>
        public static Vector3 CurrentImpulseVector =>
            _impulseTimer > 0f ? EvaluateImpulseVector(_impulseVector, ImpulseDuration - _impulseTimer, ImpulseDuration) : Vector3.zero;

        /// <summary>Current micro-FOV offset in degrees, clamped to [-2.5, +2.5].</summary>
        public static float CurrentFovOffset =>
            _fovTimer > 0f ? EvaluateFovSpring(_fovStart, FovPunchDuration - _fovTimer, FovPunchDuration) : 0f;

        /// <param name="strength">0 to 1. Overlapping impacts keep the strongest rather than adding up.</param>
        public static void Add(float strength)
        {
            _amount = Mathf.Clamp01(Mathf.Max(_amount, strength));
        }

        /// <summary>
        /// Adds a directional strike kick along <paramref name="worldDirection"/> that decays cleanly over
        /// <see cref="ImpulseDuration"/> seconds. Overlapping kicks combine smoothly and cap at <see cref="MaxImpulseStrength"/>.
        /// </summary>
        public static void AddImpulse(Vector3 worldDirection, float strength)
        {
            if (strength <= 0f || worldDirection.sqrMagnitude < 1e-6f)
            {
                return;
            }

            Vector3 current = CurrentImpulseVector;
            Vector3 added = worldDirection.normalized * Mathf.Clamp01(strength);
            _impulseVector = Vector3.ClampMagnitude(current + added, MaxImpulseStrength);
            _impulseTimer = ImpulseDuration;
        }

        /// <summary>
        /// Applies a subtle micro-FOV kick in degrees, clamped to [-<see cref="MaxFovPunch"/>, +<see cref="MaxFovPunch"/>],
        /// springing cleanly back over <see cref="FovPunchDuration"/> seconds.
        /// </summary>
        public static void PunchFov(float deltaDegrees)
        {
            if (Mathf.Approximately(deltaDegrees, 0f))
            {
                return;
            }

            float combined = ClampFovPunch(CurrentFovOffset + deltaDegrees);
            _fovStart = combined;
            _fovTimer = Mathf.Approximately(combined, 0f) ? 0f : FovPunchDuration;
        }

        /// <summary>Clears all active shake, directional impulse and FOV punch state.</summary>
        public static void ResetState()
        {
            _amount = 0f;
            _impulseVector = Vector3.zero;
            _impulseTimer = 0f;
            _fovStart = 0f;
            _fovTimer = 0f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnLoad()
        {
            ResetState();
        }

        void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        void OnEnable()
        {
            if (_camera == null)
            {
                _camera = GetComponent<Camera>();
            }

            ResetState();
            _hasAppliedPosition = false;
            _lastAppliedPositionOffset = Vector3.zero;
            _lastAppliedFovOffset = 0f;
        }

        void OnDisable()
        {
            RestorePositionIfUnchanged();
            RestoreFovIfUnchanged();
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            bool hasShake = _amount > 0f || _impulseTimer > 0f;
            bool hasFov = _fovTimer > 0f;

            if (!hasShake && !hasFov)
            {
                RestorePositionIfUnchanged();
                RestoreFovIfUnchanged();
                return;
            }

            if (hasShake && _config != null && dt > 0f)
            {
                RestorePositionIfUnchanged();
                _lastBasePosition = transform.position;

                Vector3 noiseOffset = Vector3.zero;
                if (_amount > 0f)
                {
                    Vector2 offset2D = Offset(_amount, Time.time, _config.CameraShakeDistance);
                    noiseOffset = transform.right * offset2D.x + transform.up * offset2D.y;
                    _amount = Mathf.Max(0f, _amount - dt / Mathf.Max(0.01f, _config.CameraShakeTime));
                }

                Vector3 impulseOffset = Vector3.zero;
                if (_impulseTimer > 0f)
                {
                    Vector3 currentImpulse = CurrentImpulseVector;
                    impulseOffset = currentImpulse * (_config.CameraShakeDistance * ImpulseDistanceScale);
                    _impulseTimer = Mathf.Max(0f, _impulseTimer - dt);
                    if (_impulseTimer <= 0f)
                    {
                        _impulseVector = Vector3.zero;
                    }
                }

                float maxMagnitude = _config.CameraShakeDistance * MaxCombinedOffsetScale;
                Vector3 combined = CombineOffsets(noiseOffset, impulseOffset, maxMagnitude) * Menus.SettingsService.Current.ShakeShare;
                transform.position = _lastBasePosition + combined;
                _lastAppliedPositionOffset = combined;
                _hasAppliedPosition = combined.sqrMagnitude > 0f;
            }
            else if (!hasShake)
            {
                RestorePositionIfUnchanged();
            }

            if (hasFov && _camera != null && dt > 0f)
            {
                RestoreFovIfUnchanged();
                _lastBaseFov = _camera.fieldOfView;
                float fovOffset = CurrentFovOffset * Menus.SettingsService.Current.ShakeShare;
                _camera.fieldOfView = _lastBaseFov + fovOffset;
                _lastAppliedFovOffset = fovOffset;

                _fovTimer = Mathf.Max(0f, _fovTimer - dt);
                if (_fovTimer <= 0f)
                {
                    _fovStart = 0f;
                }
            }
            else if (!hasFov)
            {
                RestoreFovIfUnchanged();
            }
        }

        void RestorePositionIfUnchanged()
        {
            if (!_hasAppliedPosition)
            {
                return;
            }

            Vector3 expected = _lastBasePosition + _lastAppliedPositionOffset;
            if ((transform.position - expected).sqrMagnitude < 1e-6f)
            {
                transform.position = _lastBasePosition;
            }

            _hasAppliedPosition = false;
            _lastAppliedPositionOffset = Vector3.zero;
        }

        void RestoreFovIfUnchanged()
        {
            if (_camera == null || Mathf.Approximately(_lastAppliedFovOffset, 0f))
            {
                _lastAppliedFovOffset = 0f;
                return;
            }

            float expected = _lastBaseFov + _lastAppliedFovOffset;
            if (Mathf.Abs(_camera.fieldOfView - expected) < 0.001f)
            {
                _camera.fieldOfView = _lastBaseFov;
            }

            _lastAppliedFovOffset = 0f;
        }

        /// <summary>Squared, so it dies away softly; smooth noise, so it never buzzes.</summary>
        public static Vector2 Offset(float amount, float time, float distance)
        {
            float reach = amount * amount * distance;
            return new Vector2(Mathf.PerlinNoise(time * 24f, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, time * 24f) - 0.5f) * (2f * reach);
        }

        /// <summary>Evaluates a directional impulse vector with smooth quadratic decay over <paramref name="duration"/>.</summary>
        public static Vector3 EvaluateImpulseVector(Vector3 initialVector, float elapsed, float duration)
        {
            if (duration <= 0f)
            {
                return Vector3.zero;
            }

            float remaining = 1f - Mathf.Clamp01(elapsed / duration);
            return initialVector * (remaining * remaining);
        }

        /// <summary>Combines noise and directional offsets while capping total magnitude for co-op comfort.</summary>
        public static Vector3 CombineOffsets(Vector3 noiseOffset, Vector3 impulseOffset, float maxMagnitude)
        {
            return Vector3.ClampMagnitude(noiseOffset + impulseOffset, Mathf.Max(0f, maxMagnitude));
        }

        /// <summary>Clamps a micro-FOV punch to [-<see cref="MaxFovPunch"/>, +<see cref="MaxFovPunch"/>].</summary>
        public static float ClampFovPunch(float deltaDegrees)
        {
            return Mathf.Clamp(deltaDegrees, -MaxFovPunch, MaxFovPunch);
        }

        /// <summary>Springs a micro-FOV punch smoothly back to 0 over <paramref name="duration"/>.</summary>
        public static float EvaluateFovSpring(float startDegrees, float elapsed, float duration)
        {
            if (duration <= 0f)
            {
                return 0f;
            }

            float remaining = 1f - Mathf.Clamp01(elapsed / duration);
            return ClampFovPunch(startDegrees) * (remaining * remaining);
        }
    }
}
