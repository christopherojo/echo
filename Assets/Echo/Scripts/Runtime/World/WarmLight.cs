using Echo.Bosses;
using UnityEngine;

namespace Echo.World
{
    /// <summary>A flame or a lamp of the friend's: warm gold, dark until it is kindled, with its halo and its light on the ground.</summary>
    public sealed class WarmLight : MonoBehaviour
    {
        const float GrowTime = 0.6f;

        static readonly int AlbedoId = Shader.PropertyToID("_Albedo");
        static readonly Color Lit = new Color(2.2f, 1.45f, 0.58f), Out = new Color(0.3f, 0.26f, 0.42f), OnGround = new Color(2.6f, 1.45f, 0.5f);

        [Tooltip("The fire or the glass of the lamp.")]
        [SerializeField] Renderer[] _shows = new Renderer[0];

        [Tooltip("A fire: it dances, and isn't there until it burns.")]
        [SerializeField] Transform _fire;
        [SerializeField] bool _burnsFirst;
        [SerializeField, Min(0f)] float _reach = 7f;
        [SerializeField, Min(0f)] float _halo = 1.8f;

        [Tooltip("Echo/KeeperLight.")]
        [SerializeField] Material _light;

        MaterialPropertyBlock _block;
        MeshRenderer _glow;
        Material _glowMaterial;
        SmallLight _shines;
        Vector3 _size;
        float _burns;

        public bool Burns { get; private set; }

        /// <summary>How much higher than usual it burns, 0 to 1.</summary>
        public float Flare { get; set; }

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _glowMaterial = KeeperLight.Made(_light, 1, 0.3f, 0f, 0.12f);
            _glow = KeeperLight.Halo(transform, "Halo", _glowMaterial);
            _shines = new GameObject("Light").AddComponent<SmallLight>();
            _shines.transform.SetParent(transform, false);
            _shines.SetColor(OnGround);
            _shines.SetReach(_reach);
            _size = _fire != null ? _fire.localScale : Vector3.one;
            Burns = _burnsFirst;
            _burns = Burns ? 1f : 0f;
            Show();
        }

        void OnDestroy() => Destroy(_glowMaterial);

        public void Kindle() => Burns = true;

        public void PutOut() => Burns = false;

        // Late: the camera has moved, and the halo faces it.
        void LateUpdate()
        {
            _burns = Mathf.MoveTowards(_burns, Burns ? 1f : 0f, Time.deltaTime / GrowTime);
            Show();
        }

        void Show()
        {
            float burns = Mathf.SmoothStep(0f, 1f, _burns), more = 1f + 0.55f * Flare;
            if (_fire != null)
            {
                _fire.gameObject.SetActive(burns > 0.01f);
                FireSpot.Dance(_fire, _size * (burns * (1f + 0.3f * Flare)), transform.position.x * 0.37f);
            }

            _block.Clear();
            _block.SetColor(AlbedoId, Color.Lerp(Out, Lit * more, burns));
            foreach (Renderer shown in _shows)
            {
                shown.SetPropertyBlock(_block);
            }

            float breathes = 1f + 0.05f * Mathf.Sin(Time.time * 2.3f + transform.position.x);
            KeeperLight.FaceCamera(_glow.transform, transform.position, _halo * more);
            KeeperLight.Shine(_glow, _block, KeeperLight.Warm, KeeperLight.WarmPale, 0.7f * burns * more * breathes);
            _shines.Glow = 0.8f * burns * more;
        }
    }
}
