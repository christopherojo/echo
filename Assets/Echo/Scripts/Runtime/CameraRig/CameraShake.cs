using Echo.Session;
using UnityEngine;

namespace Echo.CameraRig
{
    /// <summary>
    /// Shakes the shared camera on heavy impacts. It moves the rendered camera after Cinemachine has placed it for the
    /// frame, so it never disturbs the framing. One per scene, shared by the party like the camera itself.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class CameraShake : MonoBehaviour
    {
        [SerializeField] PartyConfig _config;

        static float _amount;

        /// <summary>How shaken the camera is, 0 to 1.</summary>
        public static float Amount => _amount;

        /// <param name="strength">0 to 1. Overlapping impacts keep the strongest rather than adding up.</param>
        public static void Add(float strength)
        {
            _amount = Mathf.Clamp01(Mathf.Max(_amount, strength));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnLoad()
        {
            _amount = 0f;
        }

        void OnEnable()
        {
            _amount = 0f;
        }

        void LateUpdate()
        {
            if (_amount <= 0f || _config == null || Time.deltaTime <= 0f)
            {
                return;
            }

            Vector2 offset = Offset(_amount, Time.time, _config.CameraShakeDistance);
            transform.position += transform.right * offset.x + transform.up * offset.y;
            _amount = Mathf.Max(0f, _amount - Time.deltaTime / Mathf.Max(0.01f, _config.CameraShakeTime));
        }

        /// <summary>Squared, so it dies away softly; smooth noise, so it never buzzes.</summary>
        public static Vector2 Offset(float amount, float time, float distance)
        {
            float reach = amount * amount * distance;
            return new Vector2(Mathf.PerlinNoise(time * 24f, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, time * 24f) - 0.5f) * (2f * reach);
        }
    }
}
