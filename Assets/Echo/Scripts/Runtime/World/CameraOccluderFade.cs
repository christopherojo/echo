using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.World
{
    /// <summary>
    /// Keeps the players visible under the fixed high camera: tall scenery (arches, aqueducts, roofs, trees) that stands
    /// between the camera and a player is drawn as shadow only until the line is clear again. Only the listed scenery
    /// roots are considered; floors and short pieces never are. Purely visual: no colliders change.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraOccluderFade : MonoBehaviour
    {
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
        readonly Dictionary<Renderer, ShadowCastingMode> _original = new Dictionary<Renderer, ShadowCastingMode>();
        readonly HashSet<Renderer> _hidden = new HashSet<Renderer>();
        readonly HashSet<Renderer> _hideNow = new HashSet<Renderer>();
        readonly List<Renderer> _restore = new List<Renderer>();

        /// <summary>Renderers hidden this frame (for tests).</summary>
        public int HiddenCount => _hidden.Count;

        public bool IsHidden(Renderer renderer) => _hidden.Contains(renderer);

        void Awake()
        {
            InteriorReveal[] reveals = FindObjectsByType<InteriorReveal>(FindObjectsSortMode.None);
            foreach (Transform root in _sceneryRoots)
            {
                if (root == null)
                {
                    continue;
                }

                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer is MeshRenderer && renderer.bounds.size.y >= _minHeight && !IsManagedBySemiTransparentReveal(reveals, renderer))
                    {
                        _candidates.Add(renderer);
                    }
                }
            }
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

            foreach (Renderer renderer in _hideNow)
            {
                if (_hidden.Add(renderer))
                {
                    _original[renderer] = renderer.shadowCastingMode;
                    renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                }
            }

            _restore.Clear();
            foreach (Renderer renderer in _hidden)
            {
                if (!_hideNow.Contains(renderer))
                {
                    _restore.Add(renderer);
                }
            }

            foreach (Renderer renderer in _restore)
            {
                _hidden.Remove(renderer);
                if (renderer != null)
                {
                    renderer.shadowCastingMode = _original[renderer];
                }
            }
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
    }
}
