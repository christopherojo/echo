using System.Collections.Generic;
using Echo.Audio;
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

        [SerializeField] BossBar _bar;

        static readonly Color Navy = new Color(0.18f, 0.31f, 0.61f);
        static readonly Color Brass = new Color(0.87f, 0.66f, 0.31f);
        static readonly Color Dust = new Color(0.72f, 0.64f, 0.56f);
        static readonly Color Sand = new Color(0.93f, 0.86f, 0.74f);
        static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
        static readonly Color Violet = new Color(0.62f, 0.28f, 1f);

        readonly List<BossTarget> _targets = new List<BossTarget>();
        CustomsMachineBrain _brain;
        ShieldGuard _guard;
        Health _health;
        ClipPoser _poser;
        StarFlash _glint;
        DustCloud _dust;
        HitReel _reel;
        Vector3 _shieldScale;
        Vector3 _modelRestPos;
        Quaternion _modelRestRot = Quaternion.identity;
        float _bellSwing;
        float _ratchetHeave;
        float _ratchetHeaveDir = 1f;
        int _blocked;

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
            _dust = new DustCloud(transform.parent, _debrisMaterial, Sand, Dust, 150);
            _reel = new HitReel(_animator.gameObject);
            _shieldScale = _shieldBone.localScale;
            if (_animator != null && _animator.transform != transform)
            {
                _modelRestPos = _animator.transform.localPosition;
                _modelRestRot = _animator.transform.localRotation;
            }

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
            _reel.Clear();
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
                int heavyPower = hit.IsHeavy ? (hit.IsChargedHeavy ? 2 : 1) : 0;
                GuardResult result = _guard.Take(_brain.Facing, new Vector2(hit.Direction.x, hit.Direction.z), heavyPower);
                if (result != GuardResult.Through)
                {
                    return Stop(result) && attacking;
                }
            }

            float beforeHealth = _health.Current;
            bool defeated = _health.Damage(hit.Damage);
            Echo.Session.StageStats.Current?.RecordDamageDone(hit.AttackerIndex, beforeHealth - _health.Current, defeated);
            _reel.Hit(hit.HitStop);
            FloatingText.Spawn(transform.position + Vector3.up * 2.9f, Mathf.RoundToInt(hit.Damage).ToString(), hit.DisplayColor);
            _bar.Show(_health.Fraction);
            if (_health.IsDead)
            {
                SoundPlayer.PlayCue(lib => lib.BladeHit, volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: transform.position);
                SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.04f, worldPos: transform.position);
                _brain.Defeat();
                _bar.Hide();
                CameraShake.Add(0.9f);
                Material debris = _debrisMaterial != null ? _debrisMaterial : ShardBurst.DefaultMaterial;
                ShardBurst.Spawn(debris, transform.position + Vector3.up * 0.25f, Vector3.up, Brass, Dust, 38, 7f, 0.36f, settle: true);
                ShardBurst.Spawn(debris, transform.position + Vector3.up * 0.7f, Vector3.up, Navy, Brass, 22, 6.2f, 0.28f, settle: true);
                ShardBurst.Spawn(debris, transform.position + Vector3.up * 1.15f, Vector3.up, Violet, Color.white, 24, 8.5f, 0.22f, settle: false);
                return attacking;
            }

            if (!_brain.RingBell())
            {
                SoundPlayer.PlayCue(lib => lib.BladeHit, volume: 0.9f, pitchJitter: 0.04f, cooldown: 0.04f, worldPos: transform.position);
                return false;
            }

            BellsRung++;
            SoundPlayer.PlayCue(lib => lib.RearBell, volume: 0.95f, pitchJitter: 0f, cooldown: 0.04f, worldPos: _bellBone.position, duckAmbience: true);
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
            _blocked = result == GuardResult.Blocked ? _blocked + 1 : 0;
            FloatingText.Spawn(transform.position + Vector3.up * 2.9f,
                broken ? "BREAK!" : result == GuardResult.Cracked ? $"crack {_guard.Cracks}/{_shield.HeaviesToBreak}"
                : _blocked % 3 == 0 ? "try a heavy blow!" : "blocked",
                result == GuardResult.Blocked ? new Color(0.8f, 0.8f, 0.8f) : Gold);
            if (result != GuardResult.Blocked)
            {
                ShardBurst.Spawn(_debrisMaterial, transform.position + transform.forward + Vector3.up * 1.2f, transform.forward + Vector3.up * 0.4f, Navy, Brass,
                    broken ? 34 : 10, broken ? 8f : 4.5f, broken ? 0.38f : 0.18f);
                CameraShake.Add(broken ? 0.7f : 0.25f);
            }

            if (broken)
            {
                SoundPlayer.PlayCue(lib => lib.ShieldCrack, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.04f, worldPos: transform.position);
                _brain.Expose(_shield.BrokenTime);
            }
            else
            {
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.85f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: transform.position);
            }

            return broken;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = _reel.Tick(Time.deltaTime);
            _guard.Tick(dt);
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            PartyFight.Collect(players, _targets);
            bool coming = _brain.TimeToBash > 0f;
            IReadOnlyList<int> struck = _brain.Tick(dt, _targets);
            if (_brain.RatchetStepStartedThisTick)
            {
                _ratchetHeave = 1f;
                _ratchetHeaveDir = _brain.RatchetDirection;
                SoundPlayer.PlayCue(lib => lib.Winch, volume: 0.38f, pitchJitter: 0.06f, cooldown: 0.14f, worldPos: transform.position);
                Vector3 pivotSide = transform.right * _brain.RatchetDirection;
                Vector3 foot = transform.position + pivotSide * 0.72f + Vector3.up * 0.05f;
                _dust?.Throw(foot, foot - pivotSide * 0.55f - transform.forward * 0.32f + Vector3.up * 0.16f, 0.34f, 0.45f);
            }

            if (coming && _brain.Phase == MachinePhase.Bashing && _brain.TimeToBash <= 0f)
            {
                SoundPlayer.PlayCue(lib => lib.PlateClose, volume: 0.9f, pitchJitter: 0.02f, cooldown: 0.06f, worldPos: transform.position);
                CameraShake.Add(0.35f);
                _dust.Line(transform.position + transform.forward * 0.9f, transform.position + transform.forward * _config.BashReach, _config.BashHalfWidth, 30, 0.6f);
            }
            else if (_brain.TimeToBash > 0f && Random.value < Time.deltaTime * 16f)
            {
                // It digs in behind the shield.
                Vector3 foot = transform.position + transform.right * (Random.value < 0.5f ? -0.7f : 0.7f);
                _dust.Throw(foot, foot - transform.forward * Random.Range(0.5f, 1.1f) + Vector3.up * 0.15f, 0.28f, 0.5f);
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
            _ratchetHeave = Mathf.MoveTowards(_ratchetHeave, 0f, Time.deltaTime * 4.5f);
            float heave = Mathf.Sin(_ratchetHeave * Mathf.PI);
            transform.rotation = Quaternion.LookRotation(new Vector3(_brain.Facing.x, 0f, _brain.Facing.y));
            if (_animator != null && _animator.transform != transform)
            {
                _animator.transform.localPosition = _modelRestPos + Vector3.up * (0.045f * heave);
                _animator.transform.localRotation = _modelRestRot * Quaternion.Euler(2.8f * heave, 0f, -3.6f * heave * _ratchetHeaveDir);
            }
            else if (heave > 0.001f)
            {
                transform.rotation *= Quaternion.Euler(2.8f * heave, 0f, -3.6f * heave * _ratchetHeaveDir);
            }

            Pose();

            // On top of the pose: knocked further askew by each crack, gone while broken.
            _shieldBone.localScale = _guard.IsBroken && !IsDown ? Vector3.zero : _shieldScale;
            _shieldBone.localRotation *= Quaternion.Euler(0f, 0f, -7f * _guard.Cracks);
            _bellSwing = Mathf.Max(0f, _bellSwing - Time.deltaTime * 0.7f);
            _bellBone.localRotation *= Quaternion.Euler(28f * _bellSwing * Mathf.Sin(Time.time * 15f), 0f, 0f);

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

        BossBodyMarks _marks;

        void LateUpdate()
        {
            if (_marks == null)
            {
                _marks = BossBodyMarks.Create(transform, _glintMaterial);
            }

            _marks.BeginFrame();
            if (_brain != null && _brain.Phase != MachinePhase.Asleep && !IsDown)
            {
                if (_brain.Phase == MachinePhase.Open || _guard.IsBroken)
                {
                    _marks.Show("body", BodyZoneKind.Open, transform.position + Vector3.up * 1.35f, 0.56f, emphasized: true);
                }
                else
                {
                    Vector3 front = _shieldBone != null ? _shieldBone.position + transform.forward * 0.3f : transform.position + transform.forward * 0.8f + Vector3.up * 1.25f;
                    Vector3 rear = _bellBone != null ? _bellBone.position - transform.forward * 0.25f : transform.position - transform.forward * 0.85f + Vector3.up * 1.35f;
                    _marks.Show("shield", BodyZoneKind.Shielded, front, 0.52f);
                    _marks.Show("bell", BodyZoneKind.Open, rear, 0.46f);
                }
            }

            _marks.EndFrame();
        }
    }
}
