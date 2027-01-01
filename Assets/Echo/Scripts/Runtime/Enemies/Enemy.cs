using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.Vfx;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// One enemy: picks the nearest living player, runs its archetype's brain (from its config type), moves with a
    /// CharacterController, takes sword hits, and shows its telegraphs and health. With a model, EnemyAnimator plays
    /// <see cref="Motion"/> and the body does the telegraphing; the colour tint is only a faint second cue.
    /// Spawned and initialised by <see cref="Echo.Arena.WaveArena"/>.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed partial class Enemy : MonoBehaviour, IHittable
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        static readonly Color TelegraphColor = new Color(1f, 0.95f, 0.35f);
        // On the toon models a yellow wash turns purple cloth olive, so they heat up red instead, or violet for the laser.
        static readonly Color ToonSwingTint = new Color(1f, 0.22f, 0.2f);
        static readonly Color ToonLaserTint = new Color(0.7f, 0.42f, 1f);
        static readonly Color ShellColor = new Color(0.78f, 0.8f, 0.86f);
        const float Gravity = 30f;
        const float FlashDuration = 0.08f;
        const float DeathFlashDuration = 0.14f;
        const float ExplodeKillHitStop = 0.055f;
        const float KneelKillHitStop = 0.05f;

        /// <summary>The pieces look after themselves; what is left of the body goes this long after it broke (s).</summary>
        const float GoneAfterBreaking = 0.3f;
        const float ArriveDuration = 0.65f;
        const float ArriveRiseDepth = 1.25f;
        const float PivotTurnThreshold = 35f;
        static readonly Color MemoryArrivalColor = new Color(0.62f, 0.4f, 1f);
        static readonly Color MemorySmokeLight = new Color(0.84f, 0.66f, 1f);
        static readonly Color MemorySmokeDeep = new Color(0.42f, 0.22f, 0.78f);
        static readonly Color CoreSparkDark = new Color(0.62f, 0.28f, 1f);
        static readonly Color CoreSparkLight = new Color(0.92f, 0.78f, 1f);
        static readonly Color KneelMistGold = new Color(0.95f, 0.82f, 0.48f);
        static readonly Color KneelMistViolet = new Color(0.62f, 0.4f, 0.96f);
        static readonly Color ChipBarColor = new Color32(0xFA, 0xEE, 0xCC, 0xFF);
        static readonly int ColorId = Shader.PropertyToID("_Color");

        enum ArrivalPhase
        {
            Ready,
            Pending,
            Arriving,
        }

        [Tooltip("A MeleeEnemyConfig or a RangedEnemyConfig; decides the behaviour.")]
        [SerializeField] EnemyConfig _config;

        [Tooltip("Placeholder body pivot; renderers under it flash and glow.")]
        [SerializeField] Transform _visual;

        [Tooltip("Health bar fill (scaled along x from its left edge).")]
        [SerializeField] Transform _healthBarFill;

        [Tooltip("Ranged only: where shots come from.")]
        [SerializeField] Transform _muzzle;

        [Tooltip("Ranged only: thin aim line shown while aiming.")]
        [SerializeField] GameObject _aimLine;

        [Tooltip("Ranged only: glow material for its star and laser.")]
        [SerializeField] Material _laserMaterial;

        [Tooltip("The gold glint on its blade just before a hit that can be parried.")]
        [SerializeField] Material _glintMaterial;

        [Tooltip("Toon material with vertex colour: chips where the laser lands, sparks off a shell.")]
        [SerializeField] Material _debrisMaterial;

        [Tooltip("Melee only: the ends of its claws, for the lunge and the cut, if it holds no blade.")]
        [SerializeField] Transform[] _claws = new Transform[0];


        readonly Collider[] _overlaps = new Collider[24];
        readonly HashSet<PlayerController> _hitThisAttack = new HashSet<PlayerController>();
        readonly EnemyHealthBarState _healthBarState = new EnemyHealthBarState();
        readonly EnemyFlinchState _flinch = new EnemyFlinchState();
        CharacterController _characterController;
        Transform _chipFill;
        Renderer[] _renderers;
        MaterialPropertyBlock _block;
        Color _baseColor = Color.white;
        Color _burstPrimary = new Color(0.45f, 0.42f, 0.5f);
        Color _burstHighlight = new Color(0.82f, 0.8f, 0.85f);
        Color _burstAccent = new Color(0.68f, 0.48f, 1f);
        Vector3 _restVisualScale = Vector3.one;
        Vector3 _restVisualLocalPos;
        Quaternion _restVisualLocalRot = Quaternion.identity;
        bool _kneelMistEmitted;

        // How it goes down, and what is left of the blow that did it (m/s).
        Dying _dying;
        Vector3 _lastBlow;
        DustCloud _fxDust;
        float _smoothedGroundSpeed;
        readonly Footwork _footwork = new Footwork();
        float _prevYaw;
        float _pivotTurnRate;
        float _pivotStepPhase;
        float _pivotBob;
        float _pivotLean;
        float _pivotDustCooldown;
        bool _pivotPulseMove;
        ArrivalPhase _arrival = ArrivalPhase.Ready;
        float _arrivalTimer;
        bool _shattered;
        bool _animated;
        bool _toon;
        HitReaction _reaction;
        int _reactionTake;
        BossState _lastBossAttack = BossState.Sweep;
        IReadOnlyList<PlayerController> _players;
        MeleeEnemyBrain _melee;
        RangedEnemyBrain _ranged;
        BossBrain _boss;
        bool _alert;
        PlayerController _target;
        Vector2 _knockback;
        float _verticalSpeed;
        float _hitStopTimer;
        float _flashTimer;
        float _deathTimer;
        int _lastAttackId;
        AttackTurns _turns;
        int _standing;
        float _lastPlayerHitTime = float.NegativeInfinity;
        float _lastEchoHitTime = float.NegativeInfinity;
        MeleeState _prevMeleeState;
        RangedState _prevRangedState;
        bool _wasTipped;

        public event Action<Enemy> Died;

        /// <summary>Raised when the boss wants helpers: (boss, how many Lungers).</summary>
        public event Action<Enemy, int> SummonRequested;

        public EnemyConfig Config => _config;
        public Health Health { get; private set; }
        public bool IsDead => Health.IsDead;

        /// <summary>A blow of its own is on the way: rolling now is a dodge (<see cref="MoveLedger"/>).</summary>
        public bool IsWindingUp => !IsDead && (_melee != null ? _melee.IsTelegraphing || _melee.IsCharging : _ranged != null ? _ranged.IsTelegraphing
            : _pip != null ? _pip.IsAttacking : _boss != null && _boss.IsTelegraphing);

        /// <summary>It has a shell and lies on its back.</summary>
        public bool IsTipped => _melee != null && _melee.IsTipped;
        public MeleeEnemyBrain Melee => _melee;
        public RangedEnemyBrain Ranged => _ranged;
        public BossBrain Boss => _boss;

        /// <summary>The animation it should be playing now (see <see cref="EnemyMotions"/>).</summary>
        public EnemyMotion Motion { get; private set; } = new EnemyMotion(EnemyMotions.Idle);

        /// <summary>How fast it is walking or charging (m/s), not counting knockback.</summary>
        public float GroundSpeed { get; private set; }

        /// <summary>True while its weapon is cutting (for the blade trail).</summary>
        public bool IsSwinging => !IsDead && (_melee != null && _melee.State == MeleeState.Strike && !_melee.IsCasting
            || _boss != null && (_boss.State == BossState.Sweep || _boss.State == BossState.SlamLeap));

        /// <summary>True while a hit has frozen it.</summary>
        public bool InHitStop => _hitStopTimer > 0f;

        /// <summary>True once the enemy has finished arriving and can fight.</summary>
        public bool HasArrived => _arrival == ArrivalPhase.Ready;

        /// <summary>True while waiting out of sight for the party to come near.</summary>
        public bool IsPendingArrival => _arrival == ArrivalPhase.Pending;

        /// <summary>Whether memory flies out of it when it falls. One that stands up again after a lost try has given its own already.</summary>
        public bool GivesMemory { get; set; } = true;

        /// <summary>How much of its memory it gives: less where more come than for two, so that the whole fight gives the same (N325).</summary>
        public float MemoryShare { get; set; } = 1f;

        /// <summary>True once the enemy broke into pieces on death.</summary>
        public bool HasShattered => _shattered;

        /// <param name="players">The party, for targeting.</param>
        /// <param name="alert">If true it hunts the nearest living player at any distance (wave enemies).</param>
        /// <param name="pendingArrival">If true it stays hidden until <see cref="BeginArrival"/> is called.</param>
        public void Initialize(IReadOnlyList<PlayerController> players, bool alert = false, bool pendingArrival = false)
        {
            _players = players;
            _alert = alert;
            // A Snarebloom has always lain there: whoever looks can see it before they step on it.
            if (pendingArrival && !IsDead && _snare == null)
            {
                // Settle grounded enemies onto the floor once before hiding so position matches standing guards from frame 0.
                if (!Flies && _characterController != null && _characterController.enabled)
                {
                    Physics.SyncTransforms();
                    _characterController.Move(new Vector3(0f, -0.35f, 0f));
                }

                if (_characterController != null)
                {
                    _characterController.enabled = false;
                }

                _arrival = ArrivalPhase.Pending;
                _arrivalTimer = 0f;
                SetPendingRenderersVisible(false);
                if (_visual != null)
                {
                    _visual.localScale = Vector3.zero;
                    _visual.localPosition = _restVisualLocalPos + Vector3.down * (Flies ? 0f : ArriveRiseDepth);
                }

                if (_healthBarFill != null)
                {
                    _healthBarFill.parent.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>Rises visibly out of a puff of violet echo smoke and shards, then enters combat once formed.</summary>
        public void BeginArrival(Material shards = null)
        {
            if (IsDead || _snare != null || _arrival == ArrivalPhase.Arriving)
            {
                return;
            }

            Material mat = shards != null ? shards : _debrisMaterial != null ? _debrisMaterial : ShardBurst.DefaultMaterial;
            if (_arrival == ArrivalPhase.Ready)
            {
                if (mat != null)
                {
                    ShardBurst.Spawn(mat, transform.position + Vector3.up * 0.9f, Vector3.up, MemoryArrivalColor, Color.white, 24, 5.2f, 0.2f);
                }

                SpawnArrivalSmokePlume();
                return;
            }

            _arrival = ArrivalPhase.Arriving;
            _arrivalTimer = 0f;
            _flashTimer = ArriveDuration * 0.55f;
            SetPendingRenderersVisible(true);
            if (_visual != null)
            {
                _visual.localScale = Vector3.zero;
                _visual.localPosition = _restVisualLocalPos + Vector3.down * (Flies ? 0f : ArriveRiseDepth);
            }

            if (mat != null)
            {
                ShardBurst.Spawn(mat, transform.position + Vector3.up * 0.9f, Vector3.up, MemoryArrivalColor, Color.white, 26, 5.4f, 0.22f);
            }

            SpawnArrivalSmokePlume();
        }

        void SpawnArrivalSmokePlume()
        {
            DustCloud smoke = EnsureFxDust(MemorySmokeLight, MemorySmokeDeep);
            if (smoke == null)
            {
                return;
            }

            // Ground violet echo ring + rising smoke column so proximity spawn-in reads unmistakably.
            Vector3 origin = transform.position;
            smoke.Ring(origin + Vector3.up * 0.14f, 1.65f, 22, 0.54f);
            for (int i = 0; i < 10; i++)
            {
                float angle = (i / 10f) * Mathf.PI * 2f;
                Vector3 basePos = origin + new Vector3(Mathf.Cos(angle) * 0.45f, 0.12f, Mathf.Sin(angle) * 0.45f);
                Vector3 topPos = origin + new Vector3(Mathf.Cos(angle) * 0.85f, 1.45f + (i % 3) * 0.35f, Mathf.Sin(angle) * 0.85f);
                smoke.Throw(basePos, topPos, 0.46f, 0.72f);
            }
        }

        void SetPendingRenderersVisible(bool visible)
        {
            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (_renderers[i] != null)
                    {
                        _renderers[i].enabled = visible;
                    }
                }
            }

            if (_hook != null)
            {
                foreach (Renderer r in _hook.GetComponentsInChildren<Renderer>(true))
                {
                    if (r != null)
                    {
                        r.enabled = visible;
                    }
                }
            }

            if (!visible && _aimLine != null)
            {
                _aimLine.SetActive(false);
            }
        }

        /// <summary>Leaves the stage cleanly (e.g. when the party reaches a boss), dissolving in shards if visible.</summary>
        public void Dissolve(Material shards = null)
        {
            if (!IsDead && _arrival != ArrivalPhase.Pending)
            {
                Material mat = shards != null ? shards : _debrisMaterial;
                if (mat != null)
                {
                    ShardBurst.Spawn(mat, transform.position + Vector3.up * 0.9f, Vector3.up, MemoryArrivalColor, _burstAccent, 18, 4.5f, 0.18f);
                }
            }

            Destroy(gameObject);
        }

        void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            _renderers = _visual != null ? _visual.GetComponentsInChildren<Renderer>() : GetComponentsInChildren<Renderer>();
            if (_visual != null)
            {
                _restVisualScale = _visual.localScale;
                _restVisualLocalPos = _visual.localPosition;
                _restVisualLocalRot = _visual.localRotation;
            }

            _prevYaw = transform.eulerAngles.y;

            _block = new MaterialPropertyBlock();
            _animated = GetComponentInChildren<Animator>() != null;
            _toon = _renderers.Length > 0 && _renderers[0].sharedMaterial != null && _renderers[0].sharedMaterial.HasProperty(FlashColorId);
            if (_renderers.Length > 0 && _renderers[0].sharedMaterial != null && !_toon)
            {
                _baseColor = _renderers[0].sharedMaterial.GetColor(BaseColorId);
            }

            SampleBurstColors();
            _lastPlayerHitTime = float.NegativeInfinity;
            _lastEchoHitTime = float.NegativeInfinity;
            Health = new Health(_config.MaxHealth);
            _healthBarState.Snap(Health.Fraction);
            CreateHealthBarChip();
            UpdateHealthBar();
            var facing = new Vector2(transform.forward.x, transform.forward.z);
            switch (_config)
            {
                case MeleeEnemyConfig melee:
                    _melee = new MeleeEnemyBrain(melee, facing) { CircleDirection = UnityEngine.Random.value < 0.5f ? -1f : 1f };
                    break;
                case RangedEnemyConfig ranged:
                    _ranged = new RangedEnemyBrain(ranged, facing);
                    break;
                case BossConfig boss:
                    _boss = new BossBrain(boss, facing);
                    break;
                case SnarebloomConfig snare:
                    _snare = new SnarebloomBrain(snare);
                    break;
                case PipbackConfig pip:
                    _pip = new PipbackBrain(pip, facing) { CircleDirection = UnityEngine.Random.value < 0.5f ? -1f : 1f };
                    break;
                default:
                    throw new InvalidOperationException($"{name}: unsupported enemy config {_config}.");
            }

            if (_aimLine != null)
            {
                _aimLine.SetActive(false);
            }

            CreateBossDust();
            CreateSnow();
            CreateForest();
            CreateStar();
            CreateGlint();
            CreateChain();
            CreateValley();
            UpdateHealthBarVisibility();
        }

        public bool IsShieldedFrom(in HitInfo hit) => !IsDead && TurnsAway(hit, HitMatchup.Evaluate(hit, _config, BuildMatchupContext(hit)));

        public bool ReceiveHit(in HitInfo hit)
        {
            if (IsDead || _melee != null && _melee.IsUnder)
            {
                return false;
            }

            if (_arrival == ArrivalPhase.Arriving)
            {
                FinishArrival();
            }

            HitMatchupContext matchupCtx = BuildMatchupContext(hit);
            HitMatchupResult matchup = HitMatchup.Evaluate(hit, _config, matchupCtx);

            if (TurnsAway(hit, matchup))
            {
                Deflect(hit);
                return false;
            }

            if (!ValleyLetsThrough(hit, out float share))
            {
                return false;
            }

            RecordHitSource(hit, matchup.TriggeredEchoBreak);
            if (matchup.TriggeredEchoBreak)
            {
                SoundPlayer.PlayCue(lib => lib.EchoBite, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.1f, worldPos: transform.position, rank: SoundRank.Player);
            }

            bool wasAttacking = (_melee != null && _melee.IsAttacking) || (_ranged != null && _ranged.IsTelegraphing);
            bool shelled = _melee != null && ((MeleeEnemyConfig)_config).HasShell;
            bool onItsShell = shelled && !_melee.IsTipped;
            bool shellCrushed = onItsShell && matchup.BreaksShell;
            float baseDamage = !shelled ? hit.Damage
                : hit.Damage * (onItsShell && !shellCrushed ? ((MeleeEnemyConfig)_config).ShellDamage : ((MeleeEnemyConfig)_config).BellyDamage);
            float damage = baseDamage * matchup.DamageMultiplier * share;
            float taken = _boss != null ? BossNumbers.Taken(damage) : damage;
            float beforeHealth = Health.Current;
            bool killed = Health.Damage(taken);
            _lastBlow = hit.Direction;
            Echo.Session.StageStats.Current?.RecordDamageDone(hit.AttackerIndex, beforeHealth - Health.Current, killed);
            FloatingText.Spawn(transform.position + Vector3.up * (_characterController.height + 0.4f),
                Mathf.RoundToInt(taken).ToString(), onItsShell && !shellCrushed ? ShellColor : hit.DisplayColor);
            bool reacts;
            if (onItsShell)
            {
                reacts = Shell(hit);
            }
            else
            {
                SwordSounds.Hit(hit, transform.position);
                // A light hit it shrugs off (mid-attack) still hurts and flashes, but neither moves nor stops it.
                bool interrupts = hit.Interrupts || matchup.ForcesInterrupt;
                reacts = _melee == null || _melee.TakeHit(interrupts);
                if (matchup.LongStagger && _melee != null && !_melee.IsTipped && !_melee.IsDazed)
                {
                    float longDuration = Mathf.Max(_config.ParriedStaggerDuration, _config.StaggerDuration * 2f);
                    if (_melee.StaggerLeft < longDuration)
                    {
                        _melee.Stagger(longDuration);
                    }

                    reacts = true;
                }
            }

            if (reacts || hit.IsHeavy && !onItsShell)
            {
                float knockback = _config.KnockbackSpeed * (hit.IsHeavy ? _config.HeavyKnockbackMultiplier : 1f);
                _knockback = new Vector2(hit.Direction.x, hit.Direction.z) * knockback;
                _reaction = (hit.Interrupts || matchup.ForcesInterrupt) ? HitReaction.Heavy : HitReaction.Light;
                _reactionTake++;
            }

            _hitStopTimer = hit.HitStop;
            _flashTimer = FlashDuration;
            UpdateHealthBar();

            // Crisp combat impact sparks, flare on heavy/finisher, guard-break shockwave, and scaled camera shake.
            Vector3 impact = transform.position + Vector3.up * (_characterController.height * 0.55f);
            bool guardShattered = (matchup.PiercesFrontGuard && matchupCtx.HasFrontGuard) || matchup.TriggeredEchoBreak;
            if (!onItsShell)
            {
                if (_debrisMaterial != null)
                {
                    Vector3 spray = -hit.Direction + Vector3.up * 0.55f;
                    int count = hit.IsHeavy ? 15 : hit.IsFinisher ? 11 : 6;
                    float size = hit.IsHeavy ? 0.14f : hit.IsFinisher ? 0.12f : 0.09f;
                    ShardBurst.Spawn(_debrisMaterial, impact, spray, hit.DisplayColor, Color.white, count, hit.IsHeavy ? 6.2f : 4.8f, size);
                }

                if ((hit.IsHeavy || hit.IsFinisher) && _glintMaterial != null)
                {
                    StarFlash.Spawn(_glintMaterial, impact, hit.IsHeavy ? 0.85f : 0.65f, 0.2f, StarHue.Gold);
                }

                if (guardShattered)
                {
                    CombatImpactVfx.SpawnGuardBreak(impact, hit.Direction, playAudio: true);
                }

                // None for a light blow: with two at it, the picture would never stand still.
                Echo.CameraRig.CameraShake.Add(guardShattered ? 0.42f : hit.IsHeavy ? 0.36f : hit.IsFinisher ? 0.24f : 0f);
            }

            if (killed)
            {
                Die();
                return wasAttacking;
            }

            if (_ranged != null)
            {
                if (matchup.LongStagger)
                {
                    _ranged.Stagger(Mathf.Max(_config.ParriedStaggerDuration, _config.StaggerDuration * 2f));
                }
                else
                {
                    _ranged.Stagger();
                }
            }

            ValleyWasStruck(hit);
            bool broken = false;
            if (_boss != null)
            {
                var bossConfig = (BossConfig)_config;
                float poise = damage * (hit.IsHeavy ? bossConfig.HeavyPoiseMultiplier : 1f);
                if (matchup.TriggeredEchoBreak)
                {
                    poise = Mathf.Max(poise, bossConfig.ParryPoiseDamage);
                }

                if (_boss.TakePoiseDamage(poise))
                {
                    broken = true;
                    SoundPlayer.PlayCue(lib => lib.ShieldCrack, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.04f, worldPos: transform.position);
                    if (!guardShattered)
                    {
                        CombatImpactVfx.SpawnGuardBreak(impact, hit.Direction, playAudio: false);
                    }

                    CameraShake.Add(0.45f);
                }
            }

            if (!onItsShell)
            {
                bool fullStagger = (_melee != null && reacts && (hit.Interrupts || matchup.ForcesInterrupt || matchup.LongStagger))
                    || _ranged != null
                    || (_boss != null && (broken || _boss.IsStunned));
                if (!fullStagger)
                {
                    Vector3 localHit = transform.InverseTransformDirection(hit.Direction);
                    _flinch.Trigger(localHit.x, localHit.z);
                    ApplyVisualPose();
                }
            }

            bool stillAttacking = (_melee != null && _melee.IsAttacking) || (_ranged != null && _ranged.IsTelegraphing);
            return broken || (wasAttacking && !stillAttacking);
        }

        HitMatchupContext BuildMatchupContext(in HitInfo hit)
        {
            Vector2 facing = _melee != null ? _melee.Facing
                : _ranged != null ? _ranged.Facing
                : _boss != null ? _boss.Facing
                : new Vector2(transform.forward.x, transform.forward.z);
            var blow = new Vector2(hit.Direction.x, hit.Direction.z);
            bool isFlanked = HitMatchup.IsFlankHit(facing, blow);

            bool isOpen = false;
            bool isRetreatingOrRecovering = false;
            bool isWindupOrAiming = false;
            bool isLurkingUnroused = false;
            bool hasFrontGuard = false;

            if (_melee != null)
            {
                var meleeConfig = (MeleeEnemyConfig)_config;
                isOpen = _melee.IsTipped || _melee.IsDazed || _melee.State == MeleeState.Recover || _melee.State == MeleeState.Stagger;
                bool backingOff = _melee.State == MeleeState.Chase && _melee.Velocity.sqrMagnitude > 0.01f && Vector2.Dot(_melee.Velocity, facing) < -0.1f;
                isRetreatingOrRecovering = _melee.State == MeleeState.Recover || backingOff;
                isWindupOrAiming = _melee.State == MeleeState.Windup;
                isLurkingUnroused = meleeConfig.Lurks && !IsRoused;
                hasFrontGuard = meleeConfig.CatchTime > 0f || _melee.IsCharging;
            }
            else if (_ranged != null)
            {
                var rangedConfig = (RangedEnemyConfig)_config;
                isOpen = _ranged.State == RangedState.Recover || _ranged.State == RangedState.Stagger;
                isRetreatingOrRecovering = _ranged.State == RangedState.Recover || _ranged.State == RangedState.Reposition;
                isWindupOrAiming = _ranged.State == RangedState.Aim;
                hasFrontGuard = rangedConfig.ClosedTurnsSmashes;
            }
            else if (_boss != null)
            {
                // The beat between two attacks of a row is no opening.
                bool rests = _boss.State == BossState.Recover && !_boss.Chain.IsRunning;
                isOpen = _boss.IsStunned || rests;
                isRetreatingOrRecovering = rests;
                isWindupOrAiming = _boss.IsTelegraphing;
            }

            float otherHitTime = hit.IsEcho ? _lastPlayerHitTime : _lastEchoHitTime;
            bool isEchoCrossfire = _config.EchoCrossfireWindow > 0f && (Time.time - otherHitTime) <= _config.EchoCrossfireWindow;

            return new HitMatchupContext(
                facing,
                blow,
                isOpen,
                isFlanked,
                isRetreatingOrRecovering,
                isWindupOrAiming,
                isLurkingUnroused,
                hasFrontGuard,
                isEchoCrossfire);
        }

        void RecordHitSource(in HitInfo hit, bool triggeredEchoBreak)
        {
            if (triggeredEchoBreak)
            {
                _lastPlayerHitTime = float.NegativeInfinity;
                _lastEchoHitTime = float.NegativeInfinity;
            }
            else if (hit.IsEcho)
            {
                _lastEchoHitTime = Time.time;
            }
            else
            {
                _lastPlayerHitTime = Time.time;
            }
        }

        /// <summary>
        /// A blow on a shelled one's lid: a heavy one from the ground gets under the rim and tips it over; anything else, a
        /// plunging smash above all, rings on it and stops nothing.
        /// </summary>
        /// <returns>True if it went over.</returns>
        bool Shell(in HitInfo hit)
        {
            Vector3 lid = transform.position + Vector3.up * (_characterController.height * 0.8f);
            if (hit.IsHeavy && hit.Kind != AttackKind.AerialHeavy)
            {
                Tip();
                return true;
            }

            SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.85f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: lid);
            if (_debrisMaterial != null)
            {
                ShardBurst.Spawn(_debrisMaterial, lid, Vector3.up, ShellColor, Color.white, hit.IsHeavy ? 12 : 5, 4f, 0.1f);
            }

            return false;
        }

        void Tip()
        {
            _melee.Tip();
            _reactionTake++;
            SoundPlayer.PlayCue(lib => lib.ShellFlip, volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: transform.position);
            CombatImpactVfx.SpawnGuardBreak(transform.position + Vector3.up * 0.6f, Vector3.up, playAudio: false);
            CameraShake.Add(0.36f);
        }

        /// <summary>A wave caught it: thrown along, hurt, and over on its back if it has a shell.</summary>
        public void Wash(Vector3 direction, float damage)
        {
            ReceiveHit(new HitInfo(damage, AttackKind.Heavy, 0, direction, 0.05f));
        }

        /// <summary>A player parried one of its attacks: a long stagger, or for the Bulwark a chunk of poise.</summary>
        void OnParried()
        {
            if (IsDead)
            {
                return;
            }

            YankIn();
            _hitStopTimer = Mathf.Max(_hitStopTimer, _config.ParriedHitStop);
            _reaction = HitReaction.Parried;
            _reactionTake++;
            if (_melee != null && ((MeleeEnemyConfig)_config).HasShell)
            {
                Tip();
            }
            else
            {
                _melee?.Stagger(_config.ParriedStaggerDuration);
            }

            _ranged?.Stagger(_config.ParriedStaggerDuration);
            if (_boss != null && _boss.TakePoiseDamage(((BossConfig)_config).ParryPoiseDamage))
            {
                CombatImpactVfx.SpawnGuardBreak(transform.position + Vector3.up * (_characterController.height * 0.55f), -transform.forward, playAudio: true);
                CameraShake.Add(0.42f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (IsDead)
            {
                UpdateDeath(dt);
                return;
            }

            if (_arrival == ArrivalPhase.Pending)
            {
                return;
            }

            if (_arrival == ArrivalPhase.Arriving)
            {
                UpdateArrival(dt);
                return;
            }

            _flashTimer -= dt;
            if (_hitStopTimer > 0f)
            {
                _hitStopTimer -= dt;
                UpdateColor();
                return;
            }

            if (dt <= 0f)
            {
                return;
            }

            if (transform.position.y < _config.KillHeight)
            {
                Drown();
                return;
            }

            if (_snare != null || _pip != null)
            {
                TickValley(dt);
                return;
            }

            _flinch.Tick(dt);
            EnemySenses senses = Sense();
            float hurry = 1f + _config.PressureHurry * Pressure;
            if (_boss != null)
            {
                TickBoss(dt, senses);
                UpdateGroundSpeed(dt, _boss.Velocity.magnitude);
                _footwork.Tick(Ahead, _boss.Velocity);
                UpdatePivotCue(dt, _leaping);
                UpdateMotion();
                UpdateColor();
                return;
            }

            Vector2 velocity;
            Vector2 facing;
            float desiredSpeed;
            if (_melee != null)
            {
                _melee.Hurry = hurry;
                _melee.Tick(dt, senses);
                PlayMeleeAudio();
                desiredSpeed = _melee.Velocity.magnitude;
                velocity = KeepOffEdges(MindTheStep(_melee.Velocity), _melee.IsAttacking);
                facing = _melee.Facing;
            }
            else
            {
                _ranged.Hurry = hurry;
                _ranged.Tick(dt, senses);
                PlayRangedAudio();
                desiredSpeed = _ranged.Velocity.magnitude;
                velocity = KeepOffEdges(_ranged.Velocity, false);
                facing = _ranged.Facing;
            }

            _knockback = Vector2.MoveTowards(_knockback, Vector2.zero, _config.KnockbackDeceleration * dt);
            velocity += _knockback;
            float hop = HopSpeed(velocity);
            _verticalSpeed = IsDown ? Fall(dt) : Flies ? Climb(dt) : hop > 0f ? hop : _characterController.isGrounded ? -2f : _verticalSpeed - Gravity * dt;
            _characterController.Move(new Vector3(velocity.x, _verticalSpeed, velocity.y) * dt);
            transform.rotation = Quaternion.LookRotation(new Vector3(facing.x, 0f, facing.y), Vector3.up);
            UpdateGroundSpeed(dt, desiredSpeed);
            _footwork.Tick(facing, _melee != null ? _melee.Velocity : _ranged.Velocity);
            UpdatePivotCue(dt, false);

            if (_melee != null && _melee.StrikeLiveThisTick)
            {
                StrikePlayers();
            }

            if (_ranged != null && _ranged.FiredThisTick)
            {
                Fire();
            }

            StirSnow(dt);
            StirForest(dt);
            StirGleaner();
            LeaveWake();
            UpdateTurn();
            UpdateMotion();
            UpdateColor();
        }

        /// <summary>The target's turns for this kind of enemy; null for the boss, which attacks when it likes.</summary>
        AttackTurns TurnsOf(PlayerController player)
        {
            return _melee != null || _pip != null ? player.MeleeTurns : _ranged != null ? player.RangedTurns : null;
        }

        /// <summary>Holds its target's turn while it attacks, and passes it on when the attack ends or is interrupted.</summary>
        void UpdateTurn()
        {
            bool attacking = _melee != null ? _melee.IsAttacking : _pip != null ? _pip.IsAttacking : _ranged != null && _ranged.IsTelegraphing;
            if (attacking && _turns == null && _target != null && !Tolls)
            {
                _turns = TurnsOf(_target);
                _turns.Claim(this, Time.time);
            }
            else if (!attacking)
            {
                ReleaseTurn();
            }
        }

        /// <summary>Whom it is after; null for nobody.</summary>
        public PlayerController Target => _target;

        /// <summary>How much denser the fight is meant to be than one for four, however many of them still stand.</summary>
        /// <summary>So much harder do they press than the party's size asks for: the later waves of the endless arena.</summary>
        public int ExtraPressure { get; set; }
        int Pressure => Mathf.Min(2, (_players != null ? Difficulty.Pressure(_players.Count) : 0) + ExtraPressure);

        void ReleaseTurn()
        {
            _turns?.Release(this, Time.time, _config.AttackTurnGap * (Difficulty.Together(_standing) ? _config.TurnGapTogether : 1f) * (1f - _config.PressureGap * Pressure));
            _turns = null;
        }

        void OnEnable() => Everyone.Add(this);

        void OnDisable()
        {
            Everyone.Remove(this);
            LetGoOfPrisoner();
            ReleaseTurn();
        }

        void LateUpdate()
        {
            if (_arrival == ArrivalPhase.Pending)
            {
                if (_healthBarFill != null && _healthBarFill.parent != null)
                {
                    _healthBarFill.parent.gameObject.SetActive(false);
                }

                return;
            }

            ShowBar();
            if (!Echo.Session.GamePause.IsPaused)
            {
                _healthBarState.Tick(Time.deltaTime);
            }

            ApplyHealthBarTransforms();
            UpdateHealthBarVisibility();
            ShowLaserTell();
            ShowGlint();
            ShowChain();
            ShowValley();

            // Keep the bar square to the fixed-yaw camera instead of turning with the body.
            if (_healthBarFill != null)
            {
                _healthBarFill.parent.rotation = Quaternion.identity;
            }
        }

        EnemySenses Sense()
        {
            PlayerController was = _target;
            _target = null;
            _standing = 0;
            if (SenseLure(out EnemySenses light))
            {
                return light;
            }

            float best = float.MaxValue;
            if (_players != null)
            {
                for (int i = 0; i < _players.Count; i++)
                {
                    PlayerController player = _players[i];
                    if (player == null || player.IsDead)
                    {
                        continue;
                    }

                    _standing++;
                    float distance = Vector3.Distance(player.transform.position, transform.position);
                    if (distance < best)
                    {
                        best = distance;
                        _target = player;
                    }
                }

                if (_standing > 2)
                {
                    best = OneOfMany(was);
                }
            }

            if (HasOrders)
            {
                _target = _prey;
                best = 0f;
            }

            float range = _alert ? float.MaxValue : IsRoused || IsRiled ? _config.DisengageRange : _config.AggroRange;
            if (_target == null || best > range)
            {
                _target = null;
                return EnemySenses.None;
            }

            if (OnErrand(out EnemySenses way))
            {
                return way;
            }

            Vector3 offset = _target.transform.position - transform.position;
            if (_melee != null)
            {
                _melee.ExtraRuns = Difficulty.Together(_standing) ? ((MeleeEnemyConfig)_config).ExtraRunsTogether : 0;
            }

            AttackTurns turns = TurnsOf(_target);
            int limit = _config.MaxAttackers + (Difficulty.Together(_standing) ? _config.ExtraAttackersTogether : 0);
            bool paired = HasOrders && _pairedSpacing > 0f;
            limit += (paired ? 1 : 0) + Mathf.Max(0, Pressure - 1);
            bool free = Tolls || IsRiled || turns == null || turns.MayAttack(this, Time.time, limit, paired ? _pairedSpacing : _config.AttackSpacing);
            return new EnemySenses(true, new Vector2(offset.x, offset.z), free);
        }

        /// <summary>
        /// Three or four stand there: it goes for whoever is near and has few after them already, so that nobody looks on while another is mobbed.
        /// </summary>
        /// <returns>How far away they are (m).</returns>
        float OneOfMany(PlayerController was)
        {
            float least = float.MaxValue, far = 0f;
            foreach (PlayerController player in _players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                float away = Vector3.Distance(player.transform.position, transform.position), cost = away - (player == was ? _config.StaysWithTarget : 0f);
                foreach (Enemy other in Everyone)
                {
                    cost += other != this && !other.IsDead && other._target == player ? _config.KeepsFromTaken : 0f;
                }

                if (cost < least)
                {
                    least = cost;
                    far = away;
                    _target = player;
                }
            }

            return far;
        }

        void StrikePlayers()
        {
            NewAttack(_melee.AttackId);

            MeleeAttack attack = ((MeleeEnemyConfig)_config).Attack(_melee.Attack);
            if (_melee.IsCasting)
            {
                Cast(attack);
                return;
            }

            if (Tolls && _melee.Attack == MeleeAttackKind.Lunge)
            {
                Toll();
                return;
            }

            StrikeLure(attack);
            // Whoever stands right under one that lets itself fall stops it with their head: what is just below it is struck as well.
            Vector3 below = Vector3.up * (Drops ? HeadRoom : 0f);
            Vector3 center = transform.TransformPoint(attack.HitboxCenter - below * 0.5f);
            int count = Physics.OverlapBoxNonAlloc(center, (attack.HitboxSize + below) * 0.5f, _overlaps, transform.rotation,
                Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var player = _overlaps[i].GetComponentInParent<PlayerController>();
                if (player == null || player.IsDead || _luring && player.Load != null || attack.Round > 0f && !ComesBy(attack, player.transform.position) || IsGleaner && !BladePasses(attack, player.transform.position) || !_hitThisAttack.Add(player))
                {
                    continue;
                }

                if (_melee.IsCharging)
                {
                    Ram(player, attack);
                    continue;
                }

                _hitStopTimer = Mathf.Max(_hitStopTimer, _config.HitLandedStop);
                if (IsGleaner)
                {
                    StrikeWithHook(player, attack);
                    continue;
                }

                bool hooks = _melee.Attack == MeleeAttackKind.Lunge && ((MeleeEnemyConfig)_config).Hooks;
                player.ReceiveHit(new IncomingHit(attack.Damage, hooks ? -transform.forward : attack.Round > 0f || Drops ? AwayFrom(player.transform.position) : transform.forward, attack.PlayerKnockbackSpeed,
                    parryable: true, parried: OnParried, drags: hooks));
            }
        }

        void Die()
        {
            bool kneel = _config.DeathStyle == EnemyDeathStyle.Kneel;
            bool shelled = _melee != null && ((MeleeEnemyConfig)_config).HasShell;
            bool large = _boss != null || (_characterController != null && _characterController.height > 2.4f);
            if (kneel)
            {
                SoundPlayer.PlayCue(lib => lib.PlateClose, volume: 0.78f, pitchJitter: 0.04f, cooldown: 0.06f, worldPos: transform.position);
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.55f, pitchJitter: 0.06f, cooldown: 0.06f, worldPos: transform.position);
            }
            else if (shelled)
            {
                SoundPlayer.PlayCue(lib => lib.ShellShatter, volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: transform.position);
            }
            else
            {
                SoundPlayer.PlayCue(lib => lib.BladeHit, volume: 0.85f, pitchJitter: 0.05f, cooldown: 0.04f, worldPos: transform.position);
            }

            _flashTimer = DeathFlashDuration;
            _hitStopTimer = kneel ? KneelKillHitStop : ExplodeKillHitStop;
            CameraShake.Add(kneel ? 0.26f : (large || shelled ? 0.48f : 0.28f));

            _melee?.Kill();
            _ranged?.Kill();
            _boss?.Kill();
            FinishLeap();
            HideForest();
            EndValley();
            _characterController.enabled = false;
            HideLaserTell();
            _deathTimer = 0f;
            _kneelMistEmitted = false;
            _dying = kneel ? Dying.Kneeling(large) : Dying.Breaking(_characterController.height);
            _lastBlow = Vector3.ClampMagnitude(new Vector3(_lastBlow.x, 0f, _lastBlow.z), 1f) * (_config.MoveSpeed > 0f ? _dying.Push : 0f);
            _smoothedGroundSpeed = 0f;
            GroundSpeed = 0f;
            _pivotPulseMove = false;
            _pivotBob = 0f;
            _pivotLean = 0f;
            _flinch.Reset();
            if (_visual != null)
            {
                _visual.localPosition = _restVisualLocalPos;
                _visual.localRotation = _restVisualLocalRot;
            }

            ReleaseTurn();
            UpdateMotion();
            UpdateColor();
            if (GivesMemory)
            {
                MemoryOrb.SpawnBurst(transform.position, _config.MaxHealth, _boss != null, _players, MemoryShare);
            }

            bool hasShell = _melee != null && ((MeleeEnemyConfig)_config).HasShell;
            HealthOrb.SpawnFromEnemy(transform.position, _config.MaxHealth, _boss != null, hasShell, _players);
            Died?.Invoke(this);
        }

        void UpdateArrival(float dt)
        {
            _arrivalTimer += dt;
            bool itsOwnWay = _config.AppearTime > 0f;
            float t = Mathf.Clamp01(_arrivalTimer / (itsOwnWay ? _config.AppearTime : ArriveDuration));
            float ease = itsOwnWay ? 1f : Mathf.SmoothStep(0f, 1f, t);
            if (itsOwnWay)
            {
                Motion = new EnemyMotion(EnemyMotions.Appear, _config.AppearTime);
            }

            if (_visual != null)
            {
                float riseDepth = Flies ? 0f : ArriveRiseDepth;
                _visual.localScale = _restVisualScale * ease;
                _visual.localPosition = Vector3.Lerp(_restVisualLocalPos + Vector3.down * riseDepth, _restVisualLocalPos, ease);
            }

            _flashTimer = Mathf.Max(0f, _flashTimer - dt);
            UpdateColor();
            if (t < 1f)
            {
                return;
            }

            FinishArrival();
        }

        void FinishArrival()
        {
            _arrival = ArrivalPhase.Ready;
            SetPendingRenderersVisible(true);
            if (_visual != null)
            {
                _visual.localScale = _restVisualScale;
                _visual.localPosition = _restVisualLocalPos;
            }

            if (_characterController != null)
            {
                _characterController.enabled = true;
            }

            if (_healthBarFill != null)
            {
                UpdateHealthBarVisibility();
            }
        }

        void PlayMeleeAudio()
        {
            MeleeState state = _melee.State;
            bool shelled = ((MeleeEnemyConfig)_config).HasShell;
            if (state != _prevMeleeState)
            {
                if (state == MeleeState.Windup && shelled)
                {
                    SoundPlayer.PlayCue(lib => lib.ClawTell, volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.06f, worldPos: transform.position, rank: SoundRank.Warning);
                }
                else if (state == MeleeState.Windup)
                {
                    // Steel is a longer, fuller sound than the rest.
                    float loud = _config.Voice == EnemyVoice.Steel ? 0.55f : 0.9f;
                    SoundPlayer.PlayCue(lib => EnemySounds.Tell(lib, _config.Voice), volume: loud, pitchJitter: 0.05f, cooldown: 0.08f, worldPos: transform.position, rank: SoundRank.Warning);
                }
                else if (state == MeleeState.Strike)
                {
                    if (shelled)
                    {
                        bool cut = _melee.Attack == MeleeAttackKind.Cut;
                        SoundPlayer.PlayCue(lib => cut ? lib.Cut : lib.ClawSnap, volume: 0.85f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: transform.position);
                    }
                    else
                    {
                        bool cut = _melee.Attack == MeleeAttackKind.Cut;
                        SoundPlayer.PlayCue(lib => EnemySounds.Strike(lib, _config.Voice, cut), volume: 0.85f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: transform.position);
                    }
                }
                else if (state == MeleeState.Chase && shelled)
                {
                    // Its many feet as it sets off. Of several at once only one is heard.
                    SoundPlayer.PlayCue(lib => lib.Scuttle, volume: 0.8f, pitchJitter: 0.05f, cooldown: 0.3f, worldPos: transform.position, rank: SoundRank.Small);
                }

                _prevMeleeState = state;
            }

            if (_wasTipped && !_melee.IsTipped && !IsDead)
            {
                SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.7f, pitchJitter: 0.03f, cooldown: 0.06f, worldPos: transform.position);
            }

            _wasTipped = _melee.IsTipped;
        }

        void PlayRangedAudio()
        {
            RangedState state = _ranged.State;
            if (state != _prevRangedState)
            {
                if (state == RangedState.Aim)
                {
                    SoundPlayer.PlayCue(lib => EnemySounds.Tell(lib, _config.Voice), volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.06f, worldPos: transform.position, rank: SoundRank.Warning);
                }

                _prevRangedState = state;
            }
        }

        void UpdateDeath(float dt)
        {
            if (_healthBarFill != null)
            {
                _healthBarFill.parent.gameObject.SetActive(false);
            }

            _flashTimer = Mathf.Max(0f, _flashTimer - dt);
            if (_hitStopTimer > 0f)
            {
                _hitStopTimer -= dt;
                UpdateColor();
                return;
            }

            _deathTimer += dt;
            SinkDead(dt);
            if (!_shattered)
            {
                SlideAlongTheBlow(dt);
                RingTheKnee();
                SpillOut();
                if (_deathTimer >= _dying.BreaksAt)
                {
                    Shatter();
                }
            }

            UpdateColor();
            if (_deathTimer >= _dying.BreaksAt + GoneAfterBreaking)
            {
                Destroy(gameObject);
            }
        }

        /// <summary>It goes the way the last blow went, until that is spent or something stands there. What is rooted stays.</summary>
        void SlideAlongTheBlow(float dt)
        {
            Vector3 step = _lastBlow * (Mathf.Clamp01(1f - _deathTimer / Dying.PushTime) * dt);
            if (step.sqrMagnitude < 1e-8f)
            {
                return;
            }

            float body = _characterController.radius;
            if (!Physics.Raycast(transform.position + Vector3.up * (_characterController.height * 0.4f), step, body + step.magnitude, Physics.AllLayers, QueryTriggerInteraction.Ignore))
            {
                transform.position += step;
            }
        }

        /// <summary>A guard's knee meets the ground.</summary>
        void RingTheKnee()
        {
            if (_config.DeathStyle != EnemyDeathStyle.Kneel || _kneelMistEmitted || _deathTimer < _dying.DownAt)
            {
                return;
            }

            _kneelMistEmitted = true;
            bool large = _boss != null || _characterController.height > 2.4f;
            EnsureFxDust(KneelMistGold, KneelMistViolet)?.Ring(transform.position + Vector3.up * 0.12f, large ? 2.4f : 1.55f, large ? 32 : 20, large ? 0.52f : 0.36f);
        }

        void Shatter()
        {
            _shattered = true;
            if (_visual != null)
            {
                _visual.localScale = Vector3.zero;
            }

            bool shelled = _melee != null && ((MeleeEnemyConfig)_config).HasShell;
            if (shelled)
            {
                SoundPlayer.PlayCue(lib => lib.ShellShatter, volume: 0.95f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: transform.position);
            }
            else
            {
                SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.92f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: transform.position);
            }

            Material debris = _debrisMaterial != null ? _debrisMaterial : ShardBurst.DefaultMaterial;
            if (debris == null)
            {
                return;
            }

            bool large = _boss != null || (_characterController != null && _characterController.height > 2.4f);
            // 3-layer Mill Hare–grade shatter: settled body chunks, accent plates, and violet core sparks.
            ShardBurst.Spawn(debris, transform.position + Vector3.up * 0.35f, Vector3.up,
                _burstPrimary, _burstHighlight, large ? 48 : 28, large ? 7.2f : 5.6f, large ? 0.42f : 0.28f, settle: true);
            ShardBurst.Spawn(debris, transform.position + Vector3.up * 0.6f, Vector3.up,
                _burstAccent, Color.Lerp(_burstAccent, Color.white, 0.35f), large ? 22 : 14, large ? 7.8f : 6.2f, large ? 0.28f : 0.19f, settle: true);
            ShardBurst.Spawn(debris, transform.position + Vector3.up * 0.95f, Vector3.up,
                CoreSparkDark, CoreSparkLight, large ? 24 : 14, large ? 8.8f : 7.6f, large ? 0.22f : 0.16f, settle: false);
        }

        DustCloud EnsureFxDust(Color light, Color dark)
        {
            if (_fxDust == null)
            {
                Material debris = _debrisMaterial != null ? _debrisMaterial : ShardBurst.DefaultMaterial;
                if (debris != null)
                {
                    _fxDust = new DustCloud(transform.parent, debris, light, dark, 80);
                }
            }

            return _fxDust;
        }

        void UpdateGroundSpeed(float dt, float desiredSpeed)
        {
            float actualSpeed = desiredSpeed;
            if (_characterController != null && _characterController.enabled)
            {
                Vector3 v = _characterController.velocity;
                actualSpeed = new Vector2(v.x, v.z).magnitude;
                if (_knockback.sqrMagnitude > 0.01f)
                {
                    actualSpeed = Mathf.Min(actualSpeed, desiredSpeed);
                }
            }

            float blend = 1f - Mathf.Exp(-14f * Mathf.Max(dt, 0f));
            _smoothedGroundSpeed = Mathf.Lerp(_smoothedGroundSpeed, actualSpeed, blend);
            if (_smoothedGroundSpeed < 0.02f && actualSpeed < 0.02f)
            {
                _smoothedGroundSpeed = 0f;
            }

            GroundSpeed = _smoothedGroundSpeed;
        }

        /// <summary>The way it faces, on the ground.</summary>
        Vector2 Ahead => new Vector2(transform.forward.x, transform.forward.z);

        void UpdatePivotCue(float dt, bool suppressed)
        {
            float currentYaw = transform.eulerAngles.y;
            float yawDelta = Mathf.DeltaAngle(_prevYaw, currentYaw);
            _prevYaw = currentYaw;
            _pivotTurnRate = dt > 1e-5f ? Mathf.Abs(yawDelta) / dt : 0f;
            _pivotDustCooldown = Mathf.Max(0f, _pivotDustCooldown - dt);

            bool pivoting = !suppressed && _pivotTurnRate > PivotTurnThreshold && GroundSpeed < EnemyMotions.MovingSpeed;
            if (pivoting)
            {
                _pivotStepPhase += dt * 11f;
                float bob = Mathf.Abs(Mathf.Sin(_pivotStepPhase)) * 0.045f;
                float lean = Mathf.Sign(yawDelta) * Mathf.Sin(_pivotStepPhase) * 3.8f;
                float lerp = 1f - Mathf.Exp(-16f * dt);
                _pivotBob = Mathf.Lerp(_pivotBob, bob, lerp);
                _pivotLean = Mathf.Lerp(_pivotLean, lean, lerp);
                _pivotPulseMove = Mathf.Sin(_pivotStepPhase) > 0.15f;

                bool heavyGuard = _config.DeathStyle == EnemyDeathStyle.Kneel || _boss != null || (_characterController != null && _characterController.height > 2.1f);
                if (heavyGuard && _pivotDustCooldown <= 0f)
                {
                    _pivotDustCooldown = 0.28f;
                    Vector3 side = transform.right * (yawDelta >= 0f ? 1f : -1f);
                    Vector3 foot = transform.position + side * 0.42f + Vector3.up * 0.05f;
                    EnsureFxDust(new Color(0.84f, 0.78f, 0.72f), new Color(0.58f, 0.54f, 0.52f))
                        ?.Throw(foot, foot - side * 0.36f - transform.forward * 0.2f + Vector3.up * 0.12f, 0.22f, 0.38f);
                }
            }
            else
            {
                float decay = 1f - Mathf.Exp(-12f * dt);
                _pivotBob = Mathf.Lerp(_pivotBob, 0f, decay);
                _pivotLean = Mathf.Lerp(_pivotLean, 0f, decay);
                _pivotPulseMove = false;
            }

            ApplyVisualPose();
        }

        void ApplyVisualPose()
        {
            if (_visual == null || IsDead || _arrival != ArrivalPhase.Ready)
            {
                return;
            }

            Vector3 flinchEuler = _flinch.LocalEulerOffset;
            _visual.localPosition = _restVisualLocalPos + Vector3.up * _pivotBob + _flinch.LocalPositionOffset;
            if (_boss != null && !_animated)
            {
                _visual.localRotation = Quaternion.Euler((_boss.IsStunned ? 25f : 0f) + flinchEuler.x, 0f, _pivotLean + flinchEuler.z);
            }
            else
            {
                _visual.localRotation = _restVisualLocalRot * Quaternion.Euler(flinchEuler.x, 0f, _pivotLean + flinchEuler.z);
            }
        }

        void SampleBurstColors()
        {
            Color? foundAccent = null;
            Color darkBody = default;
            Color lightBody = default;
            float minLum = float.MaxValue;
            float maxLum = -1f;
            int bodySamples = 0;

            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null)
                {
                    continue;
                }

                Material[] mats = r.sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    if (mat == null || !mat.HasProperty(BaseColorId))
                    {
                        continue;
                    }

                    bool isAccent = mat.shader != null && mat.shader.name.Contains("Glow")
                        || mat.name.EndsWith("_echo", StringComparison.OrdinalIgnoreCase);
                    if (isAccent && !foundAccent.HasValue)
                    {
                        foundAccent = mat.GetColor(BaseColorId);
                    }
                }

                Mesh mesh = r is SkinnedMeshRenderer skinned ? skinned.sharedMesh
                    : r.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
                if (mesh == null || !mesh.isReadable)
                {
                    continue;
                }

                Color32[] colors = mesh.colors32;
                if (colors == null || colors.Length == 0)
                {
                    continue;
                }

                int step = Mathf.Max(1, colors.Length / 32);
                for (int c = 0; c < colors.Length; c += step)
                {
                    Color col = colors[c];
                    float lum = 0.2126f * col.r + 0.7152f * col.g + 0.0722f * col.b;
                    if (lum < 0.08f)
                    {
                        continue;
                    }

                    bodySamples++;
                    if (lum < minLum)
                    {
                        minLum = lum;
                        darkBody = col;
                    }

                    if (lum > maxLum)
                    {
                        maxLum = lum;
                        lightBody = col;
                    }
                }
            }

            if (foundAccent.HasValue)
            {
                _burstAccent = foundAccent.Value;
            }
            else if (!_toon)
            {
                _burstAccent = _baseColor;
            }

            if (bodySamples > 0)
            {
                _burstPrimary = darkBody;
                _burstHighlight = lightBody;
            }
            else if (!_toon)
            {
                _burstPrimary = Color.Lerp(_baseColor, Color.black, 0.25f);
                _burstHighlight = Color.Lerp(_baseColor, Color.white, 0.35f);
            }
            else
            {
                _burstPrimary = Color.Lerp(_burstAccent, new Color(0.28f, 0.26f, 0.34f), 0.55f);
                _burstHighlight = Color.Lerp(_burstAccent, Color.white, 0.4f);
            }
        }

        void CreateHealthBarChip()
        {
            if (_healthBarFill == null || _healthBarFill.parent == null)
            {
                return;
            }

            Transform existing = _healthBarFill.parent.Find("Chip Fill");
            if (existing != null)
            {
                _chipFill = existing;
                return;
            }

            var fillFilter = _healthBarFill.GetComponent<MeshFilter>();
            var fillRenderer = _healthBarFill.GetComponent<Renderer>();
            GameObject chipObject;
            if (fillFilter != null && fillFilter.sharedMesh != null)
            {
                chipObject = new GameObject("Chip Fill");
                chipObject.AddComponent<MeshFilter>().sharedMesh = fillFilter.sharedMesh;
                chipObject.AddComponent<MeshRenderer>();
            }
            else
            {
                chipObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
                chipObject.name = "Chip Fill";
                Collider col = chipObject.GetComponent<Collider>();
                if (col != null)
                {
                    Destroy(col);
                }
            }

            _chipFill = chipObject.transform;
            _chipFill.SetParent(_healthBarFill.parent, false);

            var chipRenderer = chipObject.GetComponent<Renderer>();
            if (chipRenderer != null)
            {
                if (fillRenderer != null && fillRenderer.sharedMaterial != null)
                {
                    chipRenderer.sharedMaterial = fillRenderer.sharedMaterial;
                }

                chipRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                chipRenderer.receiveShadows = false;
                var chipBlock = new MaterialPropertyBlock();
                Material mat = chipRenderer.sharedMaterial;
                if (mat == null || mat.HasProperty(BaseColorId))
                {
                    chipBlock.SetColor(BaseColorId, ChipBarColor);
                }
                else if (mat.HasProperty(ColorId))
                {
                    chipBlock.SetColor(ColorId, ChipBarColor);
                }

                chipRenderer.SetPropertyBlock(chipBlock);
            }

            ApplyHealthBarTransforms();
        }

        void UpdateHealthBar()
        {
            if (Health == null)
            {
                return;
            }

            _healthBarState.SetFraction(Health.Fraction);
            ApplyHealthBarTransforms();
        }

        void ApplyHealthBarTransforms()
        {
            if (_healthBarFill == null)
            {
                return;
            }

            float current = _healthBarState.CurrentFraction;
            Vector3 fillScale = _healthBarFill.localScale;
            fillScale.x = current;
            _healthBarFill.localScale = fillScale;
            Vector3 fillPosition = _healthBarFill.localPosition;
            fillPosition.x = (current - 1f) * 0.5f;
            _healthBarFill.localPosition = fillPosition;

            if (_chipFill != null)
            {
                float chip = _healthBarState.ChipFraction;
                float chipZ = fillPosition.z + 0.05f;
                float chipScaleZ = Mathf.Min(0.08f, fillScale.z * 0.6f);
                _chipFill.localScale = new Vector3(chip, fillScale.y, chipScaleZ);
                _chipFill.localPosition = new Vector3((chip - 1f) * 0.5f, fillPosition.y, chipZ);
            }
        }

        void UpdateHealthBarVisibility()
        {
            if (_healthBarFill == null || _healthBarFill.parent == null || Health == null)
            {
                return;
            }

            if (IsDead || _arrival != ArrivalPhase.Ready || (_melee != null && _melee.IsUnder))
            {
                _healthBarFill.parent.gameObject.SetActive(false);
                return;
            }

            bool hidesUntilFound = _melee != null && (((MeleeEnemyConfig)_config).Lurks || ((MeleeEnemyConfig)_config).Digs);
            bool show = EnemyHealthBarState.ShouldShow(Health.Fraction, IsDead, IsRoused, hidesUntilFound);
            _healthBarFill.parent.gameObject.SetActive(show);
        }

        void UpdateMotion()
        {
            if (IsDead)
            {
                Motion = _dying.Motion;
                return;
            }

            if (ValleyMotion(out EnemyMotion own))
            {
                Motion = own;
                return;
            }

            float animSpeed = _pivotPulseMove ? EnemyMotions.MovingSpeed + 0.15f : GroundSpeed;
            if (_melee != null)
            {
                var melee = (MeleeEnemyConfig)_config;
                Motion = _melee.IsTipped && !IsDead
                    ? EnemyMotions.Tipped(_melee.StaggerTime, _melee.StaggerLeft, melee.RightingTime, _reactionTake)
                    : _melee.IsDazed && !IsDead ? new EnemyMotion(EnemyMotions.Dazed, melee.WallDazeTime)
                    : EnemyMotions.Melee(_melee.State, _melee.Attack, animSpeed, melee, _reaction, _melee.CurrentStagger, _reactionTake, _melee.CurrentWindup, _footwork.Way);
            }
            else if (_ranged != null)
            {
                Motion = EnemyMotions.Ranged(_ranged.State, animSpeed, (RangedEnemyConfig)_config, _reaction, _reactionTake, _footwork.Way);
            }
            else if (_boss != null)
            {
                BossState state = _boss.State;
                if (state == BossState.Sweep || state == BossState.SlamLeap || state == BossState.Charge)
                {
                    _lastBossAttack = state;
                }

                Motion = EnemyMotions.Boss(state, _lastBossAttack, animSpeed, BossNumbers.RealTime(_boss.CurrentWindup, _boss.CurrentWindup), BossNumbers.RealTime(_boss.RecoverTime), (BossConfig)_config);
            }
        }

        void UpdateColor()
        {
            if (_toon)
            {
                UpdateFlash();
                return;
            }

            Color color = _baseColor;
            if (_flashTimer > 0f)
            {
                color = Color.white;
            }
            else if (_melee != null && _melee.IsTelegraphing)
            {
                // Pulses faster as the lunge approaches.
                float progress = _melee.WindupProgress;
                float pulse = 0.5f + 0.5f * Mathf.Sin(progress * progress * 40f);
                color = Color.Lerp(_baseColor, TelegraphColor, 0.35f + 0.65f * pulse * progress);
            }
            else if (_ranged != null && _ranged.IsTelegraphing)
            {
                color = Color.Lerp(_baseColor, TelegraphColor, 0.6f);
            }
            else if (_boss != null)
            {
                color = BossColor();
            }

            _block.SetColor(BaseColorId, color);
            foreach (Renderer meshRenderer in _renderers)
            {
                meshRenderer.SetPropertyBlock(_block);
            }
        }

        /// <summary>Toon models: a white hit flash, and faint tints as a second cue behind the body's telegraphs.</summary>
        void UpdateFlash()
        {
            Color flash = new Color(1f, 1f, 1f, 0f);
            if (_flashTimer > 0f)
            {
                flash = new Color(1f, 1f, 1f, 0.85f);
            }
            else if (_melee != null && _melee.IsTelegraphing)
            {
                float progress = _melee.WindupProgress;
                float pulse = 0.5f + 0.5f * Mathf.Sin(progress * progress * 40f);
                flash = Tint(ToonSwingTint, 0.25f * pulse * progress);
            }
            else if (ValleyTint(out Color tint))
            {
                flash = tint;
            }
            else if (IsRiled)
            {
                flash = Tint(RiledTint, 0.2f + 0.12f * Mathf.Sin(Time.time * 14f));
            }
            else if (_ranged != null && _ranged.IsTelegraphing)
            {
                flash = Tint(ToonLaserTint, 0.28f * Mathf.Clamp01(_ranged.AimElapsed / Mathf.Max(0.01f, ((RangedEnemyConfig)_config).AimTime)));
            }
            else if (_boss != null)
            {
                flash = BossFlash();
            }

            _block.SetColor(FlashColorId, flash);
            foreach (Renderer meshRenderer in _renderers)
            {
                meshRenderer.SetPropertyBlock(_block);
            }
        }

        static Color Tint(Color color, float amount)
        {
            color.a = amount;
            return color;
        }

        void OnDrawGizmosSelected()
        {
            if (_config is MeleeEnemyConfig melee)
            {
                Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.5f);
                Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
                Gizmos.DrawWireCube(melee.HitboxCenter, melee.HitboxSize);
                Gizmos.DrawWireCube(melee.Cut.HitboxCenter, melee.Cut.HitboxSize);
            }
        }
    }
}
