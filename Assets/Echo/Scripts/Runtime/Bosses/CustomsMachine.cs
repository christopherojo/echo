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
using UnityEngine.Rendering;

namespace Echo.Bosses
{
    /// <summary>
    /// The customs machine in the scene: runs the <see cref="CustomsMachineBrain"/>, marches briskly behind its shield
    /// within the yard, poses the model from its takes, drives procedural charge-lane and slam-ring telegraphs, stops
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

        const float TelegraphYOffset = 0.055f;
        const int RingSegments = 44;
        const float StrideStepDistance = 1.65f;

        static readonly int ColorPropertyId = Shader.PropertyToID("_Color");
        static readonly Color Navy = new Color(0.18f, 0.31f, 0.61f);
        static readonly Color Brass = new Color(0.87f, 0.66f, 0.31f);
        static readonly Color Dust = new Color(0.72f, 0.64f, 0.56f);
        static readonly Color Sand = new Color(0.93f, 0.86f, 0.74f);
        static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
        static readonly Color Violet = new Color(0.62f, 0.28f, 1f);
        static readonly Color TelegraphCrimson = new Color(0.92f, 0.19f, 0.12f, 0.34f);
        static readonly Color TelegraphFillGold = new Color(1.00f, 0.58f, 0.14f, 0.52f);
        static readonly Color TelegraphBorderGold = new Color(1.00f, 0.82f, 0.28f, 0.94f);
        static readonly Color TelegraphBorderRed = new Color(0.98f, 0.24f, 0.14f, 0.96f);

        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly RaycastHit[] _rayHits = new RaycastHit[16];
        readonly VariantPicker _stepPicker = new VariantPicker();

        CustomsMachineBrain _brain;
        ShieldGuard _guard;
        Health _health;
        ClipPoser _poser;
        StarFlash _glint;
        DustCloud _dust;
        HitReel _reel;
        CapsuleCollider _bodyCollider;

        Vector3 _shieldScale;
        Vector3 _modelRestPos;
        Quaternion _modelRestRot = Quaternion.identity;
        float _homeY;
        float _bodyRadius = 0.85f;
        float _bellSwing;
        float _strideDistance;
        float _stridePhase;
        float _smoothedMoveBlend;
        int _strideFoot = 1;
        int _blocked;

        // Procedural ground telegraphs (destroyed cleanly in OnDestroy).
        GameObject _telegraphRoot;
        Mesh _unitQuadMesh;
        Material _telegraphMaterial;
        MaterialPropertyBlock _telegraphBlock;
        Transform _chargeLaneRoot;
        MeshRenderer _chargeBaseRenderer;
        MeshRenderer _chargeFillRenderer;
        LineRenderer _chargeBorder;
        GameObject _slamRingRoot;
        LineRenderer _slamOuterRing;
        LineRenderer _slamInnerRing;
        readonly Gradient _lineGradient = new Gradient();
        readonly GradientColorKey[] _lineColors = new GradientColorKey[2];
        readonly GradientAlphaKey[] _lineAlphas = new GradientAlphaKey[2];

        public CustomsMachineBrain Brain => _brain;
        public ShieldGuard Guard => _guard;
        public Health Health => _health;
        public CustomsMachineConfig Config => _config;
        public StarFlash Glint => _glint;
        public bool IsDown => _brain.Phase == MachinePhase.Down;
        public bool IsChargeTelegraphVisible => _chargeLaneRoot != null && _chargeLaneRoot.gameObject.activeSelf;
        public bool IsSlamTelegraphVisible => _slamRingRoot != null && _slamRingRoot.activeSelf;

        /// <summary>Players its shield has caught, for tests and tuning.</summary>
        public int HitsDealt { get; private set; }

        /// <summary>Blows from behind that opened it.</summary>
        public int BellsRung { get; private set; }

