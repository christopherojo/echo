using System;
using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Echo.World
{
    /// <summary>
    /// Keeps the players visible under the fixed high camera across ALL campaign stages: tall scenery (arches,
    /// aqueducts, roofs, walls, trees) between the camera and any player smoothly fades to semi-transparent (~0.28
    /// alpha via <c>_EchoFade</c> 4x4 Bayer screen-door dither on Echo shaders, or cached translucent material alpha
    /// blending on non-Echo shaders — NEVER abruptly popping invisible via <c>ShadowsOnly</c>).
    /// Auto-attaches to <see cref="Camera.main"/> from <see cref="Echo.UI.SceneFadeIn"/> when a scene lacks one.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraOccluderFade : MonoBehaviour
    {
        public const float OccludedAlpha = 0.28f;
        public const float FadeSpeed = 6.5f;

        static readonly int EchoFadeId = Shader.PropertyToID("_EchoFade");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int SurfaceId = Shader.PropertyToID("_Surface");
        static readonly int BlendId = Shader.PropertyToID("_Blend");
        static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
        static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
        static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");

        static readonly string[] AutoSkipTokens =
        {
            "ground", "floor", "terrain", "road", "path", "water", "lagoon", "river", "ocean", "sea", "tide",
            "lava", "slag", "sky", "mist", "fog", "haze", "cloud", "particle", "vfx", "fx", "debris", "shard",
            "player", "enemy", "boss", "checkpoint", "campfire", "crate", "barrel", "basket", "orb", "pickup",
            "ui", "canvas", "hud", "camera", "light", "shadow", "decals", "grass", "meadow", "snowfield",
        };

        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("Scenery whose tall renderers may hide a player. Empty = auto-discover tall static scenery in scene.")]
        [SerializeField] Transform[] _sceneryRoots = new Transform[0];

        [Tooltip("Only renderers at least this tall are faded (m).")]
        [SerializeField] float _minHeight = 1.6f;

        [Tooltip("Aim at the player's chest, this high above their feet (m).")]
        [SerializeField] float _aimHeight = 1.1f;

        [Tooltip("Pieces within this distance of the player are never hidden: the player stands among them (m).")]
        [SerializeField] float _nearPlayer = 1.2f;

        readonly List<Renderer> _candidates = new List<Renderer>();
        readonly Dictionary<Renderer, float> _fadeAlpha = new Dictionary<Renderer, float>();
        readonly Dictionary<Renderer, Material[]> _originalMaterials = new Dictionary<Renderer, Material[]>();
        readonly Dictionary<Material, Material> _transparentClones = new Dictionary<Material, Material>();
        readonly HashSet<Renderer> _hidden = new HashSet<Renderer>();
        readonly HashSet<Renderer> _hideNow = new HashSet<Renderer>();
        readonly List<Renderer> _activeList = new List<Renderer>();
        MaterialPropertyBlock _propertyBlock;
        bool _autoDiscovered;

        /// <summary>Renderers currently occluded/fading (for tests).</summary>
        public int HiddenCount => _hidden.Count;

        /// <summary>Number of tall scenery renderers tracked as occlusion candidates.</summary>
        public int CandidateCount => _candidates.Count;

        public bool IsHidden(Renderer renderer) => _hidden.Contains(renderer);

        /// <summary>Current opacity of <paramref name="renderer"/> in [OccludedAlpha..1.0].</summary>
        public float GetAlpha(Renderer renderer) =>
            renderer != null && _fadeAlpha.TryGetValue(renderer, out float alpha) ? alpha : 1f;

        /// <summary>
        /// Ensures the active scene's main camera has a <see cref="CameraOccluderFade"/> component.
        /// Existing authored instances keep their serialized scenery roots; newly attached instances automatically
        /// discover tall static scenery in the scene.
        /// </summary>
        public static CameraOccluderFade AttachToMainCamera()
        {
            Camera cam = Camera.main ?? FindAnyObjectByType<Camera>();
            if (cam == null)
            {
                return null;
            }

            if (cam.TryGetComponent(out CameraOccluderFade existing))
            {
                if (existing._joinManager == null)
                {
                    existing._joinManager = FindAnyObjectByType<PlayerJoinManager>();
                }

                return existing;
            }

            var fade = cam.gameObject.AddComponent<CameraOccluderFade>();
            fade._joinManager = FindAnyObjectByType<PlayerJoinManager>();
            fade.RebuildCandidates();
            return fade;
        }

        void Awake()
        {
            _propertyBlock = new MaterialPropertyBlock();
            if (_joinManager == null)
            {
                _joinManager = FindAnyObjectByType<PlayerJoinManager>();
            }

            RebuildCandidates();
        }

        void Start()
        {
            if (_joinManager == null)
            {
                _joinManager = FindAnyObjectByType<PlayerJoinManager>();
            }

            if (_candidates.Count == 0 && !_autoDiscovered)
            {
                RebuildCandidates();
            }
        }

        /// <summary>Re-scans <see cref="_sceneryRoots"/> (or auto-discovers tall static scenery when empty).</summary>
        public void RebuildCandidates()
        {
            _candidates.Clear();
            InteriorReveal[] reveals = FindObjectsByType<InteriorReveal>(FindObjectsSortMode.None);
            bool hasExplicitRoots = false;
            if (_sceneryRoots != null)
            {
                for (int i = 0; i < _sceneryRoots.Length; i++)
                {
                    Transform root = _sceneryRoots[i];
                    if (root == null)
                    {
                        continue;
                    }

                    hasExplicitRoots = true;
                    foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                    {
                        if (renderer is MeshRenderer && renderer.bounds.size.y >= _minHeight && !IsManagedBySemiTransparentReveal(reveals, renderer))
                        {
                            _candidates.Add(renderer);
                        }
                    }
                }
            }

            if (hasExplicitRoots)
            {
                return;
            }

            _autoDiscovered = true;
            Scene scene = gameObject.scene;
            if (!scene.IsValid())
            {
                return;
            }

            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                if (roots[r] == null)
                {
                    continue;
                }

                foreach (MeshRenderer mr in roots[r].GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (IsAutoDiscoverableOccluder(mr) && !IsManagedBySemiTransparentReveal(reveals, mr))
                    {
                        _candidates.Add(mr);
                    }
                }
            }
        }

        static bool IsManagedBySemiTransparentReveal(InteriorReveal[] reveals, Renderer renderer)
        {
            if (reveals == null || renderer == null)
            {
                return false;
            }

            for (int i = 0; i < reveals.Length; i++)
            {
                if (reveals[i] != null && reveals[i].ManagesSemiTransparent(renderer))
                {
                    return true;
                }
            }

            return false;
        }

        bool IsAutoDiscoverableOccluder(MeshRenderer mr)
        {
            if (mr == null || !mr.gameObject.activeInHierarchy)
            {
                return false;
            }

            Bounds b = mr.bounds;
            if (b.size.y < _minHeight)
            {
                return false;
            }

            // Skip huge broad terrain slabs whose footprint is mostly flat ground rather than vertical foreground cover.
            float horizSpan = Mathf.Max(b.size.x, b.size.z);
            if (horizSpan > 65f && b.size.y < horizSpan * 0.25f)
            {
                return false;
            }

            if (mr.GetComponentInParent<Rigidbody>() != null || mr.GetComponentInParent<CharacterController>() != null)
            {
                return false;
            }

            // Skip actors, checkpoints, breakables, moving platforms, and VFX helpers.
            Transform cur = mr.transform;
            while (cur != null)
            {
                if (HasAutoSkipToken(cur.name))
                {
                    return false;
                }

                MonoBehaviour[] scripts = cur.GetComponents<MonoBehaviour>();
                for (int i = 0; i < scripts.Length; i++)
                {
                    MonoBehaviour mb = scripts[i];
                    if (mb == null)
                    {
                        continue;
                    }

                    string ns = mb.GetType().Namespace ?? string.Empty;
                    if (ns.StartsWith("Echo.Player", StringComparison.Ordinal)
                        || ns.StartsWith("Echo.Enemies", StringComparison.Ordinal)
                        || ns.StartsWith("Echo.Bosses", StringComparison.Ordinal)
                        || ns.StartsWith("Echo.Vfx", StringComparison.Ordinal)
                        || ns.StartsWith("Echo.Level", StringComparison.Ordinal)
                        || mb is BreakableCrate
                        || mb is PartyLift
                        || mb is Hoist
                        || mb is Ropeway
                        || mb is Lagoon)
                    {
                        return false;
                    }
                }

                cur = cur.parent;
            }

            return true;
        }

        static bool HasAutoSkipToken(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            string lower = name.ToLowerInvariant();
            for (int i = 0; i < AutoSkipTokens.Length; i++)
            {
                if (lower.Contains(AutoSkipTokens[i]))
                {
                    return true;
                }
            }

            return false;
        }

        static bool IsManagedBySemiTransparentReveal(InteriorReveal[] reveals, Renderer renderer)
        {
            for (int i = 0; i < reveals.Length; i++)
            {
                if (reveals[i] != null && reveals[i].ManagesSemiTransparentRenderer(renderer))
                {
                    return true;
                }
            }

            return false;
        }

        void LateUpdate()
        {
            _hideNow.Clear();
            Vector3 eye = transform.position;
            if (_joinManager != null)
            {
                foreach (PlayerController player in _joinManager.Players)
                {
                    if (player != null)
                    {
                        Collect(eye, player.transform.position + Vector3.up * _aimHeight);
                    }
                }
            }

            StepFade(Time.unscaledDeltaTime > 0f ? Time.unscaledDeltaTime : Time.deltaTime);
        }

        /// <summary>
        /// Advances smooth fade interpolation toward <see cref="OccludedAlpha"/> for currently occluded renderers
        /// and back to 1.0 for cleared renderers. Exposed for deterministic EditMode tests.
        /// </summary>
        public void StepFade(float deltaTime, IEnumerable<Renderer> explicitOccluded = null)
        {
            if (_propertyBlock == null)
            {
                _propertyBlock = new MaterialPropertyBlock();
            }

            if (explicitOccluded != null)
            {
                _hideNow.Clear();
                foreach (Renderer r in explicitOccluded)
                {
                    if (r != null)
                    {
                        _hideNow.Add(r);
                    }
                }
            }

            float step = Mathf.Max(0f, deltaTime) * FadeSpeed;

            foreach (Renderer renderer in _hideNow)
            {
                if (renderer == null)
                {
                    continue;
                }

                _hidden.Add(renderer);
                if (!_fadeAlpha.ContainsKey(renderer))
                {
                    _fadeAlpha[renderer] = 1f;
                }
            }

            _activeList.Clear();
            foreach (Renderer r in _fadeAlpha.Keys)
            {
                _activeList.Add(r);
            }

            for (int i = 0; i < _activeList.Count; i++)
            {
                Renderer renderer = _activeList[i];
                if (renderer == null)
                {
                    _fadeAlpha.Remove(renderer);
                    _hidden.Remove(renderer);
                    _originalMaterials.Remove(renderer);
                    continue;
                }

                bool occluded = _hideNow.Contains(renderer);
                float target = occluded ? OccludedAlpha : 1f;
                float current = _fadeAlpha[renderer];
                float next = step > 0f ? Mathf.MoveTowards(current, target, step) : current;
                _fadeAlpha[renderer] = next;

                ApplyRendererFade(renderer, next);

                if (!occluded && next >= 0.999f)
                {
                    _fadeAlpha.Remove(renderer);
                    _hidden.Remove(renderer);
                    RestoreTransparentMaterials(renderer);
                }
                else if (!occluded)
                {
                    _hidden.Remove(renderer);
                }
            }
        }

        void ApplyRendererFade(Renderer renderer, float alpha)
        {
            if (SupportsEchoFade(renderer))
            {
                renderer.GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetFloat(EchoFadeId, alpha);
                renderer.SetPropertyBlock(_propertyBlock);
                return;
            }

            // Smooth alpha-blended fallback for non-Echo shaders (URP Lit/Unlit/etc.): NEVER flip to ShadowsOnly!
            if (alpha < 0.995f)
            {
                EnsureTransparentMaterials(renderer);
                Material[] activeMats = renderer.sharedMaterials;
                Color baseCol = Color.white;
                if (activeMats != null && activeMats.Length > 0 && activeMats[0] != null)
                {
                    if (activeMats[0].HasProperty(BaseColorId))
                    {
                        baseCol = activeMats[0].GetColor(BaseColorId);
                    }
                    else if (activeMats[0].HasProperty(ColorId))
                    {
                        baseCol = activeMats[0].GetColor(ColorId);
                    }
                }

                baseCol.a = alpha;
                renderer.GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(BaseColorId, baseCol);
                _propertyBlock.SetColor(ColorId, baseCol);
                renderer.SetPropertyBlock(_propertyBlock);
            }
            else
            {
                RestoreTransparentMaterials(renderer);
            }
        }

        void EnsureTransparentMaterials(Renderer renderer)
        {
            if (_originalMaterials.ContainsKey(renderer))
            {
                return;
            }

            Material[] originals = renderer.sharedMaterials;
            if (originals == null || originals.Length == 0)
            {
                return;
            }

            _originalMaterials[renderer] = originals;
            var swapped = new Material[originals.Length];
            for (int i = 0; i < originals.Length; i++)
            {
                swapped[i] = GetOrCreateTransparentClone(originals[i]);
            }

            renderer.sharedMaterials = swapped;
        }

        Material GetOrCreateTransparentClone(Material source)
        {
            if (source == null)
            {
                return null;
            }

            if (_transparentClones.TryGetValue(source, out Material cached) && cached != null)
            {
                return cached;
            }

            var clone = new Material(source)
            {
                name = $"{source.name}_OccluderFade",
                hideFlags = HideFlags.DontSave,
            };

            // Configure standard URP Lit/Unlit transparent blending cleanly.
            if (clone.HasProperty(SurfaceId))
            {
                clone.SetFloat(SurfaceId, 1f);
            }

            if (clone.HasProperty(BlendId))
            {
                clone.SetFloat(BlendId, 0f);
            }

            if (clone.HasProperty(SrcBlendId))
            {
                clone.SetFloat(SrcBlendId, (float)BlendMode.SrcAlpha);
            }

            if (clone.HasProperty(DstBlendId))
            {
                clone.SetFloat(DstBlendId, (float)BlendMode.OneMinusSrcAlpha);
            }

            if (clone.HasProperty(ZWriteId))
            {
                clone.SetFloat(ZWriteId, 0f);
            }

            clone.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            clone.SetOverrideTag("RenderType", "Transparent");
            clone.renderQueue = (int)RenderQueue.Transparent;

            _transparentClones[source] = clone;
            return clone;
        }

        void RestoreTransparentMaterials(Renderer renderer)
        {
            if (_originalMaterials.TryGetValue(renderer, out Material[] originals))
            {
                _originalMaterials.Remove(renderer);
                if (renderer != null)
                {
                    renderer.sharedMaterials = originals;
                    renderer.SetPropertyBlock(null);
                }
            }
        }

        static bool SupportsEchoFade(Renderer renderer)
        {
            Material[] mats = renderer.sharedMaterials;
            if (mats == null || mats.Length == 0)
            {
                return false;
            }

            bool any = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null)
                {
                    continue;
                }

                any = true;
                if (!mats[i].HasProperty(EchoFadeId))
                {
                    return false;
                }
            }

            return any;
        }

        void Collect(Vector3 eye, Vector3 target)
        {
            Vector3 toTarget = target - eye;
            float distance = toTarget.magnitude;
            if (distance < 0.01f)
            {
                return;
            }

            var ray = new Ray(eye, toTarget / distance);
            foreach (Renderer renderer in _candidates)
            {
                if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Bounds bounds = renderer.bounds;
                if (bounds.IntersectRay(ray, out float hit) && hit < distance - _nearPlayer
                    && bounds.SqrDistance(target) > _nearPlayer * _nearPlayer && IsAbove(bounds, target))
                {
                    _hideNow.Add(renderer);
                }
            }
        }

        /// <summary>Only pieces that rise above the player's chest can hide them.</summary>
        bool IsAbove(Bounds bounds, Vector3 target) => bounds.max.y > target.y + 0.3f;

        void OnDestroy()
        {
            if (_propertyBlock == null)
            {
                _propertyBlock = new MaterialPropertyBlock();
            }

            foreach (Renderer renderer in _fadeAlpha.Keys)
            {
                if (renderer == null)
                {
                    continue;
                }

                if (SupportsEchoFade(renderer))
                {
                    renderer.GetPropertyBlock(_propertyBlock);
                    _propertyBlock.SetFloat(EchoFadeId, 1f);
                    renderer.SetPropertyBlock(_propertyBlock);
                }

                RestoreTransparentMaterials(renderer);
            }

            foreach (Material clone in _transparentClones.Values)
            {
                if (clone != null)
                {
                    if (Application.isPlaying)
                    {
                        Destroy(clone);
                    }
                    else
                    {
                        DestroyImmediate(clone);
                    }
                }
            }

            _transparentClones.Clear();
            _originalMaterials.Clear();
            _fadeAlpha.Clear();
            _hidden.Clear();
        }
    }
}
