using Echo.Audio;
using Echo.Bosses;
using Echo.Combat;
using Echo.Level;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>One lever, struck once. Getting to it is the work. It glows yellow until then, as whatever wants striking does.</summary>
    public sealed class LeverSeal : Seal, IStageWork, IRiddle
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] SaltPansConfig _config;
        [SerializeField] WinchLever _lever;

        [Tooltip("The end of its arm, which shines.")]
        [SerializeField] Transform _knob;

        bool _done;

        public override bool IsDone => _done;
        public override Vector3 Heart => _knob.position;

        /// <summary>It shines: somebody is near enough to see it, and it is still up.</summary>
        public bool Calls => _lever.Glows;

        void Awake() => _lever.Struck += OnStruck;

        public int Done => _done ? 1 : 0;

        public void SetDone(int done) => _done = _lever.IsDown = true;

        public bool IsSolved => _done;
        public Vector3 Place => Heart;
        public void Solve() => OnStruck(_lever);

        void OnDestroy()
        {
            if (_lever != null)
            {
                _lever.Struck -= OnStruck;
            }
        }

        void OnStruck(WinchLever lever)
        {
            if (_done)
            {
                return;
            }

            _done = true;
            lever.IsDown = true;
            lever.PutOut(null);
            SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.9f, pitchJitter: 0f, cooldown: 0.08f, worldPos: transform.position);
        }

        void Update()
        {
            if (!GamePause.IsPaused)
            {
                bool near = PartyFight.Anyone(_joinManager.Players, at => (at - transform.position).sqrMagnitude < _config.CallRange * _config.CallRange);
                _lever.Glows = near && !_done;
            }
        }
    }
}
