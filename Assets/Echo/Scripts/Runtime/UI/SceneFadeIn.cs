using Echo.Audio;
using Echo.Vfx;
using Echo.World;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// Fades the scene up from black once, on load, straight into the gameplay view. It never blocks input: players can
    /// move on the first frame. A party arriving from another stage already has a picture fading over the scene.
    /// </summary>
    public sealed class SceneFadeIn : MonoBehaviour
    {
        [Tooltip("Seconds from black to clear (real time).")]
        [Min(0f)] [SerializeField] float _duration = 0.6f;

        Image _cover;
        float _elapsed;

        public bool IsDone => _cover == null || !_cover.enabled;

        void Awake()
        {
            _cover = new GameObject("Fade In", typeof(RectTransform)).AddComponent<Image>();
            _cover.transform.SetParent(transform, false);
            _cover.transform.SetAsLastSibling();
            _cover.raycastTarget = false;
            _cover.color = Color.black;
            var rect = (RectTransform)_cover.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            _cover.enabled = !Echo.World.StageTravel.IsTravelling;
            LowHealthVignette.Attach(transform);
            BiomeAtmosphereVfx.Attach(gameObject);
            SunShaftRig.Attach(gameObject);
            CombatImpactVfx.Attach(gameObject);
            AmbientBedRig.Attach(gameObject);
            CheckpointBeaconInstaller.Attach(gameObject);
            BreakableCrateInstaller.Attach(gameObject);
            CameraOccluderFade.AttachToMainCamera();
        }

        void Start()
        {
            CameraOccluderFade.AttachToMainCamera();
        }

        void Update()
        {
            if (!_cover.enabled)
            {
                return;
            }

            _elapsed += Time.unscaledDeltaTime;
            float alpha = _duration > 0f ? 1f - Mathf.Clamp01(_elapsed / _duration) : 0f;
            _cover.color = new Color(0f, 0f, 0f, alpha);
            _cover.enabled = alpha > 0f;
        }
    }
}
