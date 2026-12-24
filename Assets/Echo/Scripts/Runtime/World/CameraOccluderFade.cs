using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.World
{
    /// <summary>
    /// Keeps the players visible under the fixed high camera: tall scenery (arches, aqueducts, roofs, trees) that stands
    /// between the camera and a player smoothly fades to semi-transparent (~0.28 alpha via <c>_EchoFade</c> screen-door
    /// dither on <c>Echo/Toon</c> materials, never abruptly popping invisible) until the line is clear again. Only the
    /// listed scenery roots are considered; floors and short pieces never are. Purely visual: no colliders change.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraOccluderFade : MonoBehaviour
    {
        public const float OccludedAlpha = 0.28f;
        public const float FadeSpeed = 6.5f;

        static readonly int EchoFadeId = Shader.PropertyToID("_EchoFade");

        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("Scenery whose tall renderers may hide a player.")]
        [SerializeField] Transform[] _sceneryRoots = new Transform[0];

        [Tooltip("Only renderers at least this tall are faded (m).")]
        [SerializeField] float _minHeight = 1.6f;

        [Tooltip("Aim at the player's chest, this high above their feet (m).")]
        [SerializeField] float _aimHeight = 1.1f;

        [Tooltip("Pieces within this distance of the player are never hidden: the player stands among them (m).")]
        [SerializeField] float _nearPlayer = 1.2f;

        readonly List<Renderer> _candidates = new List<Renderer>();
        readonly Dictionary<Renderer, float> _fadeAlpha = new Dictionary<Renderer, float>();
        readonly Dictionary<Renderer, ShadowCastingMode> _fallbackOriginal = new Dictionary<Renderer, ShadowCastingMode>();
        readonly HashSet<Renderer> _hidden = new HashSet<Renderer>();
        readonly HashSet<Renderer> _hideNow = new HashSet<Renderer>();
        readonly List<Renderer> _activeList = new List<Renderer>();
        MaterialPropertyBlock _propertyBlock;

        /// <summary>Renderers currently occluded/fading (for tests).</summary>
        public int HiddenCount => _hidden.Count;

        public bool IsHidden(Renderer renderer) => _hidden.Contains(renderer);

        /// <summary>Current opacity of <paramref name="renderer"/> in [OccludedAlpha..1.0].</summary>
        public float GetAlpha(Renderer renderer) =>
            renderer != null && _fadeAlpha.TryGetValue(renderer, out float alpha) ? alpha : 1f;

        void Awake()
        {
            _propertyBlock = new MaterialPropertyBlock();
            RebuildCandidates();
        }

        /// <summary>Re-scans <see cref="_sceneryRoots"/> for tall mesh renderers (also callable by tests).</summary>
        public void RebuildCandidates()
        {
            _candidates.Clear();
            if (_sceneryRoots == null)
            {
                return;
            }

            foreach (Transform root in _sceneryRoots)
            {
                if (root == null)
                {
                    continue;
                }

                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer is MeshRenderer && renderer.bounds.size.y >= _minHeight)
                    {
                        _candidates.Add(renderer);
                    }
                }
            }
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
                    _fallbackOriginal.Remove(renderer);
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
                    RestoreFallback(renderer);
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

            // Fallback for non-Echo/Toon renderers that do not expose _EchoFade.
            if (alpha < 0.5f)
            {
                if (!_fallbackOriginal.ContainsKey(renderer))
                {
                    _fallbackOriginal[renderer] = renderer.shadowCastingMode;
                    renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                }
            }
            else
            {
                RestoreFallback(renderer);
            }
        }

        void RestoreFallback(Renderer renderer)
        {
            if (_fallbackOriginal.TryGetValue(renderer, out ShadowCastingMode original))
            {
                _fallbackOriginal.Remove(renderer);
                if (renderer != null)
                {
                    renderer.shadowCastingMode = original;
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

                RestoreFallback(renderer);
            }

            _fadeAlpha.Clear();
            _hidden.Clear();
            _fallbackOriginal.Clear();
        }
    }
}
