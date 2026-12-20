using Echo.Combat;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Level
{
    /// <summary>
    /// When any living player reaches it, the whole party respawns here from then on (and after falling into a pit).
    /// Checkpoints only move forward: reaching an earlier one again does nothing.
    /// </summary>
    public sealed class Checkpoint : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color InactiveColor = new Color(0.45f, 0.45f, 0.5f);
        static readonly Color ActiveColor = new Color(0.35f, 0.85f, 1f);

        [SerializeField] LevelConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("Position along the level; higher is further. The level start counts as -1.")]
        [SerializeField] int _order;

        [Tooltip("Placeholder marker that lights up once reached.")]
        [SerializeField] Renderer _marker;

        MaterialPropertyBlock _block;

        public int Order => _order;
        public bool IsReached { get; private set; }

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            SetColor(InactiveColor);
        }

        void Update()
        {
            if (IsReached || _joinManager == null)
            {
                return;
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 offset = player.transform.position - transform.position;
                bool inRange = Mathf.Abs(offset.y) <= _config.CheckpointHeight
                    && new Vector2(offset.x, offset.z).magnitude <= _config.CheckpointRadius;
                if (inRange)
                {
                    Reach();
                    return;
                }
            }
        }

        void Reach()
        {
            IsReached = true;
            if (_joinManager.SetCheckpoint(transform.position, _order))
            {
                FloatingText.Spawn(transform.position + Vector3.up * 2.5f, "Checkpoint", ActiveColor);
            }

            SetColor(ActiveColor);
        }

        void SetColor(Color color)
        {
            if (_marker == null)
            {
                return;
            }

            _block.SetColor(BaseColorId, color);
            _marker.SetPropertyBlock(_block);
        }
    }
}