        void Awake()
        {
            _homeY = transform.position.y;
            _bodyCollider = GetComponent<CapsuleCollider>();
            if (_bodyCollider != null)
            {
                _bodyRadius = Mathf.Max(0.4f, _bodyCollider.radius);
            }

            _brain = new CustomsMachineBrain(_config, _shield.TurnSpeed, transform.position, transform.forward);
            _guard = new ShieldGuard(_shield);
            _health = new Health(_config.MaxHealth);
            _poser = new ClipPoser(_animator, "Customs Machine");
            _glint = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
            _dust = new DustCloud(transform.parent, _debrisMaterial, Sand, Dust, 220);
            _reel = new HitReel(_animator.gameObject);
            PrepareZones();
            _shieldScale = _shieldBone.localScale;
            if (_animator != null && _animator.transform != transform)
            {
                _modelRestPos = _animator.transform.localPosition;
                _modelRestRot = _animator.transform.localRotation;
            }

            BuildTelegraphs();
            _bar.Hide();
            Present();
        }

        void OnDestroy()
        {
            _poser?.Destroy();
            if (_telegraphRoot != null)
            {
                Destroy(_telegraphRoot);
            }

            if (_unitQuadMesh != null)
            {
                Destroy(_unitQuadMesh);
            }

            if (_telegraphMaterial != null)
            {
                Destroy(_telegraphMaterial);
            }
        }

        /// <summary>Somebody walked in.</summary>
        public void Begin()
        {
            _brain.Wake();
            _bar.Show(_health.Fraction);
        }

        /// <summary>After a wipe: whole, back at its post, and asleep again.</summary>
        public void ResetFight()
        {
            _brain.Reset();
            _guard = new ShieldGuard(_shield);
            _health.Restore();
            _reel.Clear();
            _strideDistance = 0f;
            _stridePhase = 0f;
            _smoothedMoveBlend = 0f;
            _bar.Hide();
            HideTelegraphs();
            transform.position = new Vector3(_brain.HomePosition.x, _homeY, _brain.HomePosition.y);
            Present();
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            if (_brain.Phase == MachinePhase.Asleep || IsDown)
            {
                return false;
            }

            bool attacking = _brain.IsAttacking;
            if (!_brain.IsOpenForDamage)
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
                HideTelegraphs();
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
            HideTelegraphs();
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
                CombatImpactVfx.SpawnGuardBreak(transform.position + transform.forward * 0.9f + Vector3.up * 1.15f, transform.forward, playAudio: false);
                SoundPlayer.PlayCue(lib => lib.ShieldCrack, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.04f, worldPos: transform.position);
                HideTelegraphs();
                _brain.Expose(_shield.BrokenTime);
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

            float dt = _reel.Tick(Time.deltaTime);
            _guard.Tick(dt);
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            CollectTargets(players);

            bool bashComing = _brain.TimeToBash > 0f;
            MachinePhase beforePhase = _brain.Phase;
            IReadOnlyList<int> struck = _brain.Tick(dt, _targets);

            ApplyWorldPosition();
            HandlePhaseTransitions(beforePhase);
            HandleStepAndAttackFeedback(dt, bashComing);
            DeliverHits(struck, players);

            Present();
        }

        void CollectTargets(IReadOnlyList<PlayerController> players)
        {
            PartyFight.Collect(players, _targets);
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController player = players[i];
                if (player != null && player.TryGetComponent(out EchoCaster caster) && caster.Ghost != null && caster.Ghost.IsReplaying)
                {
                    _targets.Add(new BossTarget(CustomsMachineBrain.EchoIdOffset + i, caster.Ghost.transform.position, alive: true));
                }
            }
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

