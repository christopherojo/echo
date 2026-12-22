using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.World
{
    /// <summary>
    /// While any player stands inside an open building, its roof and front arch are drawn as shadow only, so the shared
    /// camera sees in. Restores them when everyone has left.
    /// </summary>
    public sealed class InteriorReveal : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("Interior area, world space (y is ignored).")]
        [SerializeField] Bounds _interior;

        [SerializeField] Renderer[] _hideWhileInside = new Renderer[0];

        ShadowCastingMode[] _original;

        public bool AnyoneInside { get; private set; }

        void Awake()
        {
            _original = new ShadowCastingMode[_hideWhileInside.Length];
            for (int i = 0; i < _hideWhileInside.Length; i++)
            {
                _original[i] = _hideWhileInside[i] != null ? _hideWhileInside[i].shadowCastingMode : ShadowCastingMode.On;
            }
        }

        void Update()
        {
            bool inside = false;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null)
                {
                    continue;
                }

                Vector3 position = player.transform.position;
                inside |= position.x >= _interior.min.x && position.x <= _interior.max.x
                    && position.z >= _interior.min.z && position.z <= _interior.max.z;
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
                    _hideWhileInside[i].shadowCastingMode = inside ? ShadowCastingMode.ShadowsOnly : _original[i];
                }
            }
        }
    }
}
