using Echo.Audio;
using Echo.Bosses;
using Echo.Combat;
using Echo.Level;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>One lever, struck once. Getting to it is the work. Its knob shines until then.</summary>
    public sealed class LeverSeal : Seal, IStageWork
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] SaltPansConfig _config;
        [SerializeField] WinchLever _lever;

        [Tooltip("The end of its arm, which shines.")]
        [SerializeField] Transform _knob;
        [SerializeField] Material _glow;
        [SerializeField] Material _sparks;

        CallLight _light;
        bool _done;

        public override bool IsDone => _done;
        public override Vector3 Heart => _knob.position;

        /// <summary>It shines: somebody is near enough to see it, and it is still up.</summary>
        public bool Calls => _light.IsOn;

        void Awake()
        {
            _lever.Struck += OnStruck;
            _light = new CallLight(transform, _glow, _sparks, 0.62f);
        }

        public int Done => _done ? 1 : 0;

        public void SetDone(int done) => _done = _lever.IsDown = true;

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
            SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.9f, pitchJitter: 0f, cooldown: 0.08f, worldPos: transform.position);
            ShardBurst.Spawn(_sparks, _knob.position, Vector3.up, new Color(1f, 0.86f, 0.42f), Color.white, 18, 6f, 0.18f);
        }

        void Update()
        {
            if (!GamePause.IsPaused)
            {
                bool near = PartyFight.Anyone(_joinManager.Players, at => (at - transform.position).sqrMagnitude < _config.CallRange * _config.CallRange);
                _light.Tick(Time.deltaTime, near && !_done, _knob.position);
            }
        }
    }
}
