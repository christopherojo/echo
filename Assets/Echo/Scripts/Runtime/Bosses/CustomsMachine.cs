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
    /// The customs machine in the scene: runs the <see cref="CustomsMachineBrain"/>, poses the model from its takes, stops
    /// blows with its shield and takes the ones that get past. Three heavy blows break the shield; a blow from behind
    /// rings the bell on its back and swings it open.
    /// </summary>
    public sealed class CustomsMachine : MonoBehaviour, IHittable
    {
        [SerializeField] CustomsMachineConfig _config;
        [SerializeField] ShieldConfig _shield;
        [SerializeField] PlayerJoinManager _joinManager;

        [Header("Model")]
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip _wake;
        [SerializeField] AnimationClip _brace;
        [SerializeField] AnimationClip _bash;
        [SerializeField] AnimationClip _stagger;
        [SerializeField] AnimationClip _shutdown;

        [Tooltip("The shield's bone: tilts with every crack, and is gone while the shield is broken.")]
        [SerializeField] Transform _shieldBone;
        [SerializeField] Transform _bellBone;

        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;

        [Tooltip("The ground in front that a bash covers.")]
        [SerializeField] GameObject _warning;
        [SerializeField] BossBar _bar;

        static readonly Color Navy = new Color(0.18f, 0.31f, 0.61f);
        static readonly Color Brass = new Color(0.87f, 0.66f, 0.31f);
        static readonly Color Dust = new Color(0.72f, 0.64f, 0.56f);
        static readonly Color Gold = new Color(1f, 0.85f, 0.3f);

        readonly List<BossTarget> _targets = new List<BossTarget>();
        CustomsMachineBrain _brain;
        ShieldGuard _guard;
        Health _health;
        ClipPoser _poser;
        StarFlash _glint;
        Vector3 _shieldScale;
        float _bellSwing;

        public CustomsMachineBrain Brain => _brain;
        public ShieldGuard Guard => _guard;
        public Health Health => _health;
        public CustomsMachineConfig Config => _config;
        public StarFlash Glint => _glint;
        public bool IsDown => _brain.Phase == MachinePhase.Down;

        /// <summary>Players its shield has caught, for tests and tuning.</summary>
        public int HitsDealt { get; private set; }

        /// <summary>Blows from behind that opened it.</summary>
        public int BellsRung { get; private set; }

        void Awake()
        {
            _brain = new CustomsMachineBrain(_config, _shield.TurnSpeed, transform.position, transform.forward);
            _guard = new ShieldGuard(_shield);
            _health = new Health(_config.MaxHealth);
            _poser = new ClipPoser(_animator, "Customs Machine");
            _glint = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
            _shieldScale = _shieldBone.localScale;
            _bar.Hide();
            Present();
        }

        void OnDestroy()
        {
            _poser?.Destroy();
        }

        /// <summary>Somebody walked in.</summary>
        public void Begin()
        {
            _brain.Wake();
            _bar.Show(_health.Fraction);
        }

        /// <summary>After a wipe: whole, and asleep again.</summary>
        public void ResetFight()
        {
            _brain.Reset();
            _guard = new ShieldGuard(_shield);
            _health.Restore();
            _bar.Hide();
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            if (_brain.Phase == MachinePhase.Asleep || IsDown)
            {
                return false;
            }

            bool attacking = _brain.TimeToBash > 0f;
            if (_brain.Phase != MachinePhase.Open)
            {
                GuardResult result = _guard.Take(_brain.Facing, new Vector2(hit.Direction.x, hit.Direction.z), hit.IsHeavy);
                if (result != GuardResult.Through)
                {
                    return Stop(result) && attacking;
                }
            }

            _health.Damage(hit.Damage);
            FloatingText.Spawn(transform.position + Vector3.up * 2.9f, Mathf.RoundToInt(hit.Damage).ToString(), hit.DisplayColor);
            _bar.Show(_health.Fraction);
            if (_health.IsDead)
            {
                _brain.Defeat();
                _bar.Hide();
                CameraShake.Add(0.8f);
                ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 0.2f, Vector3.up, Brass, Dust, 30, 6f, 0.3f, settle: true);
                return attacking;
            }

            if (!_brain.RingBell())
            {
                return false;
            }

            BellsRung++;
            _bellSwing = 1f;
            FloatingText.Spawn(transform.position + Vector3.up * 3.4f, "OPEN!", Gold);
            ShardBurst.Spawn(_debrisMaterial, _bellBone.position, -transform.forward + Vector3.up * 0.4f, Brass, Color.white, 14, 5.5f, 0.18f);
            CameraShake.Add(0.3f);
            return attacking;
        }

        /// <summary>The shield took it. True if that broke the shield.</summary>
        bool Stop(GuardResult result)
        {
            bool broken = result == GuardResult.Broken;
            FloatingText.Spawn(transform.position + Vector3.up * 2.9f,
                broken ? "BREAK!" : result == GuardResult.Cracked ? $"crack {_guard.Cracks}/{_shield.HeaviesToBreak}" : "blocked",
                result == GuardResult.Blocked ? new Color(0.8f, 0.8f, 0.8f) : Gold);
            if (result != GuardResult.Blocked)
            {
                ShardBurst.Spawn(_debrisMaterial, transform.position + transform.forward + Vector3.up * 1.2f, transform.forward + Vector3.up * 0.4f, Navy, Brass,
                    broken ? 34 : 10, broken ? 8f : 4.5f, broken ? 0.38f : 0.18f);
                CameraShake.Add(broken ? 0.7f : 0.25f);
            }

            if (broken)
            {
                _brain.Expose(_shield.BrokenTime);
            }

            return broken;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _guard.Tick(Time.deltaTime);
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            PartyFight.Collect(players, _targets);
            bool coming = _brain.TimeToBash > 0f;
            IReadOnlyList<int> struck = _brain.Tick(Time.deltaTime, _targets);
            if (coming && _brain.Phase == MachinePhase.Bashing && _brain.TimeToBash <= 0f)
            {
                CameraShake.Add(0.35f);
                ShardBurst.Spawn(_debrisMaterial, transform.position + transform.forward * _config.BashReach * 0.8f, Vector3.up, Dust, Color.white, 12, 4.5f, 0.2f);
            }

            foreach (int id in struck)
            {
                HitsDealt++;
                players[id].ReceiveHit(new IncomingHit(_config.BashDamage, transform.forward, _config.BashKnockback, parryable: true,
                    parried: () => _brain.Expose(_config.ParryOpenTime), throws: true));
            }

            Present();
        }

        void Present()
        {
            transform.rotation = Quaternion.LookRotation(new Vector3(_brain.Facing.x, 0f, _brain.Facing.y));
            Pose();

            // On top of the pose: knocked further askew by each crack, gone while broken.
            _shieldBone.localScale = _guard.IsBroken && !IsDown ? Vector3.zero : _shieldScale;
            _shieldBone.localRotation *= Quaternion.Euler(0f, 0f, -7f * _guard.Cracks);
            _bellSwing = Mathf.Max(0f, _bellSwing - Time.deltaTime * 0.7f);
            _bellBone.localRotation *= Quaternion.Euler(28f * _bellSwing * Mathf.Sin(Time.time * 15f), 0f, 0f);

            _warning.SetActive(_brain.TimeToBash > 0f);
            ParryCue.Show(_glint, transform.position + transform.forward * 1.5f + Vector3.up * 1.7f, _brain.TimeToBash, _config.ParryCueTime);
        }

        void Pose()
        {
            float t = _brain.PhaseTime;
            switch (_brain.Phase)
            {
                case MachinePhase.Asleep:
                    _poser.Pose(_wake, 0f);
                    break;
                case MachinePhase.Waking:
                    _poser.Pose(_wake, t);
                    break;
                case MachinePhase.Guarding:
                    _poser.Pose(_brace, t % _brace.length);
                    break;
                case MachinePhase.Bashing:
                    _poser.Pose(_bash, t);
                    break;
                case MachinePhase.Open:
                    _poser.Pose(_stagger, HeldTime(t, _brain.OpenLength, _config.OpenFrom, _config.OpenTo, _stagger.length));
                    break;
                case MachinePhase.Down:
                    _poser.Pose(_shutdown, t);
                    break;
            }
        }

        /// <summary>
        /// Stretches a take to <paramref name="length"/>: its start and end play at their own speed, and the part between
        /// <paramref name="from"/> and <paramref name="to"/> is stretched over the rest.
        /// </summary>
        internal static float HeldTime(float t, float length, float from, float to, float clip)
        {
            float ending = clip - to;
            if (t < from)
            {
                return t;
            }

            float held = Mathf.Max(0.01f, length - from - ending);
            return t < from + held ? Mathf.Lerp(from, to, (t - from) / held) : to + (t - from - held);
        }
    }
}
