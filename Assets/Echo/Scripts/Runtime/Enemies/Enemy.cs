using System;
using System.Collections.Generic;
using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// One enemy: picks the nearest living player, runs its archetype's brain (from its config type), moves with a
    /// CharacterController, takes sword hits, and shows its telegraphs and health with placeholder visuals.
    /// Spawned and initialised by <see cref="Echo.Arena.WaveArena"/>.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed partial class Enemy : MonoBehaviour, IHittable
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color TelegraphColor = new Color(1f, 0.95f, 0.35f);
        const float Gravity = 30f;
        const float FlashDuration = 0.08f;
        const float DeathDuration = 0.5f;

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

        [Tooltip("Ranged only: projectile material.")]
        [SerializeField] Material _projectileMaterial;

        [Tooltip("Boss only: flat circle marking where a slam will land.")]
        [SerializeField] GameObject _slamMarker;

        [Tooltip("Boss only: flat strip marking a charge's path while it winds up.")]
        [SerializeField] GameObject _chargeMarker;

        [Tooltip("Melee enemies and the boss: see-through material for boxes showing where their attacks hit. None = no boxes.")]
        [SerializeField] Material _attackZoneMaterial;

        readonly Collider[] _overlaps = new Collider[8];
        readonly HashSet<PlayerController> _hitThisAttack = new HashSet<PlayerController>();
        CharacterController _characterController;
        Renderer[] _renderers;
        MaterialPropertyBlock _block;
        Color _baseColor = Color.white;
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

        public event Action<Enemy> Died;

        /// <summary>Raised when the boss wants helpers: (boss, how many Lungers).</summary>
        public event Action<Enemy, int> SummonRequested;

        public EnemyConfig Config => _config;
        public Health Health { get; private set; }
        public bool IsDead => Health.IsDead;
        public MeleeEnemyBrain Melee => _melee;
        public RangedEnemyBrain Ranged => _ranged;
        public BossBrain Boss => _boss;

        /// <param name="players">The party, for targeting.</param>
        /// <param name="alert">If true it hunts the nearest living player at any distance (wave enemies).</param>
        public void Initialize(IReadOnlyList<PlayerController> players, bool alert = false)
        {
            _players = players;
            _alert = alert;
        }

        void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            _renderers = _visual != null ? _visual.GetComponentsInChildren<Renderer>() : GetComponentsInChildren<Renderer>();
            _block = new MaterialPropertyBlock();
            if (_renderers.Length > 0 && _renderers[0].sharedMaterial != null)
            {
                _baseColor = _renderers[0].sharedMaterial.GetColor(BaseColorId);
            }

            Health = new Health(_config.MaxHealth);
            var facing = new Vector2(transform.forward.x, transform.forward.z);
            switch (_config)
            {
                case MeleeEnemyConfig melee:
                    _melee = new MeleeEnemyBrain(melee, facing);
                    break;
                case RangedEnemyConfig ranged:
                    _ranged = new RangedEnemyBrain(ranged, facing);
                    break;
                case BossConfig boss:
                    _boss = new BossBrain(boss, facing);
                    break;
                default:
                    throw new InvalidOperationException($"{name}: unsupported enemy config {_config}.");
            }

            if (_aimLine != null)
            {
                _aimLine.SetActive(false);
            }

            HideBossMarkers();
            CreateAttackZones();
        }

        public void ReceiveHit(in HitInfo hit)
        {
            if (IsDead)
            {
                return;
            }

            bool killed = Health.Damage(hit.Damage);
            FloatingText.Spawn(transform.position + Vector3.up * (_characterController.height + 0.4f),
                Mathf.RoundToInt(hit.Damage).ToString(), hit.DisplayColor);
            float knockback = _config.KnockbackSpeed * (hit.IsHeavy ? _config.HeavyKnockbackMultiplier : 1f);
            _knockback = new Vector2(hit.Direction.x, hit.Direction.z) * knockback;
            _hitStopTimer = hit.HitStop;
            _flashTimer = FlashDuration;
            UpdateHealthBar();

            if (killed)
            {
                Die();
                return;
            }

            _melee?.Stagger();
            _ranged?.Stagger();
            if (_boss != null)
            {
                var bossConfig = (BossConfig)_config;
                float poise = hit.Damage * (hit.IsHeavy ? bossConfig.HeavyPoiseMultiplier : 1f);
                if (_boss.TakePoiseDamage(poise))
                {
                    FloatingText.Spawn(transform.position + Vector3.up * (_characterController.height + 1f), "BREAK!", new Color(1f, 0.85f, 0.3f));
                }
            }
        }

        /// <summary>A player parried one of its attacks: a long stagger, or for the Bulwark a chunk of poise.</summary>
        void OnParried()
        {
            if (IsDead)
            {
                return;
            }

            _hitStopTimer = Mathf.Max(_hitStopTimer, _config.ParriedHitStop);
            _melee?.Stagger(_config.ParriedStaggerDuration);
            _ranged?.Stagger(_config.ParriedStaggerDuration);
            if (_boss != null && _boss.TakePoiseDamage(((BossConfig)_config).ParryPoiseDamage))
            {
                FloatingText.Spawn(transform.position + Vector3.up * (_characterController.height + 1f), "BREAK!", new Color(1f, 0.85f, 0.3f));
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
                Health.Damage(Health.Current);
                Die();
                return;
            }

            EnemySenses senses = Sense();
            if (_boss != null)
            {
                TickBoss(dt, senses);
                UpdateColor();
                return;
            }

            Vector2 velocity;
            Vector2 facing;
            if (_melee != null)
            {
                _melee.Tick(dt, senses);
                velocity = _melee.Velocity;
                facing = _melee.Facing;
            }
            else
            {
                _ranged.Tick(dt, senses);
                velocity = _ranged.Velocity;
                facing = _ranged.Facing;
            }

            _knockback = Vector2.MoveTowards(_knockback, Vector2.zero, _config.KnockbackDeceleration * dt);
            velocity += _knockback;
            _verticalSpeed = _characterController.isGrounded ? -2f : _verticalSpeed - Gravity * dt;
            _characterController.Move(new Vector3(velocity.x, _verticalSpeed, velocity.y) * dt);
            transform.rotation = Quaternion.LookRotation(new Vector3(facing.x, 0f, facing.y), Vector3.up);

            if (_melee != null && _melee.StrikeLiveThisTick)
            {
                StrikePlayers();
            }

            if (_ranged != null && _ranged.FiredThisTick)
            {
                Fire();
            }

            if (_aimLine != null)
            {
                _aimLine.SetActive(_ranged != null && _ranged.IsTelegraphing);
            }

            UpdateColor();
        }

        void LateUpdate()
        {
            // Keep the bar square to the fixed-yaw camera instead of turning with the body.
            if (_healthBarFill != null)
            {
                _healthBarFill.parent.rotation = Quaternion.identity;
            }
        }

        EnemySenses Sense()
        {
            _target = null;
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

                    float distance = Vector3.Distance(player.transform.position, transform.position);
                    if (distance < best)
                    {
                        best = distance;
                        _target = player;
                    }
                }
            }

            bool engaged = _melee != null ? _melee.State != MeleeState.Idle
                : _ranged != null ? _ranged.State != RangedState.Idle
                : _boss.State != BossState.Idle;
            float range = _alert ? float.MaxValue : engaged ? _config.DisengageRange : _config.AggroRange;
            if (_target == null || best > range)
            {
                _target = null;
                return EnemySenses.None;
            }

            Vector3 offset = _target.transform.position - transform.position;
            return new EnemySenses(true, new Vector2(offset.x, offset.z));
        }

        void StrikePlayers()
        {
            NewAttack(_melee.AttackId);

            var config = (MeleeEnemyConfig)_config;
            Vector3 center = transform.TransformPoint(config.HitboxCenter);
            int count = Physics.OverlapBoxNonAlloc(center, config.HitboxSize * 0.5f, _overlaps, transform.rotation,
                Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var player = _overlaps[i].GetComponentInParent<PlayerController>();
                if (player == null || player.IsDead || !_hitThisAttack.Add(player))
                {
                    continue;
                }

                player.ReceiveHit(new IncomingHit(config.Damage, transform.forward, config.PlayerKnockbackSpeed, parryable: true, parried: OnParried));
            }
        }

        void Fire()
        {
            var config = (RangedEnemyConfig)_config;
            Vector3 origin = _muzzle != null ? _muzzle.position : transform.position + Vector3.up;
            Vector3 direction = transform.forward;
            direction.y = 0f;
            EnemyProjectile.Spawn(origin, direction.normalized, config, _projectileMaterial);
        }

        void Die()
        {
            _melee?.Kill();
            _ranged?.Kill();
            _boss?.Kill();
            FinishLeap();
            HideBossMarkers();
            HideAttackZones();
            _characterController.enabled = false;
            if (_aimLine != null)
            {
                _aimLine.SetActive(false);
            }

            _deathTimer = 0f;
            Died?.Invoke(this);
        }

        void UpdateDeath(float dt)
        {
            _deathTimer += dt;
            float t = Mathf.Clamp01(_deathTimer / DeathDuration);
            if (_visual != null)
            {
                _visual.localScale = Vector3.one * (1f - t);
            }

            if (_healthBarFill != null)
            {
                _healthBarFill.parent.gameObject.SetActive(false);
            }

            if (t >= 1f)
            {
                Destroy(gameObject);
            }
        }

        void UpdateHealthBar()
        {
            if (_healthBarFill != null)
            {
                Vector3 scale = _healthBarFill.localScale;
                scale.x = Health.Fraction;
                _healthBarFill.localScale = scale;
                Vector3 position = _healthBarFill.localPosition;
                position.x = (Health.Fraction - 1f) * 0.5f;
                _healthBarFill.localPosition = position;
            }
        }

        void UpdateColor()
        {
            UpdateAttackZones();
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

        void OnDrawGizmosSelected()
        {
            if (_config is MeleeEnemyConfig melee)
            {
                Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.5f);
                Gizmos.matrix = Matrix4x4.TRS(transform.TransformPoint(melee.HitboxCenter), transform.rotation, Vector3.one);
                Gizmos.DrawWireCube(Vector3.zero, melee.HitboxSize);
            }
        }
    }
}
