using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Echoes;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.Vfx;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The customs machine in the scene: runs the <see cref="CustomsMachineBrain"/>, marches briskly behind its shield
    /// within the yard, poses the model from its takes, stops blows with its shield and takes the ones that get past.
    /// Three heavy blows break the shield, but not one it has seen coming; a blow from behind rings the bell on its back and
    /// swings it open. What it is about to do shows on its body alone. Its flying shield is in the other half of this class.
    /// </summary>
    public sealed partial class CustomsMachine : MonoBehaviour, IHittable
    {
        [SerializeField] CustomsMachineConfig _config;
        [SerializeField] ShieldConfig _shield;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("Away from its yard, on open round ground: how far that reaches from where it stands (m). 0: at home.")]
        [Min(0f)] [SerializeField] float _openGround;

        [Header("Model")]
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip _wake;
        [SerializeField] AnimationClip _brace;
        [SerializeField] AnimationClip _bash;
        [SerializeField] AnimationClip _stagger;
        [SerializeField] AnimationClip _shutdown;

        [Tooltip("Whole attacks, wind-up and all: Art/Blender/Claude/CustomsMachine.")]
        [SerializeField] AnimationClip _slam;
        [SerializeField] AnimationClip _round;
        [SerializeField] AnimationClip _charge;
        [SerializeField] AnimationClip _throw;

        [Tooltip("The shield's bone: tilts with every crack, and is gone while the shield is broken.")]
        [SerializeField] Transform _shieldBone;
        [SerializeField] Transform _bellBone;

        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;

        [SerializeField] BossBar _bar;

        const float StrideStepDistance = 1.65f;

        /// <summary>On open ground its middle stays this far inside the edge (m).</summary>
        const float EdgeKeep = 1.2f;

        /// <summary>From one attack of a row straight on to the next it blends into its guard for this long (s): within the beat between them.</summary>
        const float RowFade = 0.14f;

        // The splinters of the players' echoes circle it this far out (m).
        const float SplintersOut = 1.7f;

        /// <summary>How fast the jolt of a stopped blow goes out of it again (shares a second).</summary>
        const float JoltFades = 4.5f;

        static readonly Color Navy = new Color(0.18f, 0.31f, 0.61f);
        static readonly Color Brass = new Color(0.87f, 0.66f, 0.31f);
        static readonly Color Dust = new Color(0.72f, 0.64f, 0.56f);
        static readonly Color Sand = new Color(0.93f, 0.86f, 0.74f);
        static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
        static readonly Color Violet = new Color(0.62f, 0.28f, 1f);

        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly RaycastHit[] _rayHits = new RaycastHit[16];
        readonly VariantPicker _stepPicker = new VariantPicker();

        CustomsMachineBrain _brain;
        ShieldGuard _guard;
        Health _health;
        BossProgress _progress;
        ClipPoser _poser;
        StarFlash _glint;
        StarFlash _heavySign;
        DustCloud _dust;
        HitReel _reel;
        readonly SteadyCount _wayLeft = new SteadyCount();
        CapsuleCollider _bodyCollider;
        BossStrain _strain;

        Vector3 _shieldScale;
        Vector3 _modelRestPos;
        Quaternion _modelRestRot = Quaternion.identity;
        float _homeY;
        float _bodyRadius = 0.85f;
        float _bellSwing;
        float _jolt;
        float _strideDistance;
        float _stridePhase;
        float _smoothedMoveBlend;
        int _strideFoot = 1;

        public CustomsMachineBrain Brain => _brain;
        public ShieldGuard Guard => _guard;
        public Health Health => _health;
        public CustomsMachineConfig Config => _config;
        public StarFlash Glint => _glint;
        public StarFlash HeavySign => _heavySign;
        public bool IsDown => _brain.Phase == MachinePhase.Down;

        /// <summary>Players its shield has caught, for tests and tuning.</summary>
        public int HitsDealt { get; private set; }

        /// <summary>Blows from behind that opened it.</summary>
        public int BellsRung { get; private set; }

        /// <summary>Blows it saw coming and caught on its set shield.</summary>
        public int BlowsRead { get; private set; }

        void Awake()
        {
            if (_openGround > 0f)
            {
                _config = Instantiate(_config);
                _config.MaxRoamRadius = _openGround - EdgeKeep;
                _config.RoamHalfExtents = Vector2.one * _config.MaxRoamRadius;
            }

            _homeY = transform.position.y;
            _bodyCollider = GetComponent<CapsuleCollider>();
            if (_bodyCollider != null)
            {
                _bodyRadius = Mathf.Max(0.4f, _bodyCollider.radius);
            }

            _brain = new CustomsMachineBrain(_config, _shield.TurnSpeed, transform.position, transform.forward, Random.Range(1, int.MaxValue));
            _guard = new ShieldGuard(_shield);
            _health = new Health(_config.MaxHealth);
            _progress = new BossProgress();
            _poser = new ClipPoser(_animator, "Customs Machine");
            _glint = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
            _heavySign = StarFlash.Create(transform, _glintMaterial, StarHue.Ember);
            _dust = new DustCloud(transform.parent, _debrisMaterial, Sand, Dust, 220);
            _reel = new HitReel(_animator.gameObject);
            PrepareZones();
            _shieldScale = _shieldBone.localScale;
            if (_animator != null && _animator.transform != transform)
            {
                _modelRestPos = _animator.transform.localPosition;
                _modelRestRot = _animator.transform.localRotation;
            }

            MeasureShield();
            _strain = BossStrain.On(Bone(_animator.transform, "Body"), SplintersOut, () => _joinManager.Players.Count);
            _brain.FreeWay = FreeWay;
            _bar.Hide();
            Present();
        }

        void OnDestroy()
        {
            _poser?.Destroy();
            if (_openGround > 0f)
            {
                Destroy(_config);
            }
        }

        /// <summary>Somebody walked in.</summary>
        public void Begin()
        {
            int players = _joinManager.Players.Count;
            _health = new Health(BossNumbers.Health(_config.MaxHealth, _config.PartnerHealth, players));
            _health.Set(_health.Max * _progress.Start);
            _brain.Together = Difficulty.Together(players);
            _brain.HealthLeft = _health.Fraction;
            _brain.Chain.Set();
            _wayLeft.Reset();
            _brain.Wake();
            _bar.Show(_health.Fraction);
        }

        /// <summary>After a wipe: whole, back at its post, and asleep again.</summary>
        public void ResetFight()
        {
            _brain.Reset();
            _guard = new ShieldGuard(_shield);
            _progress.Lost(_health.Fraction);
            _health.Restore();
            _strain.Clear();
            _reel.Clear();
            _away = 0f;
            _wary = 0f;
            _strideDistance = 0f;
            _stridePhase = 0f;
            _smoothedMoveBlend = 0f;
            _wild = false;
            _jolt = 0f;
            _ease = 0f;
            _wayLeft.Reset();
            _bar.Hide();
            transform.position = new Vector3(_brain.HomePosition.x, _homeY, _brain.HomePosition.y);
            Present();
        }

        public bool IsShieldedFrom(in HitInfo hit) =>
            !_brain.IsOpenForDamage && !_brain.IsBare && !_brain.IsShieldAside && !_guard.IsBroken
            && FacingGuard.Stops(_brain.Facing, new Vector2(hit.Direction.x, hit.Direction.z), _shield.Cover);

        public bool ReceiveHit(in HitInfo hit)
        {
            if (_brain.Phase == MachinePhase.Asleep || IsDown)
            {
                return false;
            }

            // An echo leaves its splinters whatever it strikes, also in the middle of the shield.
            _strain.Strike(hit);
            bool attacking = _brain.IsAttacking;
            var way = new Vector2(hit.Direction.x, hit.Direction.z);
            if (!_brain.IsOpenForDamage && !_brain.IsBare && !_brain.IsShieldAside)
            {
                // A blow it has watched being raised meets a set shield. It can't read an echo.
                bool plunging = hit.Kind == AttackKind.AerialHeavy;
                bool read = !hit.IsEcho && (plunging || hit.Kind == AttackKind.Heavy) && _brain.Reads(hit.AttackerIndex, plunging);
                int heavyPower = read || !hit.IsHeavy ? 0 : hit.IsChargedHeavy ? 2 : 1;
                GuardResult result = _guard.Take(_brain.Facing, way, heavyPower);
                if (result != GuardResult.Through)
                {
                    bool stopped = Stop(result) && attacking;
                    if (hit.AttackerIndex >= 0 && result != GuardResult.Broken)
                    {
                        AnswerBlow(hit, read);
                    }

                    return stopped;
                }
            }

            float beforeHealth = _health.Current;
            float taken = BossNumbers.Taken(hit.Damage);
            bool defeated = _health.Damage(taken);
            _brain.Hurt(hit.Damage);
            _brain.HealthLeft = _health.Fraction;
            Echo.Session.StageStats.Current?.RecordDamageDone(hit.AttackerIndex, beforeHealth - _health.Current, defeated);
            _reel.Hit(hit.HitStop);
            FloatingText.Spawn(transform.position + Vector3.up * 2.9f, Mathf.RoundToInt(taken).ToString(), hit.DisplayColor);
            _bar.Show(_health.Fraction);
            if (_health.IsDead)
            {
                SwordSounds.Hit(hit, transform.position);
                SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.04f, worldPos: transform.position);
                _brain.Defeat();
                _strain.Clear();
                _bar.Hide();
                CameraShake.Add(0.9f);
                Material debris = _debrisMaterial != null ? _debrisMaterial : ShardBurst.DefaultMaterial;
                ShardBurst.Spawn(debris, transform.position + Vector3.up * 0.25f, Vector3.up, Brass, Dust, 38, 7f, 0.36f, settle: true);
                ShardBurst.Spawn(debris, transform.position + Vector3.up * 0.7f, Vector3.up, Navy, Brass, 22, 6.2f, 0.28f, settle: true);
                ShardBurst.Spawn(debris, transform.position + Vector3.up * 1.15f, Vector3.up, Violet, Color.white, 24, 8.5f, 0.22f, settle: false);
                return attacking;
            }

            // With its shield elsewhere it can be hurt from the front as well, but the bell is on its back.
            if (FacingGuard.Stops(_brain.Facing, way, _shield.Cover) || !_brain.RingBell(hit.IsEcho))
            {
                SwordSounds.Hit(hit, transform.position);
                return false;
            }

            BellsRung++;
            SoundPlayer.PlayCue(lib => lib.RearBell, volume: 0.95f, pitchJitter: 0f, cooldown: 0.04f, worldPos: _bellBone.position, duckAmbience: true);
            _bellSwing = 1f;
            ShardBurst.Spawn(_debrisMaterial, _bellBone.position, -transform.forward + Vector3.up * 0.4f, Brass, hit.IsEcho ? Violet : Color.white, hit.IsEcho ? 26 : 14, 5.5f, 0.18f);
            CameraShake.Add(0.3f);
            return attacking;
        }

        /// <summary>Whoever rang its shield has its eye now. A blow it saw coming it pays back at once.</summary>
        void AnswerBlow(in HitInfo hit, bool read)
        {
            _brain.Provoke(hit.IsEcho ? CustomsMachineBrain.EchoIdOffset + hit.AttackerIndex : hit.AttackerIndex);
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            if (read && hit.AttackerIndex < players.Count && players[hit.AttackerIndex] != null)
            {
                BlowsRead++;
                _brain.Riposte(players[hit.AttackerIndex].transform.position);
            }
        }

        /// <summary>The shield took it. True if that broke the shield.</summary>
        bool Stop(GuardResult result)
        {
            bool broken = result == GuardResult.Broken;
            if (result != GuardResult.Blocked)
            {
                ShardBurst.Spawn(_debrisMaterial, transform.position + transform.forward + Vector3.up * 1.2f, transform.forward + Vector3.up * 0.4f, Navy, Brass,
                    broken ? 34 : 10, broken ? 8f : 4.5f, broken ? 0.38f : 0.18f);
                CameraShake.Add(broken ? 0.7f : 0.25f);
            }

            if (broken)
            {
                CombatImpactVfx.SpawnGuardBreak(transform.position + transform.forward * 0.9f + Vector3.up * 1.15f, transform.forward, playAudio: false);
                SoundPlayer.PlayCue(lib => lib.ShieldCrack, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.04f, worldPos: transform.position);
                _brain.Open(MachineOpening.Break, _shield.BrokenTime);
            }
            else
            {
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.85f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: transform.position);
                _zones.Ring(transform.position + transform.forward * 1.1f + Vector3.up * 1.2f, -transform.forward);
            }

            return broken;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = BossNumbers.Clock(_reel.Tick(Time.deltaTime), _brain.Tell);
            _guard.Tick(dt);
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            CollectTargets(players);
            if (_strain.IsDue && _brain.StrainOpens())
            {
                _strain.Spend();
                _bellSwing = 1f;
                SoundPlayer.PlayCue(lib => lib.RearBell, volume: 0.95f, pitchJitter: 0f, cooldown: 0.04f, worldPos: _bellBone.position, duckAmbience: true);
            }

            bool bashComing = _brain.TimeToBash > 0f;
            MachinePhase beforePhase = _brain.Phase;
            IReadOnlyList<int> struck = _brain.Tick(dt, _targets);

            BreakCratesInItsWay();
            ApplyWorldPosition();
            HandlePhaseTransitions(beforePhase);
            HandleStepAndAttackFeedback(dt, bashComing);
            HandleShieldAndAnswers(dt, beforePhase);
            DeliverHits(struck, players);
            _wayLeft.Tick(Mathf.Max(_brain.TimeToRush(_targets), _brain.TimeToBarge(_targets), _brain.TimeToStones(_targets)), dt);
            _jolt = Mathf.MoveTowards(_jolt, 0f, dt * JoltFades);

            Present();
        }

        void CollectTargets(IReadOnlyList<PlayerController> players)
        {
            PartyFight.Collect(players, _targets);
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController player = players[i];
                if (player != null)
                {
                    _brain.Watch(i, player.IsCharging && !player.IsStunned && !player.IsDead);
                }

                if (player != null && player.TryGetComponent(out EchoCaster caster) && NearestOf(caster.Ghosts) is EchoGhost ghost)
                {
                    _targets.Add(new BossTarget(CustomsMachineBrain.EchoIdOffset + i, ghost.transform.position, alive: true));
                }
            }
        }

        /// <summary>Of one player's echoes that act now the one that is nearest to it; null if none does.</summary>
        EchoGhost NearestOf(IReadOnlyList<EchoGhost> ghosts)
        {
            EchoGhost nearest = null;
            float least = float.MaxValue;
            for (int i = 0; ghosts != null && i < ghosts.Count; i++)
            {
                float away = (ghosts[i].transform.position - transform.position).sqrMagnitude;
                if (ghosts[i].IsReplaying && away < least)
                {
                    least = away;
                    nearest = ghosts[i];
                }
            }

            return nearest;
        }

        void ApplyWorldPosition()
        {
            Vector3 current = transform.position;
            Vector3 desired = new Vector3(_brain.Position.x, current.y, _brain.Position.y);
            Vector3 delta = desired - current;
            delta.y = 0f;
            float dist = delta.magnitude;
            if (dist > 1e-4f)
            {
                Vector3 dir = delta / dist;
                bool blocked = CheckObstacleSweep(current, dir, dist, out float allowedDist);
                Vector3 targetXZ = current + dir * allowedDist;
                if (blocked)
                {
                    _brain.SyncPosition(targetXZ, hitObstacle: true);
                    targetXZ = new Vector3(_brain.Position.x, current.y, _brain.Position.y);
                }

                float groundY = SampleGroundY(targetXZ.x, targetXZ.z);
                transform.position = new Vector3(targetXZ.x, groundY, targetXZ.z);
            }
        }

        bool CheckObstacleSweep(Vector3 origin, Vector3 direction, float distance, out float allowedDistance)
        {
            allowedDistance = distance;
            float castRadius = _bodyRadius * 0.82f;
            Vector3 castOrigin = origin + Vector3.up * 1.05f;
            int hits = Physics.SphereCastNonAlloc(castOrigin, castRadius, direction, _rayHits, distance + 0.08f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            bool blocked = false;
            for (int i = 0; i < hits; i++)
            {
                RaycastHit hit = _rayHits[i];
                if (IsSelfOrActor(hit.collider))
                {
                    continue;
                }

                // Ignore flat floors; only stop on vertical walls / crates.
                if (hit.normal.y > 0.55f)
                {
                    continue;
                }

                float safe = Mathf.Max(0f, hit.distance - 0.08f);
                if (safe < allowedDistance)
                {
                    allowedDistance = safe;
                    blocked = true;
                }
            }

            return blocked;
        }

        float SampleGroundY(float x, float z)
        {
            Vector3 start = new Vector3(x, _homeY + 1.1f, z);
            int hits = Physics.RaycastNonAlloc(start, Vector3.down, _rayHits, 2.2f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            float bestY = _homeY;
            for (int i = 0; i < hits; i++)
            {
                RaycastHit hit = _rayHits[i];
                if (IsSelfOrActor(hit.collider) || hit.normal.y < 0.65f)
                {
                    continue;
                }

                if (Mathf.Abs(hit.point.y - _homeY) > 0.5f)
                {
                    continue;
                }

                if (hit.distance < bestDist)
                {
                    bestDist = hit.distance;
                    bestY = hit.point.y;
                }
            }

            return bestY;
        }

        bool IsSelfOrActor(Collider col)
        {
            if (col == null)
            {
                return true;
            }

            if (col == _bodyCollider || col.transform.IsChildOf(transform))
            {
                return true;
            }

            return col.GetComponentInParent<PlayerController>() != null
                || col.GetComponentInParent<EchoGhost>() != null;
        }

        void HandlePhaseTransitions(MachinePhase beforePhase)
        {
            if (_brain.Phase == beforePhase)
            {
                return;
            }

            if (beforePhase == MachinePhase.Open && _guard.IsBroken && !IsDown)
            {
                // However short the opening was: when it is on guard again, it has a shield again.
                _guard = new ShieldGuard(_shield);
            }

            switch (_brain.Phase)
            {
                case MachinePhase.Bashing:
                    BossSounds.Warn(lib => lib.MachineTell, transform.position, 0.85f, 1.35f);
                    break;

                case MachinePhase.ChargeWindup:
                    BossSounds.Warn(lib => lib.MachineTell, transform.position);
                    _dust?.Scuff(transform.position + Vector3.up * 0.06f, 0.7f, 10, 0.34f);
                    break;

                case MachinePhase.Charging:
                    BossSounds.Do(lib => lib.MachineCharge, transform.position, 1f);
                    CameraShake.Add(0.28f);
                    _dust?.Fan(transform.position + Vector3.up * 0.06f, -transform.forward, 38f, 2.0f, 14, 0.45f);
                    break;

                case MachinePhase.Slamming:
                    BossSounds.Warn(lib => lib.MachineSlamTell, transform.position);
                    break;

                case MachinePhase.SpinWindup:
                    SoundPlayer.PlayCue(lib => lib.Chain, volume: 0.85f, pitchJitter: 0.03f, cooldown: 0.08f, worldPos: transform.position);
                    BossSounds.Warn(lib => lib.MachineTell, transform.position, 1f, 1.2f);
                    _dust?.Scuff(transform.position + Vector3.up * 0.06f, 0.9f, 12, 0.36f);
                    break;

                case MachinePhase.Spinning:
                    BossSounds.Do(lib => lib.MachineSpin, transform.position, 1f);
                    CameraShake.Add(0.32f);
                    break;
            }
        }

        void HandleStepAndAttackFeedback(float dt, bool bashComing)
        {
            if (_brain.RatchetStepStartedThisTick)
            {
                SoundPlayer.PlayCue(lib => lib.Winch, volume: 0.30f, pitchJitter: 0.05f, cooldown: 0.18f, worldPos: transform.position);
            }

            // Smooth heavy bipedal pursuit stride phase, footstep clanks, and dust puffs (PT-26).
            float moveSpeed = _brain.IsPursuing ? _brain.MoveVelocity.magnitude : 0f;
            float moveRatio = _config.MoveSpeed > 0.05f ? Mathf.Clamp01(moveSpeed / _config.MoveSpeed) : 0f;
            _smoothedMoveBlend = Mathf.MoveTowards(_smoothedMoveBlend, moveRatio, dt * 5.5f);
            if (_brain.IsPursuing && dt > 0f)
            {
                _stridePhase += moveSpeed * dt * (Mathf.PI / StrideStepDistance);
                _strideDistance += moveSpeed * dt;
                if (_strideDistance >= StrideStepDistance)
                {
                    _strideDistance -= StrideStepDistance;
                    _strideFoot = -_strideFoot;
                    int stepIndex = _stepPicker.Next(3);
                    SoundPlayer.PlayCue(lib => lib.StoneStep(stepIndex), volume: 0.55f, pitchJitter: 0.05f, cooldown: 0.14f, worldPos: transform.position);
                    Vector3 foot = transform.position + transform.right * (0.62f * _strideFoot) + Vector3.up * 0.05f;
                    _dust?.Throw(foot, foot - transform.forward * 0.65f + transform.right * (0.24f * _strideFoot) + Vector3.up * 0.18f, 0.34f, 0.48f);
                }
            }

            // Topple crash impact onto the flagstones right after the 360° shield spin (PT-26).
            if (_brain.ToppleStartedThisTick)
            {
                BossSounds.Do(lib => lib.MachineSlam, transform.position, 0.95f, 1.15f);
                SoundPlayer.PlayCue(lib => lib.PlateClose, volume: 0.92f, pitchJitter: 0.02f, cooldown: 0.06f, worldPos: transform.position);
                CameraShake.Add(0.62f);
                _dust?.Ring(transform.position + Vector3.up * 0.08f, 2.6f, 36, 0.6f);
                Material sparks = _debrisMaterial != null ? _debrisMaterial : ShardBurst.DefaultMaterial;
                ShardBurst.Spawn(sparks, transform.position + Vector3.up * 0.35f, Vector3.up, Brass, Dust, 22, 6.2f, 0.22f);
            }

            // Dust flies up right behind the shield as it goes round.
            for (int i = 0; i < 3 && _brain.Phase == MachinePhase.Spinning && dt > 0f; i++)
            {
                Vector3 way = Quaternion.AngleAxis(CustomsMachineBrain.SpinAngle(_brain.SpinProgress) - Random.Range(0f, 40f), Vector3.up) * new Vector3(_brain.Facing.x, 0f, _brain.Facing.y);
                Vector3 edge = transform.position + way * (_config.SpinRadius * Random.Range(0.5f, 0.95f)) + Vector3.up * 0.12f;
                _dust?.Throw(edge, edge + way * 0.3f + Vector3.up * 0.4f, 0.36f, 0.42f);
            }

            // Shield bash impact & windup scuffing.
            if (bashComing && _brain.Phase == MachinePhase.Bashing && _brain.TimeToBash <= 0f)
            {
                SoundPlayer.PlayCue(lib => lib.PlateClose, volume: 0.9f, pitchJitter: 0.02f, cooldown: 0.06f, worldPos: transform.position);
                CameraShake.Add(0.35f);
                _dust?.Line(transform.position + transform.forward * 0.9f, transform.position + transform.forward * _config.BashReach, _config.BashHalfWidth, 30, 0.6f);
            }
            else if (_brain.TimeToBash > 0f && Random.value < Time.deltaTime * 16f)
            {
                Vector3 foot = transform.position + transform.right * (Random.value < 0.5f ? -0.7f : 0.7f);
                _dust?.Throw(foot, foot - transform.forward * Random.Range(0.5f, 1.1f) + Vector3.up * 0.15f, 0.28f, 0.5f);
            }

            // Charge windup kicking dust.
            if (_brain.Phase == MachinePhase.ChargeWindup && Random.value < Time.deltaTime * 22f)
            {
                Vector3 foot = transform.position + transform.right * (Random.value < 0.5f ? -0.72f : 0.72f) + Vector3.up * 0.06f;
                _dust?.Throw(foot, foot - transform.forward * Random.Range(0.8f, 1.6f) + Vector3.up * 0.25f, 0.34f, 0.48f);
            }

            // Charging dust trail.
            if (_brain.Phase == MachinePhase.Charging && Random.value < Time.deltaTime * 36f)
            {
                Vector3 foot = transform.position + transform.right * Random.Range(-0.8f, 0.8f) + Vector3.up * 0.08f;
                _dust?.Throw(foot, foot - transform.forward * Random.Range(1.2f, 2.2f) + Vector3.up * 0.35f, 0.46f, 0.55f);
            }

            // Charge skid recovery burst of sparks and dust.
            if (_brain.ChargeSkidStartedThisTick)
            {
                bool hitWall = _brain.ChargeHitWallThisTick;
                SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.88f, pitchJitter: 0.03f, cooldown: 0.06f, worldPos: transform.position);
                if (hitWall)
                {
                    SoundPlayer.PlayCue(lib => lib.PlateClose, volume: 0.92f, pitchJitter: 0.02f, cooldown: 0.06f, worldPos: transform.position);
                }

                CameraShake.Add(hitWall ? 0.52f : 0.3f);
                _dust?.Line(transform.position - transform.forward * 0.6f, transform.position + transform.forward * 1.8f, _config.ChargeHalfWidth, 24, 0.52f);
                Material sparks = _debrisMaterial != null ? _debrisMaterial : ShardBurst.DefaultMaterial;
                ShardBurst.Spawn(sparks, transform.position + transform.forward * 0.8f + Vector3.up * 0.25f, -transform.forward + Vector3.up * 0.6f, Brass, Gold, hitWall ? 22 : 12, hitWall ? 7f : 5f, 0.2f);
            }

            if (_brain.HeavedThisTick)
            {
                // It has had enough of them: it shakes and heaves itself up from under their blows.
                SoundPlayer.PlayCue(lib => lib.Chain, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.06f, worldPos: transform.position);
                _dust?.Ring(transform.position + Vector3.up * 0.06f, 1.6f, 22, 0.4f);
                CameraShake.Add(0.35f);
                _bellSwing = Mathf.Max(_bellSwing, 0.6f);
            }

            ShowWild(dt);

            // Shield slam shockwave impact.
            if (_brain.SlamLandedThisTick)
            {
                BossSounds.Do(lib => lib.MachineSlam, transform.position, 1f);
                CameraShake.Add(0.55f);
                _dust?.Ring(transform.position + Vector3.up * 0.08f, _config.SlamRadius, 42, 0.65f);
                Material sparks = _debrisMaterial != null ? _debrisMaterial : ShardBurst.DefaultMaterial;
                ShardBurst.Spawn(sparks, transform.position + Vector3.up * 0.22f, Vector3.up, Brass, Gold, 18, 6.5f, 0.22f);
            }
            else if (_brain.Phase == MachinePhase.Slamming && _brain.TimeToSlam > 0f && dt > 0f)
            {
                _dust?.DrawIn(transform.position + Vector3.up * 0.06f, _config.SlamRadius * 0.85f, _brain.SlamWindupProgress, dt);
            }
        }

        /// <summary>Its spring runs wild: the bell on its back never comes to rest, and sparks fly from its back, more of them while it rushes on and on.</summary>
        void ShowWild(float dt)
        {
            if (!_brain.IsWild || dt <= 0f)
            {
                return;
            }

            if (!_wild)
            {
                _wild = true;
                SoundPlayer.PlayCue(lib => lib.RearBell, volume: 0.8f, pitchJitter: 0f, cooldown: 0.05f, worldPos: _bellBone.position);
                BossSounds.Warn(lib => lib.MachineTell, transform.position, 1f, 0.8f);
                CameraShake.Add(0.45f);
            }

            _bellSwing = Mathf.Max(_bellSwing, _brain.RushesOn ? 0.75f : 0.3f);
            if (Random.value < dt * (_brain.RushesOn ? 16f : 4f))
            {
                ShardBurst.Spawn(_debrisMaterial, _bellBone.position, -transform.forward + Vector3.up * 0.9f, Gold, Brass, 3, 3.8f, 0.1f);
            }
        }

        bool _wild;

        void DeliverHits(IReadOnlyList<int> struck, IReadOnlyList<PlayerController> players)
        {
            if (struck.Count == 0)
            {
                return;
            }

            MachineAttackKind kind = _brain.LastHitKind;
            float damage = kind == MachineAttackKind.Charge ? _config.ChargeDamage
                : kind == MachineAttackKind.Slam ? _config.SlamDamage
                : kind == MachineAttackKind.Spin ? _config.SpinDamage
                : kind == MachineAttackKind.Jab ? _config.JabDamage
                : kind == MachineAttackKind.Shield ? _config.ThrowDamage
                : kind == MachineAttackKind.Furrow ? _config.FurrowDamage
                : kind == MachineAttackKind.Side ? _config.SideDamage
                : kind == MachineAttackKind.Barge ? _config.BargeDamage
                : _config.BashDamage;
            float knockback = kind == MachineAttackKind.Charge ? _config.ChargeKnockback
                : kind == MachineAttackKind.Slam ? _config.SlamKnockback
                : kind == MachineAttackKind.Spin ? _config.SpinKnockback
                : kind == MachineAttackKind.Jab ? _config.JabKnockback
                : kind == MachineAttackKind.Shield ? _config.ThrowKnockback
                : kind == MachineAttackKind.Furrow ? _config.FurrowKnockback
                : kind == MachineAttackKind.Side ? _config.SideKnockback
                : kind == MachineAttackKind.Barge ? _config.BargeKnockback
                : _config.BashKnockback;
            bool shieldFlies = kind == MachineAttackKind.Shield;
            Vector3 flight = new Vector3(_brain.ShieldWay.x, 0f, _brain.ShieldWay.y);

            foreach (int id in struck)
            {
                if (id < 0 || id >= players.Count)
                {
                    // Struck a live planted echo decoy — emit a crisp violet-gold shimmer burst.
                    Material sparks = _debrisMaterial != null ? _debrisMaterial : ShardBurst.DefaultMaterial;
                    ShardBurst.Spawn(sparks, (shieldFlies ? OnFloor(_brain.ShieldAt) : transform.position + transform.forward * 1.1f) + Vector3.up * 1.0f, transform.forward + Vector3.up * 0.35f, Violet, Gold, 10, 4.5f, 0.16f);
                    continue;
                }

                PlayerController player = players[id];
                if (player == null)
                {
                    continue;
                }

                Vector3 direction = transform.forward;
                if (shieldFlies)
                {
                    direction = flight;
                }
                else if (kind == MachineAttackKind.Slam || kind == MachineAttackKind.Spin || kind == MachineAttackKind.Side || kind == MachineAttackKind.Barge)
                {
                    Vector3 radial = player.transform.position - transform.position;
                    radial.y = 0f;
                    direction = radial.sqrMagnitude > 1e-4f ? radial.normalized : transform.forward;
                }

                HitsDealt++;
                Vector3 from = shieldFlies ? player.transform.position - flight : transform.position;
                player.ReceiveHit(new IncomingHit(BossNumbers.Dealt(damage), direction, knockback, parryable: !CustomsMachineBrain.IsTooHeavy(kind),
                    parried: () =>
                    {
                        if (shieldFlies)
                        {
                            SendShieldOn(player);
                        }
                        else if (CustomsMachineBrain.ParryOpens(kind))
                        {
                            _brain.Open(MachineOpening.Parry, _config.ParryOpenTime);
                        }
                        else
                        {
                            Jolt(direction);
                        }
                    }, throws: true, from: from));
            }
        }

        /// <summary>A quick blow was stopped: it goes through its arm and shoulder, and the machine goes on.</summary>
        void Jolt(Vector3 blow)
        {
            _jolt = 1f;
            _bellSwing = Mathf.Max(_bellSwing, 0.35f);
            ShardBurst.Spawn(_debrisMaterial, transform.position + blow * 1.4f + Vector3.up * 1.3f, Vector3.up * 0.7f - blow, Gold, Brass, 7, 4.5f, 0.13f);
        }

        void Present()
        {
            transform.rotation = Quaternion.LookRotation(new Vector3(_brain.Facing.x, 0f, _brain.Facing.y));

            // Smooth heavy bipedal stride pendulum motion (zero high-frequency vibration — PT-26).
            float strideSway = Mathf.Sin(_stridePhase) * _smoothedMoveBlend;
            float strideLift = Mathf.Abs(Mathf.Sin(_stridePhase)) * _smoothedMoveBlend;
            Vector3 localOffset = Vector3.up * (0.085f * strideLift);
            Vector3 localEuler = new Vector3(5.5f * _smoothedMoveBlend, 0f, 4.2f * strideSway);
            Lean(ref localOffset, ref localEuler);
            float jolt = _jolt * _jolt;
            localOffset += new Vector3(0f, 0f, -0.22f) * jolt;
            localEuler += new Vector3(-13f, 0f, 5f * ShieldSide) * jolt;

            switch (_brain.Phase)
            {
                case MachinePhase.Spinning:
                    localEuler += new Vector3(0f, 360f * _brain.SpinProgress, 0f);
                    break;

                case MachinePhase.Toppled:
                    // Falls over onto the flagstones (0..0.35 s), lies toppled & rocking, then struggles back upright (at the end).
                    float toppleT = _brain.PhaseTime;
                    float totalTopple = Mathf.Max(1.2f, _brain.OpenLength);
                    float riseStart = totalTopple - CustomsMachineBrain.RiseTime;
                    float tilt;
                    if (toppleT < 0.35f)
                    {
                        float fallU = Mathf.Clamp01(toppleT / 0.35f);
                        tilt = Mathf.Lerp(14f, 82f, fallU * fallU);
                    }
                    else if (toppleT < riseStart)
                    {
                        float rock = Mathf.Sin((toppleT - 0.35f) * 5.2f) * 4.2f;
                        tilt = 82f + rock;
                    }
                    else
                    {
                        float getUpU = Mathf.Clamp01((toppleT - riseStart) / CustomsMachineBrain.RiseTime);
                        // Effortful two-beat mechanical heave back onto its feet.
                        float heaveStep = Mathf.SmoothStep(0f, 1f, getUpU) - 0.08f * Mathf.Sin(getUpU * Mathf.PI * 2f);
                        tilt = Mathf.Lerp(82f, 0f, Mathf.Clamp01(heaveStep));
                    }

                    float fallenFrac = Mathf.Clamp01(tilt / 82f);
                    localOffset += new Vector3(0.45f * fallenFrac, 0.55f * fallenFrac, 0f);
                    localEuler += new Vector3(0f, 0f, tilt);
                    break;
            }

            if (_animator != null && _animator.transform != transform)
            {
                _animator.transform.localPosition = _modelRestPos + localOffset;
                _animator.transform.localRotation = _modelRestRot * Quaternion.Euler(localEuler);
            }
            else if (localEuler.sqrMagnitude > 1e-4f)
            {
                transform.rotation *= Quaternion.Euler(localEuler);
            }

            _shieldBone.localPosition = _shieldRestLocal;
            Pose();

            // On top of the pose: knocked further askew by each crack, gone while broken.
            _shieldBone.localScale = _guard.IsBroken && !IsDown ? Vector3.zero : _shieldScale;
            _shieldBone.localRotation *= Quaternion.Euler(0f, 0f, -7f * _guard.Cracks);
            _bellSwing = Mathf.Max(0f, _bellSwing - Time.deltaTime * 0.7f);
            _bellBone.localRotation *= Quaternion.Euler(28f * _bellSwing * Mathf.Sin(Time.time * 15f), 0f, 0f);
            SwingFreeArm();
            PlaceShield();

            UpdateParryCue();
            UpdateHeavySign();
        }

        /// <summary>What no blade stops: its rush, its shield from above or all the way round, the stones.</summary>
        void UpdateHeavySign()
        {
            Vector3 at = transform.position + transform.forward * 1.5f + Vector3.up * 1.6f;
            float time = _wayLeft.Left;
            if (_brain.TimeToSlam > 0f)
            {
                at = transform.position + transform.forward * 0.5f + Vector3.up * 2.6f;
                time = _brain.TimeToSlam;
            }
            else if (_brain.TimeToSpin > 0f)
            {
                time = _brain.TimeToSpin;
            }
            else if (_brain.Phase == MachinePhase.Furrow)
            {
                at = transform.position + transform.forward * Mathf.Max(1f, _brain.FurrowFront) + Vector3.up * (_brain.FurrowFront > 0f ? 0.9f : 2.2f);
            }

            ParryCue.ShowHeavy(_heavySign, at, BossNumbers.RealTime(time, _brain.Tell));
        }

        void UpdateParryCue()
        {
            float timeToShield = _brain.TimeToShield(_targets), time;
            Vector3 tip, from = transform.position + Vector3.up * 1.3f;
            if (timeToShield > 0f)
            {
                tip = OnFloor(_brain.ShieldAt) + Vector3.up * 1.5f;
                from = tip;
                time = timeToShield;
            }
            else if (_brain.TimeToSide > 0f)
            {
                tip = transform.position + new Vector3(_brain.SideWay.x, 0f, _brain.SideWay.y) * 1.3f + Vector3.up * 1.7f;
                time = _brain.TimeToSide;
            }
            else
            {
                tip = transform.position + transform.forward * 1.5f + Vector3.up * 1.7f;
                time = Mathf.Max(_brain.TimeToBash, _brain.TimeToJab);
            }

            ParryCue.Show(_glint, tip, BossNumbers.RealTime(time, _brain.Tell), _config.ParryCueTime, from);
        }

        // Where in their takes the parts of an attack meet (s).
        const float SlamLands = 0.78f, SpinOff = 0.65f, ChargeOff = 0.65f, ChargeStops = 1.4f, ThrowGoes = 0.6f;

        /// <summary>One part of an attack's take, over whatever time the config gives that part.</summary>
        void PoseMove(AnimationClip take, float from, float to, float progress) => _poser.Pose(take, Mathf.Lerp(from, to, progress), 0.08f, Time.deltaTime);

        /// <summary>The end of a take, after its blow, over however long it recovers this time.</summary>
        static float Recovery(float from, float to, float since, float length) => Mathf.Lerp(from, to, since / Mathf.Max(0.05f, length));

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
                    // In the middle of a row it comes out of the last attack before that has run out.
                    _poser.Pose(_brace, t % _brace.length, _brain.Chain.IsRunning ? RowFade : 0f, Time.deltaTime);
                    break;
                case MachinePhase.Bashing:
                    _poser.Pose(_bash, t < _config.BashHitTime ? t : Recovery(_config.BashHitTime, _bash.length, t - _config.BashHitTime, _brain.AttackLength - _config.BashHitTime));
                    break;
                case MachinePhase.ChargeWindup:
                    PoseMove(_charge, 0f, ChargeOff, _brain.ChargeWindupProgress);
                    break;
                case MachinePhase.Charging:
                    PoseMove(_charge, ChargeOff, ChargeStops, t / _config.ChargeDuration);
                    break;
                case MachinePhase.ChargeRecover:
                    PoseMove(_charge, ChargeStops, _charge.length, t / _brain.ChargeRecover);
                    break;
                case MachinePhase.Slamming:
                    if (_brain.TimeToSlam > 0f)
                    {
                        PoseMove(_slam, 0f, SlamLands, _brain.SlamWindupProgress);
                    }
                    else
                    {
                        PoseMove(_slam, SlamLands, _slam.length, (t - _config.SlamWindupTime) / (_brain.AttackLength - _config.SlamWindupTime));
                    }

                    break;
                case MachinePhase.SpinWindup:
                    PoseMove(_round, 0f, SpinOff, _brain.SpinWindupProgress);
                    break;
                case MachinePhase.Spinning:
                    PoseMove(_round, SpinOff, _round.length, _brain.SpinProgress);
                    break;
                case MachinePhase.Toppled:
                    _poser.Pose(_stagger, HeldTime(t, _brain.OpenLength, _config.OpenFrom, _config.OpenTo, _stagger.length));
                    break;
                case MachinePhase.Jabbing:
                case MachinePhase.ThrowWindup:
                case MachinePhase.Thrown:
                case MachinePhase.Fetching:
                case MachinePhase.Furrow:
                case MachinePhase.SideBlow:
                    PoseAnswer(t);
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

        // ---- Where a blow counts --------------------------------------------------------------------------------------------

        static readonly Color Lamplight = new Color(1f, 0.8f, 0.42f);
        BossHitZones _zones;
        BossHitZones.Zone _front, _bellPart, _chest;

        void PrepareZones()
        {
            _zones = BossHitZones.Create(transform, _animator.gameObject, _debrisMaterial, Lamplight);
            _front = _zones.Plate("shield", _shieldBone.name, new Vector3(0.4f, 1.2f, 0.95f));
            _bellPart = _zones.Weak("bell", _bellBone.name, new Vector3(0f, 1.3f, -0.65f), 0.95f);
            _chest = _zones.Weak("body", "Body", new Vector3(0f, 1.35f, 0.3f), 1.3f);
        }

        void LateUpdate()
        {
            bool there = _brain.Phase != MachinePhase.Asleep && !IsDown;
            bool open = there && (_brain.IsOpenForDamage || _guard.IsBroken || _brain.IsBare);
            _bellPart.Kind = there ? BodyZoneKind.Open : (BodyZoneKind?)null;
            bool aside = there && _brain.IsShieldAside;
            _chest.Kind = open || aside ? BodyZoneKind.Open : (BodyZoneKind?)null;
            _bellPart.Wide = _chest.Wide = open;
            _front.Kind = there && !open && !aside ? BodyZoneKind.Shielded : (BodyZoneKind?)null;
            _zones.Tick(_health.Fraction, _joinManager.Players);
        }
    }
}
