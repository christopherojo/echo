using System.Collections.Generic;
using Echo.Bosses;
using Echo.Session;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.World
{
    /// <summary>
    /// Pure visual storytelling landmark (zero text, never blocks movement): a walk-through echo monument or floating
    /// memory silhouette that gently intensifies and illuminates its surroundings whenever any living player approaches.
    /// </summary>
    public sealed class EchoVignette : MonoBehaviour
    {
        public enum VignetteKind
        {
            /// <summary>Rising violet memory pillar ringed by slowly orbiting shattered-crown fragments.</summary>
            ShatteredCrown,

            /// <summary>Forked twin echo arcs floating above a fractured crossing.</summary>
            SplitCrest,

            /// <summary>Warm-to-violet hearth flicker with a floating echo table silhouette and lone setting.</summary>
            EmptyTable,

            /// <summary>Hovering golden-violet shard beacon pulling the eye forward.</summary>
            CrownShard,
        }

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] VignetteKind _kind = VignetteKind.ShatteredCrown;
        [SerializeField, Min(0.5f)] float _triggerRadius = 6.5f;
        [SerializeField, Min(0.1f)] float _fadeSpeed = 2.4f;
        [SerializeField] Color _primaryColor = new Color(0.76f, 0.56f, 1f, 1f);
        [SerializeField] Color _secondaryColor = new Color(1f, 0.86f, 0.54f, 1f);
        [SerializeField, Min(0.5f)] float _lightReach = 8f;
        [SerializeField] SmallLight _light;
        [SerializeField] Material _memoryMaterial;

        const float AmbientIntensity = 0.22f;

        readonly List<Material> _runtimeMaterials = new List<Material>();
        Transform _visualRoot;
        Transform _spinner;
        Transform _pillar;
        Material _primaryMat;
        Material _accentMat;
        float _intensity = AmbientIntensity;
        bool _isNear;
        float _phase;

        public VignetteKind Kind => _kind;
        public float TriggerRadius => _triggerRadius;
        public float Intensity => _intensity;
        public bool IsActive => _isNear;

        void Awake()
        {
            _phase = (transform.position.x * 0.29f + transform.position.z * 0.17f) % (Mathf.PI * 2f);
            EnsureLight();
            BuildVisuals();
            ApplyVisualState();
        }

        void OnDestroy()
        {
            for (int i = 0; i < _runtimeMaterials.Count; i++)
            {
                if (_runtimeMaterials[i] != null)
                {
                    Destroy(_runtimeMaterials[i]);
                }
            }

            _runtimeMaterials.Clear();
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _isNear = HasNearbyPlayer();
            float target = _isNear ? 1f : AmbientIntensity;
            _intensity = Mathf.MoveTowards(_intensity, target, _fadeSpeed * Time.deltaTime);
            ApplyVisualState();
        }

        bool HasNearbyPlayer()
        {
            if (_joinManager == null || _joinManager.Players == null)
            {
                return false;
            }

            Vector3 origin = transform.position;
            float sqrRadius = _triggerRadius * _triggerRadius;
            return PartyFight.Anyone(_joinManager.Players, pos =>
            {
                float dx = pos.x - origin.x;
                float dz = pos.z - origin.z;
                return dx * dx + dz * dz <= sqrRadius;
            });
        }

        void EnsureLight()
        {
            if (_light != null)
            {
                return;
            }

            _light = GetComponentInChildren<SmallLight>();
            if (_light != null)
            {
                return;
            }

            var lightGo = new GameObject("Vignette Light");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = Vector3.up * 1.4f;
            _light = lightGo.AddComponent<SmallLight>();
        }

        void BuildVisuals()
        {
            _visualRoot = new GameObject("Vignette Visuals").transform;
            _visualRoot.SetParent(transform, false);

            _primaryMat = CreateMemoryMaterial(
                new Color(_primaryColor.r * 0.42f, _primaryColor.g * 0.28f, _primaryColor.b * 0.72f, 1f),
                _primaryColor,
                new Color(0.95f, 0.9f, 1f, 1f),
                0.42f);

            _accentMat = CreateMemoryMaterial(
                new Color(_secondaryColor.r * 0.55f, _secondaryColor.g * 0.4f, _secondaryColor.b * 0.28f, 1f),
                _secondaryColor,
                new Color(1f, 0.96f, 0.84f, 1f),
                0.56f);

            switch (_kind)
            {
                case VignetteKind.ShatteredCrown:
                    BuildShatteredCrown();
                    break;
                case VignetteKind.SplitCrest:
                    BuildSplitCrest();
                    break;
                case VignetteKind.EmptyTable:
                    BuildEmptyTable();
                    break;
                case VignetteKind.CrownShard:
                    BuildCrownShard();
                    break;
            }
        }

        void BuildShatteredCrown()
        {
            // Rising violet memory pillar above the landmark.
            _pillar = Piece(PrimitiveType.Cylinder, "Memory Pillar", _visualRoot, new Vector3(0f, 1.85f, 0f), new Vector3(0.42f, 1.85f, 0.42f), Quaternion.identity, _primaryMat);

            // Orbiting broken crown ring fragments.
            _spinner = new GameObject("Crown Ring").transform;
            _spinner.SetParent(_visualRoot, false);
            _spinner.localPosition = new Vector3(0f, 2.2f, 0f);
            const int fragments = 5;
            for (int i = 0; i < fragments; i++)
            {
                float angle = i * Mathf.PI * 2f / fragments;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * 1.35f, Mathf.Sin(i * 1.7f) * 0.22f, Mathf.Sin(angle) * 1.35f);
                Quaternion rot = Quaternion.Euler(14f, -angle * Mathf.Rad2Deg, 22f * (i % 2 == 0 ? 1f : -1f));
                Transform frag = Piece(PrimitiveType.Cube, $"Crown Fragment {i + 1}", _spinner, pos, new Vector3(0.18f, 0.62f, 0.46f), rot, i % 2 == 0 ? _accentMat : _primaryMat);
                AddDrift(frag, 0.14f, 1.15f + i * 0.1f, 2.4f);
            }
        }

        void BuildSplitCrest()
        {
            // Slender central echo spine + two parted wings echoing the fractured bridge fork.
            _pillar = Piece(PrimitiveType.Cylinder, "Fissure Spine", _visualRoot, new Vector3(0f, 1.6f, 0f), new Vector3(0.24f, 1.6f, 0.24f), Quaternion.identity, _primaryMat);
            _spinner = new GameObject("Split Wings").transform;
            _spinner.SetParent(_visualRoot, false);
            _spinner.localPosition = new Vector3(0f, 2.0f, 0f);
            for (int side = -1; side <= 1; side += 2)
            {
                Transform wing = Piece(PrimitiveType.Cube, side < 0 ? "West Crest" : "East Crest", _spinner,
                    new Vector3(side * 0.95f, 0.2f, 0f), new Vector3(0.24f, 1.35f, 0.55f),
                    Quaternion.Euler(0f, side * 18f, side * -26f), _primaryMat);
                AddDrift(wing, 0.16f, 1.05f, 2.8f);

                Transform tip = Piece(PrimitiveType.Cube, side < 0 ? "West Spark" : "East Spark", _spinner,
                    new Vector3(side * 1.45f, 0.85f, 0f), new Vector3(0.22f, 0.22f, 0.22f),
                    Quaternion.Euler(45f, 45f, 0f), _accentMat);
                AddDrift(tip, 0.2f, 1.45f, 4f);
            }
        }

        void BuildEmptyTable()
        {
            // Warm-to-violet memory table silhouette with one lone glowing setting hovering above.
            _pillar = Piece(PrimitiveType.Cube, "Table Echo", _visualRoot, new Vector3(0f, 0.82f, 0f), new Vector3(1.55f, 0.12f, 0.92f), Quaternion.identity, _primaryMat);
            AddDrift(_pillar, 0.05f, 0.85f, 0.8f);

            _spinner = new GameObject("Hearth Vessel").transform;
            _spinner.SetParent(_visualRoot, false);
            _spinner.localPosition = new Vector3(0f, 1.35f, 0f);
            Transform vessel = Piece(PrimitiveType.Sphere, "Hearth Core", _spinner, Vector3.zero, new Vector3(0.32f, 0.42f, 0.32f), Quaternion.identity, _accentMat);
            AddDrift(vessel, 0.12f, 1.55f, 1.5f);

            Transform halo = Piece(PrimitiveType.Cylinder, "Setting Ring", _spinner, new Vector3(0f, -0.35f, 0f), new Vector3(0.68f, 0.03f, 0.68f), Quaternion.identity, _accentMat);
            AddDrift(halo, 0.06f, 1.1f, 1f);
        }

        void BuildCrownShard()
        {
            // Hovering golden-violet shard beacon pulling attention forward.
            _pillar = Piece(PrimitiveType.Cylinder, "Beacon Beam", _visualRoot, new Vector3(0f, 2.0f, 0f), new Vector3(0.2f, 2.0f, 0.2f), Quaternion.identity, _primaryMat);
            _spinner = new GameObject("Shard Beacon").transform;
            _spinner.SetParent(_visualRoot, false);
            _spinner.localPosition = new Vector3(0f, 2.15f, 0f);
            Transform core = Piece(PrimitiveType.Cube, "Crown Shard", _spinner, Vector3.zero, new Vector3(0.36f, 0.72f, 0.36f), Quaternion.Euler(28f, 45f, 28f), _accentMat);
            AddDrift(core, 0.18f, 1.35f, 3.2f);

            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                Transform mote = Piece(PrimitiveType.Cube, $"Beacon Mote {i + 1}", _spinner,
                    new Vector3(Mathf.Cos(a) * 0.85f, -0.35f + i * 0.25f, Mathf.Sin(a) * 0.85f),
                    new Vector3(0.14f, 0.14f, 0.14f), Quaternion.Euler(45f, 45f, 0f), _primaryMat);
                AddDrift(mote, 0.22f, 1.6f + i * 0.15f, 4f);
            }
        }

        Transform Piece(PrimitiveType primitive, string pieceName, Transform parent, Vector3 localPos, Vector3 localScale, Quaternion localRot, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(primitive);
            go.name = pieceName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            return go.transform;
        }

        static void AddDrift(Transform target, float amplitude, float speed, float sway)
        {
            TangleDrift drift = target.gameObject.AddComponent<TangleDrift>();
            drift.Configure(amplitude, speed, sway);
        }

        Material CreateMemoryMaterial(Color deep, Color bright, Color rim, float alpha)
        {
            Material mat;
            if (_memoryMaterial != null)
            {
                mat = new Material(_memoryMaterial);
            }
            else
            {
                Shader shader = Shader.Find("Echo/Memory") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Sprites/Default");
                mat = new Material(shader);
            }

            if (mat.HasProperty("_Deep"))
            {
                mat.SetColor("_Deep", deep);
                mat.SetColor("_Bright", bright);
                mat.SetColor("_Rim", rim);
                mat.SetFloat("_RimStrength", 1.35f);
                mat.SetFloat("_Alpha", alpha);
                mat.SetFloat("_Fade", 1f);
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            else if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", new Color(bright.r, bright.g, bright.b, alpha));
            }

            _runtimeMaterials.Add(mat);
            return mat;
        }

        void ApplyVisualState()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.1f + _phase);
            float fade = Mathf.Lerp(0.32f, 1f, _intensity) * (0.9f + 0.1f * pulse);

            if (_primaryMat != null && _primaryMat.HasProperty("_Fade"))
            {
                _primaryMat.SetFloat("_Fade", fade);
                _primaryMat.SetFloat("_RimStrength", Mathf.Lerp(0.95f, 2.0f, _intensity));
            }

            if (_accentMat != null && _accentMat.HasProperty("_Fade"))
            {
                _accentMat.SetFloat("_Fade", Mathf.Clamp01(fade * 1.12f));
                _accentMat.SetFloat("_RimStrength", Mathf.Lerp(1.1f, 2.35f, _intensity));
                if (_kind == VignetteKind.EmptyTable)
                {
                    // Warm hearth amber shifting gently toward echo violet as players draw close.
                    Color warm = Color.Lerp(_secondaryColor, _primaryColor, 0.35f * (1f - _intensity) + 0.15f * pulse);
                    _accentMat.SetColor("_Bright", warm);
                }
            }

            if (_spinner != null)
            {
                float spinSpeed = _kind == VignetteKind.CrownShard ? 46f : _kind == VignetteKind.ShatteredCrown ? 24f : 12f;
                _spinner.Rotate(0f, spinSpeed * Mathf.Lerp(0.55f, 1.35f, _intensity) * Time.deltaTime, 0f, Space.Self);
            }

            if (_pillar != null && _kind != VignetteKind.EmptyTable)
            {
                float breath = 1f + 0.08f * pulse * _intensity;
                Vector3 scale = _pillar.localScale;
                float targetY = (_kind == VignetteKind.CrownShard ? 2.0f : _kind == VignetteKind.SplitCrest ? 1.6f : 1.85f)
                    * Mathf.Lerp(0.72f, 1.15f, _intensity) * breath;
                _pillar.localScale = new Vector3(scale.x, targetY, scale.z);
            }

            if (_light != null)
            {
                _light.Glow = Mathf.Lerp(0.25f, 1.35f, _intensity) * (0.92f + 0.08f * pulse);
            }
        }
    }
}