            switch (_brain.Phase)
            {
                case MachinePhase.ChargeWindup:
                    SoundPlayer.PlayCue(lib => lib.Chain, volume: 0.78f, pitchJitter: 0.03f, cooldown: 0.08f, worldPos: transform.position);
                    SoundPlayer.PlayCue(lib => lib.SpearBrace, volume: 0.74f, pitchJitter: 0.02f, cooldown: 0.08f, worldPos: transform.position);
                    _dust?.Scuff(transform.position + Vector3.up * 0.06f, 0.7f, 10, 0.34f);
                    break;

                case MachinePhase.Charging:
                    SoundPlayer.PlayCue(lib => lib.EchoRush, volume: 0.88f, pitchJitter: 0.02f, cooldown: 0.08f, worldPos: transform.position);
                    SoundPlayer.PlayCue(lib => lib.PlateClose, volume: 0.72f, pitchJitter: 0.03f, cooldown: 0.08f, worldPos: transform.position);
                    CameraShake.Add(0.28f);
                    _dust?.Fan(transform.position + Vector3.up * 0.06f, -transform.forward, 38f, 2.0f, 14, 0.45f);
                    break;

                case MachinePhase.Slamming:
                    SoundPlayer.PlayCue(lib => lib.Windup, volume: 0.82f, pitchJitter: 0.02f, cooldown: 0.08f, worldPos: transform.position);
                    SoundPlayer.PlayCue(lib => lib.Winch, volume: 0.56f, pitchJitter: 0.04f, cooldown: 0.1f, worldPos: transform.position);
                    break;

                case MachinePhase.SpinWindup:
                    SoundPlayer.PlayCue(lib => lib.Chain, volume: 0.85f, pitchJitter: 0.03f, cooldown: 0.08f, worldPos: transform.position);
                    SoundPlayer.PlayCue(lib => lib.Windup, volume: 0.86f, pitchJitter: 0.02f, cooldown: 0.08f, worldPos: transform.position);
                    _dust?.Scuff(transform.position + Vector3.up * 0.06f, 0.9f, 12, 0.36f);
                    break;

                case MachinePhase.Spinning:
                    SoundPlayer.PlayCue(lib => lib.EchoRush, volume: 0.92f, pitchJitter: 0.02f, cooldown: 0.06f, worldPos: transform.position);
                    SoundPlayer.PlayCue(lib => lib.SoldierSweep, volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.06f, worldPos: transform.position);
                    CameraShake.Add(0.32f);
                    _dust?.Ring(transform.position + Vector3.up * 0.1f, _config.SpinRadius * 0.85f, 34, 0.55f);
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
                SoundPlayer.PlayCue(lib => lib.HareLand, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.06f, worldPos: transform.position);
                SoundPlayer.PlayCue(lib => lib.PlateClose, volume: 0.92f, pitchJitter: 0.02f, cooldown: 0.06f, worldPos: transform.position);
                CameraShake.Add(0.62f);
                FloatingText.Spawn(transform.position + Vector3.up * 2.8f, "TOPPLED!", Gold);
                _dust?.Ring(transform.position + Vector3.up * 0.08f, 2.6f, 36, 0.6f);
                Material sparks = _debrisMaterial != null ? _debrisMaterial : ShardBurst.DefaultMaterial;
                ShardBurst.Spawn(sparks, transform.position + Vector3.up * 0.35f, Vector3.up, Brass, Dust, 22, 6.2f, 0.22f);
            }

