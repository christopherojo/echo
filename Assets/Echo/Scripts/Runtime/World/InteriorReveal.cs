using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.World
{
    /// <summary>
    /// Reveals the inside of an open building whenever any player steps inside. Supports either legacy shadow-only
    /// hiding or smooth semi-transparent wall/roof alpha fading (<see cref="_semiTransparentFade"/>) so geometry
    /// never abruptly pops in or out (PT-12 / PT-16).
    /// </summary>
    public sealed class InteriorReveal : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int AlbedoId = Shader.PropertyToID("_Albedo");
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        static readonly int FadeId = Shader.PropertyToID("_Fade");
        static readonly int EchoFadeId = Shader.PropertyToID("_EchoFade");

        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("Interior area, world space (y is ignored).")]
        [SerializeField] Bounds _interior;

        [Tooltip("Further areas that count as inside, for a place that isn't one rectangle.")]
        [SerializeField] Bounds[] _more = new Bounds[0];

        [SerializeField] Renderer[] _hideWhileInside = new Renderer[0];

        [Tooltip("When enabled, smoothly fades walls and roofs semi-transparent instead of snapping to ShadowsOnly.")]
        [SerializeField] bool _semiTransparentFade;

        [Tooltip("Target alpha when a player is inside (semi-transparent mode).")]
        [SerializeField, Range(0.05f, 0.6f)] float _fadedAlpha = 0.22f;

        [Tooltip("Alpha transition speed per second (semi-transparent mode).")]
        [SerializeField, Min(0.5f)] float _fadeSpeed = 5.5f;

        ShadowCastingMode[] _originalShadows;
        Material[][] _originalMaterials;
        Material[][] _fadeMaterials;
        Color[][] _baseColors;
        bool[] _supportsEchoFade;
        MaterialPropertyBlock _mpb;
        readonly List<Material> _ownedMaterials = new List<Material>();
        bool _usingFadeMaterials;
        float _currentAlpha = 1f;

        public bool AnyoneInside { get; private set; }
        public bool UsesSemiTransparentFade => _semiTransparentFade;
        public float CurrentAlpha => _currentAlpha;
        public Bounds InteriorBounds => _interior;

        /// <summary>True when this component manages smooth semi-transparent fading for <paramref name="renderer"/>.</summary>
        public bool ManagesSemiTransparentRenderer(Renderer renderer)
        {
            if (!_semiTransparentFade || renderer == null || _hideWhileInside == null)
            {
                return false;
            }

            for (int i = 0; i < _hideWhileInside.Length; i++)
            {
                if (_hideWhileInside[i] == renderer)
                {
                    return true;
                }
            }

            return false;
        }

        void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _originalShadows = new ShadowCastingMode[_hideWhileInside.Length];
            _originalMaterials = new Material[_hideWhileInside.Length][];
            _supportsEchoFade = new bool[_hideWhileInside.Length];
            for (int i = 0; i < _hideWhileInside.Length; i++)
            {
                Renderer r = _hideWhileInside[i];
                _originalShadows[i] = r != null ? r.shadowCastingMode : ShadowCastingMode.On;
                _originalMaterials[i] = r != null ? r.sharedMaterials : null;
                _supportsEchoFade[i] = AllMaterialsSupportEchoFade(_originalMaterials[i]);
            }
        }

        static bool AllMaterialsSupportEchoFade(Material[] mats)
        {
            if (mats == null || mats.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null || !mats[i].HasProperty(EchoFadeId))
                {
                    return false;
                }
            }

            return true;
        }

        void OnDestroy()
        {
            for (int i = 0; i < _ownedMaterials.Count; i++)
            {
                if (_ownedMaterials[i] != null)
                {
                    Destroy(_ownedMaterials[i]);
                }
            }

            _ownedMaterials.Clear();
        }

        void Update()
        {
            bool inside = false;
            if (_joinManager != null)
            {
                foreach (PlayerController player in _joinManager.Players)
                {
                    if (player == null)
                    {
                        continue;
                    }

                    inside |= IsInside(player.transform.position);
                }
            }

            if (_semiTransparentFade)
            {
                AnyoneInside = inside;
                UpdateSemiTransparentFade(inside, Time.deltaTime);
                return;
            }

            if (inside == AnyoneInside)
            {
                return;
            }

            AnyoneInside = inside;
            for (int i = 0; i < _hideWhileInside.Length; i++)
            {
                if (_hideWhileInside[i] != null)
                {
                    _hideWhileInside[i].shadowCastingMode = inside ? ShadowCastingMode.ShadowsOnly : _originalShadows[i];
                }
            }
        }

        void UpdateSemiTransparentFade(bool inside, float deltaTime)
        {
            float target = inside ? _fadedAlpha : 1f;
            float next = deltaTime > 0f
                ? Mathf.MoveTowards(_currentAlpha, target, _fadeSpeed * deltaTime)
                : _currentAlpha;

            if (Mathf.Approximately(next, _currentAlpha) && (_usingFadeMaterials == (next < 0.995f)))
            {
                return;
            }

            _currentAlpha = next;
            if (_currentAlpha >= 0.995f)
            {
                ClearEchoFadeBlocks();
                RestoreOpaqueMaterials();
                return;
            }

            EnsureFadeMaterials();
            if (!_usingFadeMaterials)
            {
                _usingFadeMaterials = true;
                for (int i = 0; i < _hideWhileInside.Length; i++)
                {
                    Renderer r = _hideWhileInside[i];
                    if (r != null && !_supportsEchoFade[i] && _fadeMaterials[i] != null)
                    {
                        r.sharedMaterials = _fadeMaterials[i];
                    }
                }
            }

            for (int i = 0; i < _hideWhileInside.Length; i++)
            {
                Renderer r = _hideWhileInside[i];
                if (r == null)
                {
                    continue;
                }

                // Prefer crisp shader-native _EchoFade Bayer dither when available (PT-12/PT-16).
                if (_supportsEchoFade[i])
                {
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetFloat(EchoFadeId, _currentAlpha);
                    r.SetPropertyBlock(_mpb);
                    continue;
                }

                Material[] mats = _fadeMaterials[i];
                Color[] colors = _baseColors[i];
                if (mats == null || colors == null)
                {
                    continue;
                }

                for (int j = 0; j < mats.Length; j++)
                {
                    Material m = mats[j];
                    if (m == null)
                    {
                        continue;
                    }

                    if (m.HasProperty(FadeId))
                    {
                        m.SetFloat(FadeId, _currentAlpha);
                    }
                    else if (m.HasProperty(BaseColorId))
                    {
                        Color c = colors[j];
                        c.a = colors[j].a * _currentAlpha;
                        m.SetColor(BaseColorId, c);
                    }
                    else if (m.HasProperty(ColorId))
                    {
                        Color c = colors[j];
                        c.a = colors[j].a * _currentAlpha;
                        m.SetColor(ColorId, c);
                    }
                }
            }
        }

        void ClearEchoFadeBlocks()
        {
            for (int i = 0; i < _hideWhileInside.Length; i++)
            {
                Renderer r = _hideWhileInside[i];
                if (r != null && _supportsEchoFade[i])
                {
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetFloat(EchoFadeId, 1f);
                    r.SetPropertyBlock(_mpb);
                }
            }
        }

        void RestoreOpaqueMaterials()
        {
            if (!_usingFadeMaterials)
            {
                return;
            }

            _usingFadeMaterials = false;
            for (int i = 0; i < _hideWhileInside.Length; i++)
            {
                Renderer r = _hideWhileInside[i];
                if (r != null && _originalMaterials[i] != null)
                {
                    r.sharedMaterials = _originalMaterials[i];
                }
            }
        }

        void EnsureFadeMaterials()
        {
            if (_fadeMaterials != null)
            {
                return;
            }

            Shader transparentLit = Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Sprites/Default");

            _fadeMaterials = new Material[_hideWhileInside.Length][];
            _baseColors = new Color[_hideWhileInside.Length][];

            for (int i = 0; i < _hideWhileInside.Length; i++)
            {
                Material[] src = _originalMaterials[i];
                if (src == null)
                {
                    continue;
                }

                var clones = new Material[src.Length];
                var colors = new Color[src.Length];
                for (int j = 0; j < src.Length; j++)
                {
                    Material original = src[j];
                    if (original == null)
                    {
                        continue;
                    }

                    Material clone;
                    if (original.HasProperty(FadeId) && original.HasProperty(AlphaId))
                    {
                        clone = new Material(original) { name = original.name + " (InteriorFade)", hideFlags = HideFlags.DontSave };
                        colors[j] = Color.white;
                    }
                    else
                    {
                        Color tint = original.HasProperty(AlbedoId) ? original.GetColor(AlbedoId)
                            : original.HasProperty(BaseColorId) ? original.GetColor(BaseColorId)
                            : original.HasProperty(ColorId) ? original.GetColor(ColorId)
                            : new Color(0.8f, 0.78f, 0.82f, 1f);
                        tint.a = 1f;
                        colors[j] = tint;

                        clone = new Material(transparentLit)
                        {
                            name = original.name + " (InteriorFade)",
                            hideFlags = HideFlags.DontSave,
                        };
                        if (clone.HasProperty(BaseColorId))
                        {
                            clone.SetColor(BaseColorId, tint);
                        }

                        if (clone.HasProperty("_Smoothness"))
                        {
                            clone.SetFloat("_Smoothness", 0.08f);
                        }

                        if (clone.HasProperty("_Surface"))
                        {
                            clone.SetFloat("_Surface", 1f);
                        }

                        if (clone.HasProperty("_Blend"))
                        {
                            clone.SetFloat("_Blend", 0f);
                        }

                        if (clone.HasProperty("_SrcBlend"))
                        {
                            clone.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                        }

                        if (clone.HasProperty("_DstBlend"))
                        {
                            clone.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                        }

                        if (clone.HasProperty("_ZWrite"))
                        {
                            clone.SetFloat("_ZWrite", 0f);
                        }

                        clone.SetOverrideTag("RenderType", "Transparent");
                        clone.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                        clone.renderQueue = (int)RenderQueue.Transparent;
                    }

                    clones[j] = clone;
                    _ownedMaterials.Add(clone);
                }

                _fadeMaterials[i] = clones;
                _baseColors[i] = colors;
            }
        }

        bool IsInside(Vector3 position)
        {
            bool inside = Covers(_interior, position);
            foreach (Bounds area in _more)
            {
                inside |= Covers(area, position);
            }

            return inside;
        }

        static bool Covers(Bounds area, Vector3 position) =>
            position.x >= area.min.x && position.x <= area.max.x && position.z >= area.min.z && position.z <= area.max.z;
    }
}
