using System.Collections.Generic;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Guard-lord in the scene: runs the <see cref="GuardLordBrain"/>, poses the model from its takes, shows where the
    /// hook will go, and hits through the players' normal defence. While her ward is up the brass lines of the court are lit
    /// and no blow lands. At the end she is disarmed and stays standing.
    /// </summary>
    public sealed class GuardLord : MonoBehaviour, IHittable
    {
        [SerializeField] GuardLordConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Header("Model")]
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip _guard;
        [SerializeField] AnimationClip _thrust;
        [SerializeField] AnimationClip _sweep;
        [SerializeField] AnimationClip _ward;
        [SerializeField] AnimationClip _reel;
        [SerializeField] AnimationClip _disarm;

        [Tooltip("Follows the bend of the hook.")]
        [SerializeField] Transform _hook;
        [SerializeField] TrailRenderer _trail;

        [Header("Signs")]
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;

        [Tooltip("The strip a thrust covers.")]
        [SerializeField] GameObject _thrustMark;

        [Tooltip("The fan a sweep covers; its mesh is made from the config.")]
        [SerializeField] MeshFilter _sweepMark;

        [Tooltip("The brass lines of the court, lit while the ward is up.")]
        [SerializeField] GameObject _wardLight;
        [SerializeField] BossBar _bar;

        /// <summary>Width of the bright border round a danger mark (m).</summary>
        public const float MarkRim = 0.06f;

        static readonly Color Steel = new Color(0.8f, 0.86f, 0.95f);
        static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
        static readonly Color Dust = new Color(0.72f, 0.64f, 0.56f);

        readonly List<BossTarget> _targets = new List<BossTarget>();
        GuardLordBrain _brain;
        Health _resolve;
        ClipPoser _poser;
        StarFlash _glint;

        public GuardLordBrain Brain => _brain;

        /// <summary>What is left of her resolve. Nothing means disarmed, not dead.</summary>
        public Health Resolve => _resolve;
        public GuardLordConfig Config => _config;
        public StarFlash Glint => _glint;
        public Transform Hook => _hook;
        public bool IsDisarmed => _brain.Phase == LordPhase.Disarmed;
        public bool IsWarded => _brain.Phase == LordPhase.Ward;

        /// <summary>Players her hook has caught, for tests and tuning.</summary>
        public int HitsDealt { get; private set; }

        void Awake()
        {
            _brain = new GuardLordBrain(_config, transform.position, transform.forward);
            _resolve = new Health(_config.MaxResolve);
            _poser = new ClipPoser(_animator, "Guard-lord");
            _glint = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
            _sweepMark.sharedMesh = GroundFan.Create(_config.SweepReach, _config.SweepAngles[0], _config.SweepAngles[_config.SweepAngles.Length - 1], MarkRim);
            _bar.Hide();
            Present();
        }

        void OnDestroy()
        {
            _poser?.Destroy();
        }

        public void Begin()
        {
            _brain.Begin();
            _bar.Show(_resolve.Fraction);
        }

        /// <summary>After a wipe: her resolve is whole and she waits again.</summary>
        public void ResetFight()
        {
            _brain.Reset();
            _resolve.Restore();
            _bar.Hide();
        }

        /// <summary>Both court bells sound together. True if that broke her ward.</summary>
        public bool RingBells()
        {
            if (!_brain.RingBells())
            {
                return false;
            }

            FloatingText.Spawn(transform.position + Vector3.up * 2.6f, "OPEN!", Gold);
            ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 0.2f, Vector3.up, Gold, Color.white, 26, 7f, 0.2f);
            CameraShake.Add(0.6f);
            return true;
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            if (_brain.Phase == LordPhase.Waiting || IsDisarmed)
            {
                return false;
            }

            if (IsWarded)
            {
                FloatingText.Spawn(transform.position + Vector3.up * 2.4f, "warded", new Color(0.8f, 0.8f, 0.8f));
                return false;
            }

            _resolve.Damage(hit.Damage);
            _brain.ResolveLeft = _resolve.Fraction;
            FloatingText.Spawn(transform.position + Vector3.up * 2.4f, Mathf.RoundToInt(hit.Damage).ToString(), hit.DisplayColor);
            _bar.Show(_resolve.Fraction);
            if (_resolve.IsDead)
            {
                _brain.Disarm();
                _bar.Hide();
                CameraShake.Add(0.5f);
            }

            return false;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            PartyFight.Collect(players, _targets);
            float thrustIn = _brain.TimeToThrust;
            foreach (int id in _brain.Tick(Time.deltaTime, _targets))
            {
                Strike(players[id]);
            }

            if (thrustIn > 0f && _brain.Phase == LordPhase.Thrust && _brain.TimeToThrust <= 0f)
            {
                CameraShake.Add(0.2f);
                ShardBurst.Spawn(_debrisMaterial, transform.position + transform.forward * (_config.ThrustReach - 0.3f) + Vector3.up * 0.1f, Vector3.up, Dust, Color.white, 6, 3f, 0.14f);
            }

            Present();
        }

        void Strike(PlayerController player)
        {
            HitsDealt++;
            if (_brain.Phase == LordPhase.Thrust)
            {
                player.ReceiveHit(new IncomingHit(_config.ThrustDamage, transform.forward, _config.ThrustKnockback, parryable: true, parried: _brain.Parried));
                return;
            }

            // The hook comes round from her right: it carries them along and out.
            Vector3 away = player.transform.position - transform.position;
            away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : transform.forward;
            Vector3 along = Vector3.Cross(away, Vector3.up);
            player.ReceiveHit(new IncomingHit(_config.SweepDamage, (away + along).normalized, _config.SweepKnockback, throws: true));
        }

        void Present()
        {
            transform.rotation = Quaternion.LookRotation(new Vector3(_brain.Facing.x, 0f, _brain.Facing.y));
            Pose();
            bool thrust = _brain.Phase == LordPhase.Thrust;
            _thrustMark.SetActive(thrust && _brain.Warning);
            _sweepMark.gameObject.SetActive(!thrust && _brain.Warning);
            _trail.emitting = _brain.Striking;
            _wardLight.SetActive(IsWarded);
            ParryCue.Show(_glint, _hook.position, _brain.TimeToThrust, _config.ParryCueTime);
        }

        void Pose()
        {
            float t = _brain.PhaseTime;
            switch (_brain.Phase)
            {
                case LordPhase.Waiting:
                    _poser.Pose(_guard, Time.time % _guard.length);
                    break;
                case LordPhase.Guard:
                    _poser.Pose(_guard, t % _guard.length);
                    break;
                case LordPhase.Thrust:
                    _poser.Pose(_thrust, t);
                    break;
                case LordPhase.Sweep:
                    _poser.Pose(_sweep, t);
                    break;
                case LordPhase.Ward:
                    _poser.Pose(_ward, CustomsMachine.HeldTime(t, _config.WardTime, _config.WardRaise, _ward.length - _config.WardLower, _ward.length));
                    break;
                case LordPhase.Open:
                    _poser.Pose(_reel, CustomsMachine.HeldTime(t, _brain.OpenLength, _config.ReelTime, _reel.length - _config.RecoverTime, _reel.length));
                    break;
                case LordPhase.Disarmed:
                    _poser.Pose(_disarm, t);
                    break;
            }
        }
    }
}