            // Spin sparks swirl while whipping the shield 360°.
            if (_brain.Phase == MachinePhase.Spinning && Random.value < Time.deltaTime * 40f)
            {
                float ang = _brain.SpinProgress * Mathf.PI * 2f;
                Vector3 edge = transform.position + new Vector3(Mathf.Cos(ang), 0.12f, Mathf.Sin(ang)) * (_config.SpinRadius * 0.65f);
                _dust?.Throw(edge, edge + Vector3.up * 0.35f, 0.36f, 0.42f);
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

            // Shield slam shockwave impact.
            if (_brain.SlamLandedThisTick)
            {
                SoundPlayer.PlayCue(lib => lib.HareLand, volume: 0.92f, pitchJitter: 0.02f, cooldown: 0.06f, worldPos: transform.position);
                SoundPlayer.PlayCue(lib => lib.PlateClose, volume: 0.88f, pitchJitter: 0.02f, cooldown: 0.06f, worldPos: transform.position);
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
                : _config.BashDamage;
            float knockback = kind == MachineAttackKind.Charge ? _config.ChargeKnockback
                : kind == MachineAttackKind.Slam ? _config.SlamKnockback
                : kind == MachineAttackKind.Spin ? _config.SpinKnockback
                : _config.BashKnockback;

            foreach (int id in struck)
            {
                if (id < 0 || id >= players.Count)
                {
                    // Struck a live planted echo decoy — emit a crisp violet-gold shimmer burst.
                    Material sparks = _debrisMaterial != null ? _debrisMaterial : ShardBurst.DefaultMaterial;
                    ShardBurst.Spawn(sparks, transform.position + transform.forward * 1.1f + Vector3.up * 1.0f, transform.forward + Vector3.up * 0.35f, Violet, Gold, 10, 4.5f, 0.16f);
                    continue;
                }

                PlayerController player = players[id];
                if (player == null)
                {
                    continue;
                }

                Vector3 direction = transform.forward;
                if (kind == MachineAttackKind.Slam || kind == MachineAttackKind.Spin)
                {
                    Vector3 radial = player.transform.position - transform.position;
                    radial.y = 0f;
                    direction = radial.sqrMagnitude > 1e-4f ? radial.normalized : transform.forward;
                }

                HitsDealt++;
                player.ReceiveHit(new IncomingHit(damage, direction, knockback, parryable: true,
                    parried: () =>
                    {
                        HideTelegraphs();
                        _brain.Expose(_config.ParryOpenTime);
                    }, throws: true));
            }
        }

        void Present()
        {
            transform.rotation = Quaternion.LookRotation(new Vector3(_brain.Facing.x, 0f, _brain.Facing.y));

            // Smooth heavy bipedal stride pendulum motion (zero high-frequency vibration — PT-26).
            float strideSway = Mathf.Sin(_stridePhase) * _smoothedMoveBlend;
            float strideLift = Mathf.Abs(Mathf.Sin(_stridePhase)) * _smoothedMoveBlend;
            Vector3 localOffset = Vector3.up * (0.085f * strideLift);
            Vector3 localEuler = new Vector3(5.5f * _smoothedMoveBlend, 0f, 4.2f * strideSway);

            switch (_brain.Phase)
            {
                case MachinePhase.ChargeWindup:
                    float wind = Mathf.SmoothStep(0f, 1f, _brain.ChargeWindupProgress);
                    localOffset += new Vector3(0f, -0.14f * wind, -0.22f * wind);
                    localEuler += new Vector3(11f * wind, 0f, 0f);
                    break;

                case MachinePhase.Charging:
                    localOffset += new Vector3(0f, -0.06f, 0.14f);
                    localEuler += new Vector3(14f, 0f, 0f);
                    break;

                case MachinePhase.ChargeRecover:
                    float recoverFade = 1f - Mathf.Clamp01(_brain.PhaseTime / Mathf.Max(0.1f, _config.ChargeRecoverTime));
                    localOffset += new Vector3(0f, -0.12f * recoverFade, 0.16f * recoverFade);
                    localEuler += new Vector3(18f * recoverFade, 0f, 0f);
                    break;

                case MachinePhase.Slamming:
                    if (_brain.TimeToSlam > 0f)
                    {
                        float lift = Mathf.SmoothStep(0f, 1f, _brain.SlamWindupProgress);
                        localOffset += Vector3.up * (0.34f * lift);
                        localEuler += new Vector3(-16f * lift, 0f, 0f);
                    }
                    else
                    {
                        float slamAfter = Mathf.Clamp01((_brain.PhaseTime - _config.SlamWindupTime) / Mathf.Max(0.1f, _config.SlamTime - _config.SlamWindupTime));
                        float crouch = 1f - slamAfter;
                        localOffset += Vector3.down * (0.22f * crouch);
                        localEuler += new Vector3(14f * crouch, 0f, 0f);
                    }

                    break;

                case MachinePhase.SpinWindup:
                    float spWind = Mathf.SmoothStep(0f, 1f, _brain.SpinWindupProgress);
                    localOffset += new Vector3(0f, -0.12f * spWind, 0f);
                    localEuler += new Vector3(8f * spWind, -38f * spWind, -8f * spWind);
                    break;

                case MachinePhase.Spinning:
                    float spU = _brain.SpinProgress;
                    float spinYaw = Mathf.Lerp(-38f, 360f, spU);
                    localOffset += new Vector3(0f, 0.08f * Mathf.Sin(spU * Mathf.PI), 0f);
                    localEuler += new Vector3(10f, spinYaw, 14f * spU);
                    break;

                case MachinePhase.Toppled:
                    // Falls over onto the flagstones (0..0.35 s), lies toppled & rocking, then struggles back upright (last 0.75 s).
                    float toppleT = _brain.PhaseTime;
                    float totalTopple = Mathf.Max(1.2f, _config.ToppleDuration);
                    float riseStart = totalTopple - 0.75f;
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
                        float getUpU = Mathf.Clamp01((toppleT - riseStart) / 0.75f);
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

            Pose();

            // On top of the pose: knocked further askew by each crack, gone while broken.
            _shieldBone.localScale = _guard.IsBroken && !IsDown ? Vector3.zero : _shieldScale;
            _shieldBone.localRotation *= Quaternion.Euler(0f, 0f, -7f * _guard.Cracks);
            if (_brain.Phase == MachinePhase.Slamming && _brain.TimeToSlam > 0f)
            {
                _shieldBone.localRotation *= Quaternion.Euler(-28f * _brain.SlamWindupProgress, 0f, 0f);
            }
            else if (_brain.Phase == MachinePhase.Spinning)
            {
                _shieldBone.localRotation *= Quaternion.Euler(0f, 42f, 0f);
            }

            _bellSwing = Mathf.Max(0f, _bellSwing - Time.deltaTime * 0.7f);
            _bellBone.localRotation *= Quaternion.Euler(28f * _bellSwing * Mathf.Sin(Time.time * 15f), 0f, 0f);

            UpdateParryCue();
            UpdateTelegraphs();
        }

        void UpdateParryCue()
        {
            float timeToHit = _brain.TimeToBash;
            if (timeToHit <= 0f && _brain.TimeToSlam > 0f)
            {
                timeToHit = _brain.TimeToSlam;
            }
            else if (timeToHit <= 0f && _brain.TimeToSpin > 0f)
            {
                timeToHit = _brain.TimeToSpin;
            }
            else if (timeToHit <= 0f && _brain.Phase == MachinePhase.ChargeWindup)
            {
                timeToHit = _brain.TimeToCharge;
            }
            else if (timeToHit <= 0f && (_brain.Phase == MachinePhase.Charging || _brain.Phase == MachinePhase.Spinning))
            {
                timeToHit = _config.ParryCueTime * 0.45f;
            }

            ParryCue.Show(_glint, transform.position + transform.forward * 1.5f + Vector3.up * 1.7f, timeToHit, _config.ParryCueTime);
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
                case MachinePhase.ChargeWindup:
                    _poser.Pose(_bash, Mathf.Min(_config.BashHitTime * 0.45f, t * 0.5f));
                    break;
                case MachinePhase.Charging:
                    _poser.Pose(_bash, _config.BashHitTime * 0.92f);
                    break;
                case MachinePhase.ChargeRecover:
                    _poser.Pose(_bash, Mathf.Lerp(_config.BashHitTime, _bash.length, Mathf.Clamp01(t / Mathf.Max(0.1f, _config.ChargeRecoverTime))));
                    break;
                case MachinePhase.Slamming:
                    if (_brain.TimeToSlam > 0f)
                    {
                        _poser.Pose(_bash, Mathf.Lerp(0f, _config.BashHitTime * 0.55f, _brain.SlamWindupProgress));
                    }
                    else
                    {
                        float after = Mathf.Clamp01((t - _config.SlamWindupTime) / Mathf.Max(0.1f, _config.SlamTime - _config.SlamWindupTime));
                        _poser.Pose(_bash, Mathf.Lerp(_config.BashHitTime, _bash.length, after));
                    }

                    break;
                case MachinePhase.SpinWindup:
                    _poser.Pose(_bash, Mathf.Lerp(0f, _config.BashHitTime * 0.4f, _brain.SpinWindupProgress));
                    break;
                case MachinePhase.Spinning:
                    _poser.Pose(_bash, _config.BashHitTime * 0.85f);
                    break;
                case MachinePhase.Toppled:
                    _poser.Pose(_stagger, HeldTime(t, _config.ToppleDuration, _config.OpenFrom, _config.OpenTo, _stagger.length));
                    break;
                case MachinePhase.Open:
                    _poser.Pose(_stagger, HeldTime(t, _brain.OpenLength, _config.OpenFrom, _config.OpenTo, _stagger.length));
                    break;
                case MachinePhase.Down:
                    _poser.Pose(_shutdown, t);
                    break;
            }
        }

        // ---- Procedural ground telegraphs (Charge lane & Slam warning ring) ---------------------------------------

        void BuildTelegraphs()
        {
            Shader shader = Shader.Find("Sprites/Default")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Unlit/Transparent");
            if (shader == null)
            {
                return;
            }

            _telegraphMaterial = new Material(shader)
            {
                name = "CustomsMachineTelegraph",
                color = Color.white,
                hideFlags = HideFlags.DontSave,
            };
            _telegraphBlock = new MaterialPropertyBlock();
            _unitQuadMesh = CreateGroundQuadMesh();

            _telegraphRoot = new GameObject("Customs Machine Telegraphs");
            if (transform.parent != null)
            {
                _telegraphRoot.transform.SetParent(transform.parent, false);
            }

            // Charge lane telegraph: crimson base quad + gold-orange fill quad + crisp border line.
            _chargeLaneRoot = new GameObject("Charge Lane Telegraph").transform;
            _chargeLaneRoot.SetParent(_telegraphRoot.transform, false);
            _chargeBaseRenderer = CreateTelegraphQuad("Base", _chargeLaneRoot, _unitQuadMesh, _telegraphMaterial);
            _chargeFillRenderer = CreateTelegraphQuad("Fill", _chargeLaneRoot, _unitQuadMesh, _telegraphMaterial);
            _chargeBorder = CreateTelegraphLine("Border", _chargeLaneRoot, _telegraphMaterial, 4, loop: true);
            _chargeLaneRoot.gameObject.SetActive(false);

            // Slam warning ring telegraph: outer perimeter ring + expanding inner ring.
            _slamRingRoot = new GameObject("Slam Ring Telegraph");
            _slamRingRoot.transform.SetParent(_telegraphRoot.transform, false);
            _slamOuterRing = CreateTelegraphLine("Outer Ring", _slamRingRoot.transform, _telegraphMaterial, RingSegments, loop: true);
            _slamInnerRing = CreateTelegraphLine("Inner Ring", _slamRingRoot.transform, _telegraphMaterial, RingSegments, loop: true);
            _slamRingRoot.SetActive(false);
        }

        void UpdateTelegraphs()
        {
            if (_telegraphRoot == null)
            {
                return;
            }

            bool showCharge = _brain.Phase == MachinePhase.ChargeWindup && _brain.ChargeLaneLength > 0.25f;
            if (_chargeLaneRoot != null)
            {
                _chargeLaneRoot.gameObject.SetActive(showCharge);
                if (showCharge)
                {
                    float width = _config.ChargeHalfWidth * 2f;
                    float length = _brain.ChargeLaneLength;
                    float progress = _brain.ChargeWindupProgress;
                    float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 24f);

                    Vector3 origin = new Vector3(transform.position.x, transform.position.y + TelegraphYOffset, transform.position.z);
                    Quaternion rot = Quaternion.LookRotation(new Vector3(_brain.Facing.x, 0f, _brain.Facing.y));
                    _chargeLaneRoot.SetPositionAndRotation(origin, rot);

                    _chargeBaseRenderer.transform.localPosition = new Vector3(0f, 0f, length * 0.5f);
                    _chargeBaseRenderer.transform.localScale = new Vector3(width, 1f, length);
                    ApplyQuadColor(_chargeBaseRenderer, new Color(TelegraphCrimson.r, TelegraphCrimson.g, TelegraphCrimson.b, TelegraphCrimson.a * pulse));

                    float fillLen = Mathf.Max(0.15f, length * progress);
                    _chargeFillRenderer.transform.localPosition = new Vector3(0f, 0.01f, fillLen * 0.5f);
                    _chargeFillRenderer.transform.localScale = new Vector3(width * 0.86f, 1f, fillLen);
                    Color fillColor = Color.Lerp(TelegraphFillGold, TelegraphBorderGold, progress);
                    fillColor.a = Mathf.Lerp(0.32f, 0.68f, progress);
                    ApplyQuadColor(_chargeFillRenderer, fillColor);

                    float hw = width * 0.5f;
                    _chargeBorder.useWorldSpace = false;
                    _chargeBorder.startWidth = 0.14f;
                    _chargeBorder.endWidth = 0.14f;
                    _chargeBorder.SetPosition(0, new Vector3(-hw, 0.02f, 0f));
                    _chargeBorder.SetPosition(1, new Vector3(hw, 0.02f, 0f));
                    _chargeBorder.SetPosition(2, new Vector3(hw, 0.02f, length));
                    _chargeBorder.SetPosition(3, new Vector3(-hw, 0.02f, length));
                    ApplyLineColor(_chargeBorder, Color.Lerp(TelegraphBorderRed, TelegraphBorderGold, progress * 0.65f + 0.2f * pulse));
                }
            }

            bool showSlam = _brain.Phase == MachinePhase.Slamming && _brain.TimeToSlam > 0f;
            bool showSpin = _brain.Phase == MachinePhase.SpinWindup;
            if (_slamRingRoot != null)
            {
                _slamRingRoot.SetActive(showSlam || showSpin);
                if (showSlam || showSpin)
                {
                    float progress = showSpin ? _brain.SpinWindupProgress : _brain.SlamWindupProgress;
                    float radius = showSpin ? _config.SpinRadius : _config.SlamRadius;
                    float innerRadius = Mathf.Lerp(0.4f, radius, progress);
                    float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 26f);
                    Vector3 center = new Vector3(transform.position.x, transform.position.y + TelegraphYOffset, transform.position.z);

                    SetCirclePositions(_slamOuterRing, center, radius, 0.16f);
                    ApplyLineColor(_slamOuterRing, new Color(TelegraphBorderRed.r, TelegraphBorderRed.g, TelegraphBorderRed.b, 0.88f * pulse));

                    SetCirclePositions(_slamInnerRing, center + Vector3.up * 0.015f, innerRadius, Mathf.Lerp(0.12f, 0.26f, progress));
                    ApplyLineColor(_slamInnerRing, Color.Lerp(TelegraphFillGold, TelegraphBorderGold, progress));
                }
            }
        }

        void HideTelegraphs()
        {
            if (_chargeLaneRoot != null)
            {
                _chargeLaneRoot.gameObject.SetActive(false);
            }

            if (_slamRingRoot != null)
            {
                _slamRingRoot.SetActive(false);
            }
        }

        void ApplyQuadColor(MeshRenderer renderer, Color color)
        {
            _telegraphBlock.SetColor(ColorPropertyId, color);
            renderer.SetPropertyBlock(_telegraphBlock);
        }

        void ApplyLineColor(LineRenderer line, Color color)
        {
            _lineColors[0] = new GradientColorKey(color, 0f);
            _lineColors[1] = new GradientColorKey(color, 1f);
            _lineAlphas[0] = new GradientAlphaKey(color.a, 0f);
            _lineAlphas[1] = new GradientAlphaKey(color.a, 1f);
            _lineGradient.SetKeys(_lineColors, _lineAlphas);
            line.colorGradient = _lineGradient;
        }

        static void SetCirclePositions(LineRenderer line, Vector3 center, float radius, float width)
        {
            line.useWorldSpace = true;
            line.startWidth = width;
            line.endWidth = width;
            float step = Mathf.PI * 2f / RingSegments;
            for (int i = 0; i < RingSegments; i++)
            {
                float angle = i * step;
                line.SetPosition(i, new Vector3(
                    center.x + Mathf.Cos(angle) * radius,
                    center.y,
                    center.z + Mathf.Sin(angle) * radius));
            }
        }

        static MeshRenderer CreateTelegraphQuad(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        static LineRenderer CreateTelegraphLine(string name, Transform parent, Material material, int points, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.loop = loop;
            line.positionCount = points;
            line.sharedMaterial = material;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.alignment = LineAlignment.View;
            line.numCornerVertices = 2;
            return line;
        }

        static Mesh CreateGroundQuadMesh()
        {
            var mesh = new Mesh
            {
                name = "CustomsMachineTelegraphQuad",
                vertices = new[]
                {
                    new Vector3(-0.5f, 0f, -0.5f),
                    new Vector3(0.5f, 0f, -0.5f),
                    new Vector3(0.5f, 0f, 0.5f),
                    new Vector3(-0.5f, 0f, 0.5f),
                },
                normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
                uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) },
                triangles = new[] { 0, 3, 2, 0, 2, 1 },
                hideFlags = HideFlags.DontSave,
            };
            mesh.RecalculateBounds();
            return mesh;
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
            bool open = there && (_brain.IsOpenForDamage || _guard.IsBroken);
            _bellPart.Kind = there ? BodyZoneKind.Open : (BodyZoneKind?)null;
            _chest.Kind = open ? BodyZoneKind.Open : (BodyZoneKind?)null;
            _bellPart.Wide = _chest.Wide = open;
            _front.Kind = there && !open ? BodyZoneKind.Shielded : (BodyZoneKind?)null;
            _zones.Tick(_health.Fraction, _joinManager.Players);
        }
    }
}
