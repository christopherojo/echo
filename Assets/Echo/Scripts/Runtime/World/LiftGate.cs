using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>A gate that slides out of the way and stops blocking once it is far enough. It can shut again.</summary>
    public sealed class LiftGate : MonoBehaviour, IStageWork
    {
        [SerializeField] Transform _gate;
        [SerializeField] Collider _block;

        [Tooltip("How far it slides to open (m).")]
        [SerializeField] Vector3 _travel = Vector3.down * 3.6f;

        [Tooltip("How long that takes (s).")]
        [Min(0.05f)] [SerializeField] float _time = 1.4f;

        [Tooltip("It stops blocking once it has slid this far (0 to 1).")]
        [Range(0f, 1f)] [SerializeField] float _clearAt = 0.75f;

        [Header("Opens by itself (optional)")]
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("As soon as a living player is past this Z.")]
        [SerializeField] float _opensPastZ;

        Vector3 _shut;
        float _open;

        public bool IsOpen { get; private set; }
        public bool WayClear => !_block.enabled;

        void Awake()
        {
            _shut = _gate.localPosition;
        }

        public int Done => IsOpen ? 1 : 0;

        public void SetDone(int done)
        {
            IsOpen = true;
            _open = 1f;
            _gate.localPosition = _shut + _travel;
            _block.enabled = false;
        }

        public void Open() => IsOpen = true;

        public void Shut() => IsOpen = false;

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (!IsOpen && _joinManager != null)
            {
                PlayerController first = SentryCue.Foremost(_joinManager);
                IsOpen = first != null && first.transform.position.z >= _opensPastZ;
            }

            float wanted = IsOpen ? 1f : 0f;
            if (Mathf.Approximately(_open, wanted))
            {
                return;
            }

            _open = Mathf.MoveTowards(_open, wanted, Time.deltaTime / _time);
            _gate.localPosition = _shut + _travel * Mathf.SmoothStep(0f, 1f, _open);
            _block.enabled = _open < _clearAt;
        }
    }
}
