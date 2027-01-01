using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Echoes;
using Echo.Player;
using Echo.Session;
using Echo.Training;
using Echo.UI;
using Echo.World;
using UnityEngine;

namespace Echo.Mile
{
    /// <summary>
    /// Two hammers in trestles to both sides of a plate (<see cref="HammerState"/>). As long as somebody stands on it they swing back and strike
    /// at the same moment: one for the player's own blade, one for the blade of their echo. Both held by the same player, they stay up and
    /// the gate behind them sinks.
    /// </summary>
    public sealed class TwoHammers : LessonWay
    {
        const float SinkTime = 1.1f, PlateSinks = 0.08f, StrikeTime = 0.09f;

        /// <summary>What a hammer strikes with, seen from its axle (m).</summary>
        static readonly Vector3 Face = new Vector3(0f, 3.1f, 0.8f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TangledMileConfig _config;
        [SerializeField] Transform _plate;
        [SerializeField] float _plateReach = 1.45f;

        [Tooltip("Each turns round its own x: 0 hangs, minus is raised.")]
        [SerializeField] Transform[] _hammers = new Transform[2];

        [Tooltip("Where their heads are as they strike.")]
        [SerializeField] Vector3[] _from = new Vector3[2];

        [Tooltip("Degrees: raised, and struck.")]
        [SerializeField] float _raised = -14f;
        [SerializeField] float _struck = 68f;

        [SerializeField] Transform _gate;
        [SerializeField] Collider _gateSolid;
        [SerializeField] float _gateSinks = 3.3f;
        [SerializeField] Material _glint;

        HammerState _state;
        StarFlash[] _stars;
        Vector3 _plateRest;
        Vector3 _gateRest;
        float _down;
        float _open;

        public HammerState State => _state;
        public override Vector3 Place => _plate.position;

        void Awake()
        {
            _state = new HammerState(_config.HammersRaise, _config.HammersRest);
            _plateRest = _plate.localPosition;
            _gateRest = _gate.localPosition;
            _stars = new[] { StarFlash.Create(transform, _glint, StarHue.Gold), StarFlash.Create(transform, _glint, StarHue.Gold) };
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            HammerPhase before = _state.Phase;
            bool somebody = PracticeNear.Anybody(_joinManager, _plate.position, _plateReach);
            _state.Tick(dt, somebody);
            if (before != HammerPhase.Raising && _state.Phase == HammerPhase.Raising)
            {
                SoundPlayer.PlayCue(lib => lib.HammerCreak, volume: 0.9f, pitchJitter: 0f, worldPos: _plate.position, rank: SoundRank.Warning);
            }

            if (_state.Strikes)
            {
                Strike();
            }

            Pose(dt, somebody);
            for (int i = 0; i < _stars.Length; i++)
            {
                ParryCue.Show(_stars[i], _hammers[i].TransformPoint(Face), _state.TimeToBlow);
            }
        }

        void Strike()
        {
            SoundPlayer.PlayCue(lib => lib.HammerFalls, volume: 1f, worldPos: _plate.position);
            CameraShake.Add(0.3f);
            bool held = false;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (!PracticeNear.Is(player, _plate.position, _plateReach) || !player.TryGetComponent(out EchoCaster caster))
                {
                    continue;
                }

                // The one they look at comes first: that is the one their own blade is for.
                Vector3 facing = player.transform.forward;
                int first = Vector3.Dot(facing, _from[0] - _plate.position) >= Vector3.Dot(facing, _from[1] - _plate.position) ? 0 : 1;
                int ofEcho = caster.BlowsTaken, parried = player.ParriesLanded;
                // It counts as coming from in front whichever way exactly they look.
                Offer(player, -facing);
                Offer(player, Level(_plate.position - _from[1 - first]));
                bool echo = caster.BlowsTaken > ofEcho;
                held |= _state.Land(own: player.ParriesLanded - parried > (echo ? 1 : 0), echo);
            }

            if (held)
            {
                Open();
            }
        }

        /// <summary>It never takes the last of somebody's life, but it is there for their echo even then.</summary>
        void Offer(PlayerController player, Vector3 along) =>
            player.ReceiveHit(new IncomingHit(PracticeHarm.Share(_config.LessonDamage, player.Life.Health.Current), along, _config.HammerThrows, parryable: true));

        static Vector3 Level(Vector3 way) => new Vector3(way.x, 0f, way.z).normalized;

        void Pose(float dt, bool somebody)
        {
            // They hang a little back, swing out slowly, fall at once, and go back to where they hang.
            _down = Mathf.MoveTowards(_down, _state.Phase == HammerPhase.Down && _state.Since < 0.35f ? 1f : 0f, dt / (_state.Phase == HammerPhase.Down ? StrikeTime : 0.5f));
            float lean = InkUi.InOut(_state.Raised) * _raised;
            foreach (Transform hammer in _hammers)
            {
                hammer.localRotation = Quaternion.Euler(Mathf.Lerp(lean, _struck, _down), 0f, 0f);
            }

            Vector3 plate = _plateRest + Vector3.down * (somebody ? PlateSinks : 0f);
            _plate.localPosition = Vector3.MoveTowards(_plate.localPosition, plate, dt * 0.5f);
            if (IsOpen && _open < 1f)
            {
                Sink(_open + dt / SinkTime);
            }
        }

        void Sink(float share)
        {
            _open = Mathf.Clamp01(share);
            _gate.localPosition = _gateRest + Vector3.down * (_gateSinks * InkUi.InOut(_open));
            _gateSolid.enabled = _open < 0.7f;
        }

        protected override void OnOpened(bool atOnce)
        {
            _state.Hold();
            if (atOnce)
            {
                Sink(1f);
                return;
            }

            SoundPlayer.PlayCue(lib => lib.StoneGrind, volume: 0.7f, worldPos: _gate.position);
            MechanismCameraFocus.Play(this, _gate.position + Vector3.up * 1.2f, 1.6f);
        }
    }
}
