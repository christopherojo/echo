using Echo.Bosses;
using Echo.Level;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// What a barred gate does when somebody stands before it: it shudders in its chains and holds. The first time, the camera
    /// follows the chains to where they go.
    /// </summary>
    public sealed class BarredGate : MonoBehaviour, IStageWork
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Winch _winch;
        [SerializeField] HeavyGate _gate;

        [Tooltip("In front of the gate: x min, z min, width, depth.")]
        [SerializeField] Rect _area;

        [Tooltip("Where its chains run to.")]
        [SerializeField] Vector3 _chainsEnd;
        [Min(0f)] [SerializeField] float _look = 2.4f;
        [Min(0.1f)] [SerializeField] float _rattleEvery = 3.5f;

        float _next;
        bool _shown;

        /// <summary>They have seen where the chains go.</summary>
        public int Done => _shown ? 1 : 0;

        public void SetDone(int done) => _shown = true;

        void Update()
        {
            if (GamePause.IsPaused || _winch.IsTurned)
            {
                return;
            }

            _next -= Time.deltaTime;
            if (_next > 0f || !PartyFight.Anyone(_joinManager.Players, at => _area.Contains(new Vector2(at.x, at.z))))
            {
                return;
            }

            _next = _rattleEvery;
            _gate.Rattle();
            if (!_shown)
            {
                _shown = true;
                MechanismCameraFocus.Play(this, _chainsEnd, _look, focusWeight: 7f);
            }
        }
    }
}
