using System.Collections.Generic;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Menus;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.Player
{
    /// <summary>
    /// Thin bridge between one player's input, the <see cref="CharacterMotor"/>, <see cref="PlayerCombat"/> and Unity's
    /// CharacterController.
    /// Spawned and initialised by <see cref="PlayerJoinManager"/>.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color DustColor = new Color(0.78f, 0.7f, 0.66f);
        static readonly Color ParryColor = new Color(0.35f, 0.95f, 1f);
        const float ProtectionFlickerPeriod = 0.12f;

        /// <summary>A roll cut short (e.g. into a dash attack) finishes its placeholder tumble at this speed (deg/s).</summary>
        const float TumbleFinishSpeed = 1800f;

        // Knocked down: how far the body tips back (degrees) and drops (m), and how long getting up takes (s).
        const float KnockdownAngle = 78f;
        const float KnockdownDrop = 0.62f;
        const float KnockdownGetUpTime = 0.22f;

        [SerializeField] MovementConfig _config;
        [SerializeField] PlayerVitalsConfig _vitals;

        [Tooltip("Placeholder body pivot (at mid-height) that tumbles forward during a roll.")]
        [SerializeField] Transform _visual;

        [Tooltip("Toon material with vertex colour, for the chips when the player is slammed into a wall.")]
        [SerializeField] Material _debrisMaterial;

        readonly List<Vector3> _otherPlayerPositions = new List<Vector3>(4);
        CharacterController _characterController;
        CharacterMotor _motor;
        PlayerInputSource _input;
        Transform _cameraTransform;
        IReadOnlyList<PlayerController> _party;
        PartyConfig _partyConfig;
        PlayerCombat _combat;
        float _hitStopTimer;
        bool _pendingJump;
        bool _pendingDodge;
        bool _pendingAttack;
        bool _pendingHeavy;
        bool _pendingParry;
        PlayerLife _life;
        ParryState _parry;
        Color _appliedColor;
        float _tumble;
        Vector2 _knockback;
        bool _slammed;
        float _down;
        Vector3 _spawnPosition;
        Vector3 _visualRestPosition;

        // With an animated model the roll, death and flinch come from its clips, not the placeholder transforms.
        bool _animated;
        float _flashTimer;
        bool _wipeRespawnPending;
        PlayerController _reviver;
        int _reviverHitsAtStart;

        /// <summary>Monotonic count of non-ignored hits taken by this player (used to interrupt partner revives).</summary>
        public int HitsTaken { get; private set; }

        public int PlayerIndex { get; private set; }
        public Vector3 Velocity => _motor.Velocity;
        public bool IsRolling => _motor.IsRolling;
        public bool IsAttacking => _combat != null && _combat.IsAttacking;

        /// <summary>The attack in progress; None when not attacking.</summary>
        public AttackKind CurrentAttack => _combat != null ? _combat.Combo.Kind : AttackKind.None;
        public bool IsDead => _life.IsDead;
        public bool IsStunned => _life.IsStunned;

        /// <summary>Knocked off their feet by a heavy blow.</summary>
        public bool IsThrown => _life.IsThrown;

        /// <summary>How many times this player has been thrown into a wall.</summary>
        public int WallSlams { get; private set; }
        public bool IsGrounded { get; private set; }

        /// <summary>The body's radius on the ground (m).</summary>
        public float BodyRadius => _characterController.radius;

        /// <summary>How many attacks this player has parried.</summary>
        public int ParriesLanded { get; private set; }

        /// <summary>Goes up each time the game moves the player (falls, respawns).</summary>
        public int TeleportCount { get; private set; }
        public float RollDuration => _config.RollDuration;

        /// <summary>Changes each time a swing starts (0 before the first).</summary>
        public int SwingId => _combat != null ? _combat.Combo.SwingId : 0;

        /// <summary>Which swing of the light combo is playing (0-based), or -1.</summary>
        public int ComboStepIndex => _combat != null ? _combat.Combo.StepIndex : -1;

        /// <summary>Holding a charged heavy before it swings.</summary>
        public bool IsCharging => _combat != null && _combat.Combo.IsCharging;

        /// <summary>A plunging smash is diving.</summary>
        public bool IsPlunging => _combat != null && _combat.Combo.IsPlunging;

        /// <summary>Timing of the current attack, or null.</summary>
        public AttackStep CurrentAttackStep => _combat != null ? _combat.Combo.CurrentStep : null;

        /// <summary>Startup + active + recovery of the current attack, or 0 when not attacking.</summary>
        public float CurrentAttackDuration => _combat != null && _combat.Combo.CurrentStep != null ? _combat.Combo.CurrentStep.Total : 0f;

        /// <summary>Health, stun and respawn state (read-only use, e.g. the HUD).</summary>
        public PlayerLife Life => _life;
        public ParryState Parry => _parry;

        /// <summary>Melee enemies take turns attacking this player; so do ranged ones, separately.</summary>
        public AttackTurns MeleeTurns { get; } = new AttackTurns();
        public AttackTurns RangedTurns { get; } = new AttackTurns();

        /// <summary>How long a parry that catches nothing keeps the player busy (s): window plus whiff recovery.</summary>
        public float ParryDuration => _vitals.ParryWindow + _vitals.ParryWhiffRecovery;
        public PlayerInputSource InputSource => _input;

        /// <summary>What they carry in both hands, or null.</summary>
        public ILoad Load { get; private set; }
        public Color Color { get; private set; } = Color.white;

        public void Initialize(int playerIndex, PlayerInputSource input, Transform cameraTransform,
            IReadOnlyList<PlayerController> party, PartyConfig partyConfig, Vector3 spawnPosition)
        {
            _spawnPosition = spawnPosition;
            PlayerIndex = playerIndex;
            _input = input;
            _cameraTransform = cameraTransform;
            _party = party;
            _partyConfig = partyConfig;
            name = $"Player {playerIndex + 1}";
            Color = partyConfig.ColorFor(playerIndex);
            ApplyColor(Color);
            if (GetComponent<ReviveIndicator>() == null)
            {
                gameObject.AddComponent<ReviveIndicator>();
            }
        }

        void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            _motor = new CharacterMotor(_config);
            _combat = GetComponent<PlayerCombat>();
            _life = new PlayerLife(_vitals);
            _parry = new ParryState(_vitals);
            _animated = GetComponent<PlayerAnimator>() != null;
            if (_visual != null)
            {
                _visualRestPosition = _visual.localPosition;
            }
        }

        /// <summary>Puts something into their hands.</summary>
        public void Take(ILoad load) => Load = load;

        /// <summary>It is out of their hands again.</summary>
        public void LetGo(ILoad load)
        {
            if (ReferenceEquals(Load, load))
            {
                Load = null;
            }
        }

        /// <summary>Drops a swing they are in the middle of, for something that needs their hands now.</summary>
        public void CutShort()
        {
            _combat?.Interrupt();
        }

        /// <summary>Where this player comes back when no partner is alive, and after falling into a pit.</summary>
        public void SetRespawnPoint(Vector3 position)
        {
            _spawnPosition = position;
        }

        /// <summary>An enemy attack connected: lose health, get knocked back and stunned, or die.</summary>
        public void ReceiveHit(in IncomingHit hit)
        {
            if (_life.IsDead)
            {
                return;
            }

            if (hit.Parryable && _parry.TryDeflect())
            {
                ParriesLanded++;
                hit.Parried?.Invoke();
                _hitStopTimer = Mathf.Max(_hitStopTimer, _vitals.ParryHitStop);
                FloatingText.Spawn(transform.position + Vector3.up * 2.3f, "Parry!", ParryColor);
                return;
            }

            // Only a hit taken while committed (attacking, or recovering from a parry) staggers; a heavy blow always throws, a hook always drags.
            bool committed = hit.Drags || IsAttacking || _parry.Phase == ParryPhase.Recovering;
            HitResult result = _life.TakeHit(hit.Damage, committed, hit.Throws);
            if (result == HitResult.Ignored)
            {
                return;
            }

            HitsTaken++;
            Load = null;
            if (result == HitResult.Staggered || result == HitResult.Thrown)
            {
                _combat?.Interrupt();
                _motor.CancelRoll();
                _parry.Cancel();
                _knockback = new Vector2(hit.Direction.x, hit.Direction.z) * hit.KnockbackSpeed;
            }

            if (result == HitResult.Thrown)
            {
                _slammed = false;
                _motor.SetVerticalVelocity(_vitals.ThrownLift);
                if (_knockback.sqrMagnitude > 0.01f)
                {
                    // Knocked onto their back: facing what hit them.
                    FaceExactly(-_knockback.normalized);
                }
            }

            float hitStop = result == HitResult.Thrown ? _vitals.ThrownHitStop : _vitals.HurtHitStop;
            _hitStopTimer = Mathf.Max(_hitStopTimer, hitStop);
            CameraShake.Add(result == HitResult.Thrown ? 0.75f : 0.3f);

            _flashTimer = _vitals.HitFlashDuration;
            ApplyColor(Color.white);
            FloatingText.Spawn(transform.position + Vector3.up * 2.3f, $"-{Mathf.RoundToInt(hit.Damage)}", new Color(1f, 0.3f, 0.3f));
            if (result == HitResult.Killed)
            {
                Die();
            }
        }

        void Update()
        {
            // While the game is paused, and on the frame it resumes (the click on Resume must not swing the sword).
            if (_input == null || GamePause.BlocksGameplayInput)
            {
                return;
            }

            // Collect this frame's presses. During hit stop they are held, not lost, and delivered when it ends.
            _pendingJump |= _input.JumpPressedThisFrame;
            _pendingDodge |= _input.DodgePressedThisFrame;
            _pendingAttack |= _input.AttackPressedThisFrame;
            _pendingHeavy |= _input.HeavyAttackPressedThisFrame;
            _pendingParry |= _input.ParryPressedThisFrame;
            float deltaTime = Time.deltaTime;
            if (_life.IsDead)
            {
                ClearPendingPresses();
                if (deltaTime > 0f)
                {
                    UpdateDowned(deltaTime);
                }

                return;
            }

            UpdateTint(deltaTime);
            if (_hitStopTimer > 0f)
            {
                _hitStopTimer -= deltaTime;
                return;
            }

            // Zero-length frames (e.g. paused time) must not call Move: a zero move makes CharacterController report
            // "not grounded", which would block attacks and rolls on the next real frame.
            if (deltaTime <= 0f)
            {
                return;
            }

            Vector2 move = ToWorldDirection(_input.Move);
            Vector3 forward3 = transform.forward;
            var facing = new Vector2(forward3.x, forward3.z);

            if (transform.position.y < _vitals.FallKillHeight)
            {
                RecoverFromFall();
                return;
            }

            _life.Tick(deltaTime);
            bool stunned = _life.IsStunned;
            if (stunned)
            {
                // Hit stun: no control, presses are dropped, knockback fades.
                _parry.Cancel();
                ClearPendingPresses();
                float fade = _life.IsThrown ? _vitals.ThrownDeceleration : _vitals.KnockbackDeceleration;
                _knockback = Vector2.MoveTowards(_knockback, Vector2.zero, fade * deltaTime);
            }

            bool grounded = _characterController.isGrounded;
            IsGrounded = grounded;

            if (Load != null && !stunned)
            {
                if (_pendingDodge || _pendingParry || _pendingHeavy)
                {
                    Load = null;
                }
                else
                {
                    move *= Load.SpeedShare;
                    if (_pendingAttack)
                    {
                        Load.Use(this, move);
                    }
                }

                _pendingAttack = false;
            }

            // Parry: only from neutral on the ground (not mid-attack or mid-roll); while busy, nothing else can start.
            _parry.Tick(deltaTime);
            bool comboBusy = _combat != null && _combat.Combo.IsAttacking;
            if (_pendingParry && !stunned && grounded && !_motor.IsRolling && !comboBusy)
            {
                _parry.TryStart();
            }

            bool parrying = _parry.IsBusy;
            if (parrying)
            {
                _pendingAttack = _pendingHeavy = _pendingJump = _pendingDodge = false;
            }

            float hitStop = 0f;
            bool attacking = false;
            Vector2 attackVelocity = Vector2.zero;
            float gravityScale = 1f;
            if (_combat != null && !stunned)
            {
                Vector3 velocity = _motor.Velocity;
                var comboInput = new ComboInput(_pendingAttack, _pendingHeavy, grounded, _motor.IsRolling, _motor.RollProgress,
                    move, facing, new Vector2(velocity.x, velocity.z), _input.HeavyAttackHeld);
                hitStop = _combat.Tick(deltaTime, comboInput);

                ComboState combo = _combat.Combo;
                if (combo.ChargeLevelUpThisTick)
                {
                    // The echo light flashes at each charge level.
                    _flashTimer = _vitals.HitFlashDuration;
                    ApplyColor(Color.white);
                }

                if (combo.StartedThisTick)
                {
                    _life.EndProtection();
                    if (_motor.IsRolling)
                    {
                        _motor.CancelRoll();
                    }

                    if (combo.Kind == AttackKind.Aerial)
                    {
                        _motor.SetVerticalVelocity(combo.AerialLaunchSpeed);
                    }
                }

                // The plunging smash hangs, then dives at a fixed speed.
                float? vertical = combo.VerticalVelocityOverride;
                if (vertical.HasValue)
                {
                    _motor.SetVerticalVelocity(vertical.Value);
                }

                attacking = combo.IsAttacking;
                attackVelocity = combo.HorizontalVelocity;
                gravityScale = combo.GravityScale;
                if (attacking)
                {
                    FaceExactly(combo.AttackDirection);
                }
            }

            if (stunned)
            {
                attackVelocity = _knockback;
            }

            var motorInput = new MotorInput(move, _pendingJump, _input.JumpHeld, grounded, _pendingDodge, facing,
                isLocked: attacking || stunned || parrying, lockedHorizontalVelocity: attackVelocity, gravityScale: gravityScale);
            ClearPendingPresses();

            Vector3 delta = _motor.Tick(motorInput, deltaTime);
            delta = ApplyLeash(delta);

            Vector3 from = transform.position;
            CollisionFlags collisions = _characterController.Move(delta);
            if (_life.IsThrown && !_slammed && (collisions & CollisionFlags.Sides) != 0)
            {
                CheckWallSlam(delta, transform.position - from);
            }

            if ((collisions & CollisionFlags.Above) != 0)
            {
                _motor.OnCeilingHit();
            }

            if (_motor.IsRolling)
            {
                FaceExactly(_motor.RollDirection);
            }
            else if (!attacking && !stunned && !parrying)
            {
                FaceDirection(move);
            }

            UpdateVisual(deltaTime);
            _hitStopTimer = Mathf.Max(_hitStopTimer, hitStop);
        }

        /// <summary>Thrown hard into something solid: they crumple there, with chips off the wall, and stay down longer.</summary>
        void CheckWallSlam(Vector3 wanted, Vector3 moved)
        {
            Vector2 heading = _knockback.normalized;
            float into = Vector2.Dot(new Vector2(wanted.x, wanted.z), heading);
            float got = Vector2.Dot(new Vector2(moved.x, moved.z), heading);
            if (_knockback.magnitude < _vitals.WallSlamSpeed || got > into * 0.5f || !_life.SlamIntoWall())
            {
                return;
            }

            _slammed = true;
            WallSlams++;
            _hitStopTimer = Mathf.Max(_hitStopTimer, _vitals.ThrownHitStop);
            CameraShake.Add(0.9f);
            var back = new Vector3(-heading.x, 0f, -heading.y);
            ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up - back * _characterController.radius, back, DustColor, Color.white, 14, 6f, 0.22f);
            _knockback *= -0.15f;
        }

        /// <summary>How fast a hit has to send them off for them to get this far before they are in control again (m/s).</summary>
        public float SpeedToSend(float metres)
        {
            float time = _vitals.HitStunDuration, fade = _vitals.KnockbackDeceleration, slides = 0.5f * fade * time * time;
            return metres >= slides ? metres / time + 0.5f * fade * time : Mathf.Sqrt(2f * fade * Mathf.Max(0f, metres));
        }

        /// <summary>Shoved by something solid that moves (a boss's body). Slides along walls; never counts as walking.</summary>
        public void Shove(Vector3 offset)
        {
            if (!IsDead && _characterController.enabled && offset.sqrMagnitude > 1e-8f)
            {
                // A little downward too, or the controller would report leaving the ground.
                offset.y = IsGrounded ? -0.05f : 0f;
                _characterController.Move(offset);
            }
        }

        /// <summary>Moved along with the platform they stand on (a lift). They keep their own movement; never counts as a teleport.</summary>
        public void Ride(Vector3 delta)
        {
            if (!IsDead && _characterController.enabled && delta.sqrMagnitude > 1e-10f)
            {
                _characterController.Move(delta);
            }
        }

        void ClearPendingPresses()
        {
            _pendingJump = _pendingDodge = _pendingAttack = _pendingHeavy = _pendingParry = false;
        }

        /// <summary>
        /// Hit flash, then the parry window (cyan), then the heavy's charge building, then a flicker while protected
        /// after a stagger.
        /// </summary>
        void UpdateTint(float deltaTime)
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= deltaTime;
            }

            Color target = Color;
            if (_flashTimer > 0f)
            {
                target = Color.white;
            }
            else if (_parry.Phase == ParryPhase.Active)
            {
                target = ParryColor;
            }
            else if (IsCharging)
            {
                // The echo light builds while a heavy charges: brighter at each level, pulsing faster.
                int level = _combat.Combo.ChargeLevel;
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 2f * (2f + 3f * level));
                target = Color.Lerp(Color, Color.white, 0.2f + 0.3f * level + 0.15f * pulse);
            }
            else if (_life.IsProtected && Mathf.Repeat(Time.time, ProtectionFlickerPeriod) < ProtectionFlickerPeriod * 0.5f)
            {
                target = Color.Lerp(Color, Color.white, 0.6f);
            }

            if (target != _appliedColor)
            {
                ApplyColor(target);
            }
        }

        void RecoverFromFall()
        {
            // Back to the last checkpoint (never next to a partner, who may be standing at the edge of the pit).
            CarryTo(_spawnPosition, _vitals.FallDamage);
        }

        /// <summary>A pit or a flood takes them and puts them down somewhere safe, hurt. Whatever they were doing is over.</summary>
        public void CarryTo(Vector3 position, float damage)
        {
            if (IsDead)
            {
                return;
            }

            Teleport(position);
            _motor.Stop();
            _combat?.Interrupt();
            _parry.Cancel();
            _knockback = Vector2.zero;
            if (damage >= 0.5f)
            {
                HitsTaken++;
                FloatingText.Spawn(transform.position + Vector3.up * 2.3f, $"-{Mathf.RoundToInt(damage)}", new Color(1f, 0.3f, 0.3f));
            }

            if (_life.TakeFallDamage(damage) == HitResult.Killed)
            {
                Die();
            }
        }

        /// <summary>Moves the player instantly (counted as a teleport, never as walking past anything).</summary>
        public void PlaceAt(Vector3 position)
        {
            _motor.Stop();
            _knockback = Vector2.zero;
            Teleport(position);
        }

        void Teleport(Vector3 position)
        {
            TeleportCount++;
            bool wasEnabled = _characterController.enabled;
            _characterController.enabled = false;
            transform.position = position + Vector3.up * 0.05f;
            _characterController.enabled = wasEnabled;
        }

        void Die()
        {
            _flashTimer = 0f;
            _down = 0f;
            _reviver = null;
            _wipeRespawnPending = !HasLivingPartner();
            if (_visual != null)
            {
                _visual.localPosition = _visualRestPosition;
                _visual.localRotation = Quaternion.identity;
            }

            _characterController.enabled = false;
            if (_visual != null && !_animated)
            {
                // Placeholder: lie flat until respawn.
                _visual.localRotation = Quaternion.Euler(90f, 0f, 0f);
                _visual.localPosition = new Vector3(0f, 0.4f, 0f);
            }

            ApplyColor(Color.Lerp(Color, Color.black, 0.6f));
        }

        void UpdateDowned(float deltaTime)
        {
            bool autoReturn = SettingsService.Current.AutoReturnOnDown;
            bool hasLivingPartner = HasLivingPartner();
            if (!hasLivingPartner)
            {
                _wipeRespawnPending = true;
            }

            // Solo, party wipe (both down), or Auto-return menu option -> standard timed respawn.
            if (autoReturn || _wipeRespawnPending || !hasLivingPartner)
            {
                _reviver = null;
                _life.BeginAutoRespawn();
                if (_life.Tick(deltaTime))
                {
                    Respawn(forceCheckpoint: _wipeRespawnPending);
                }

                return;
            }

            // Co-op partner revive (D63): 2 s standing near restores half HP; any hit on the reviver resets progress.
            PlayerController near = FindRevivingPartner();
            bool interrupted = false;
            if (near != null)
            {
                if (near != _reviver)
                {
                    _reviver = near;
                    _reviverHitsAtStart = near.HitsTaken;
                }
                else if (near.HitsTaken != _reviverHitsAtStart)
                {
                    interrupted = true;
                    _reviverHitsAtStart = near.HitsTaken;
                    FloatingText.Spawn(transform.position + Vector3.up * 2.2f, "Interrupted!", new Color(1f, 0.48f, 0.35f));
                }
            }
            else
            {
                _reviver = null;
            }

            if (_life.TickPartnerRevive(deltaTime, near != null, interrupted))
            {
                Revive();
            }
        }

        bool HasLivingPartner()
        {
            if (_party == null)
            {
                return false;
            }

            for (int i = 0; i < _party.Count; i++)
            {
                PlayerController other = _party[i];
                if (other != this && other != null && !other.IsDead)
                {
                    return true;
                }
            }

            return false;
        }

        PlayerController FindRevivingPartner()
        {
            if (_party == null)
            {
                return null;
            }

            float maxDistSq = _vitals.ReviveRadius * _vitals.ReviveRadius;
            PlayerController best = null;
            float bestDistSq = maxDistSq;
            Vector3 here = transform.position;
            for (int i = 0; i < _party.Count; i++)
            {
                PlayerController other = _party[i];
                if (other == this || other == null || other.IsDead)
                {
                    continue;
                }

                Vector3 delta = other.transform.position - here;
                if (Mathf.Abs(delta.y) > 2.5f)
                {
                    continue;
                }

                float horizSq = delta.x * delta.x + delta.z * delta.z;
                if (horizSq <= bestDistSq)
                {
                    bestDistSq = horizSq;
                    best = other;
                }
            }

            return best;
        }

        void Revive()
        {
            _wipeRespawnPending = false;
            _reviver = null;
            _characterController.enabled = true;
            _life.Revive();
            _motor.Stop();
            _combat?.Interrupt();
            _parry.Cancel();
            _knockback = Vector2.zero;
            if (_visual != null)
            {
                _visual.localPosition = _visualRestPosition;
            }

            _tumble = 0f;
            _down = 0f;
            UpdateVisual(0f);
            ApplyColor(Color);
            FloatingText.Spawn(transform.position + Vector3.up * 2.3f, "Revived!", new Color(0.35f, 1f, 0.65f));
        }

        void Respawn(bool forceCheckpoint = false)
        {
            _otherPlayerPositions.Clear();
            if (!forceCheckpoint && _party != null)
            {
                for (int i = 0; i < _party.Count; i++)
                {
                    if (_party[i] != this && _party[i] != null && !_party[i].IsDead)
                    {
                        _otherPlayerPositions.Add(_party[i].transform.position);
                    }
                }
            }

            _wipeRespawnPending = false;
            _reviver = null;
            float offset = _vitals.RespawnOffset;
            transform.position = PlayerLife.ChooseRespawnPosition(_otherPlayerPositions, _spawnPosition, offset) + Vector3.up * 0.05f;
            TeleportCount++;
            _characterController.enabled = true;
            _life.Respawn();
            _motor.Stop();
            _combat?.Interrupt();
            _parry.Cancel();
            _knockback = Vector2.zero;
            if (_visual != null)
            {
                _visual.localPosition = _visualRestPosition;
            }

            _tumble = 0f;
            _down = 0f;
            UpdateVisual(0f);
            ApplyColor(Color);
        }

        void OnDestroy()
        {
            _input?.Dispose();
            _input = null;
        }

        Vector2 ToWorldDirection(Vector2 stick)
        {
            if (_cameraTransform == null)
            {
                return stick;
            }

            Vector3 forward = Vector3.ProjectOnPlane(_cameraTransform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(_cameraTransform.right, Vector3.up).normalized;
            Vector3 world = right * stick.x + forward * stick.y;
            return new Vector2(world.x, world.z);
        }

        Vector3 ApplyLeash(Vector3 delta)
        {
            if (_party == null || _party.Count < 2 || _partyConfig == null || _partyConfig.SeparationLimit == SeparationLimit.Free)
            {
                return delta;
            }

            _otherPlayerPositions.Clear();
            for (int i = 0; i < _party.Count; i++)
            {
                if (_party[i] != this && _party[i] != null)
                {
                    _otherPlayerPositions.Add(_party[i].transform.position);
                }
            }

            float start = _partyConfig.SoftSeparationStart;
            float stop = _partyConfig.SeparationLimit == SeparationLimit.Soft ? _partyConfig.SoftSeparationStop : start;
            return CoopLeash.Constrain(transform.position, delta, _otherPlayerPositions, start, stop);
        }

        void FaceExactly(Vector2 direction)
        {
            transform.rotation = Quaternion.LookRotation(new Vector3(direction.x, 0f, direction.y), Vector3.up);
        }

        void FaceDirection(Vector2 move)
        {
            if (move.sqrMagnitude < 0.01f)
            {
                return;
            }

            Quaternion target = Quaternion.LookRotation(new Vector3(move.x, 0f, move.y), Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, _config.TurnSpeed * Time.deltaTime);
        }

        void UpdateVisual(float deltaTime)
        {
            if (_visual == null)
            {
                return;
            }

            // Placeholder: one forward tumble per roll, so the roll's timing is readable without animation. A roll cut
            // short finishes its turn quickly instead of snapping upright, so roll → attack reads as one motion.
            if (_animated)
            {
                _tumble = 0f;
            }
            else if (_motor.IsRolling)
            {
                _tumble = 360f * _motor.RollProgress;
            }
            else if (_tumble > 0f)
            {
                _tumble += TumbleFinishSpeed * deltaTime;
                if (_tumble >= 360f)
                {
                    _tumble = 0f;
                }
            }

            // Lean into the strike (eases in and out with the swing).
            float lean = 0f;
            if (_combat != null && _combat.Combo.CurrentStep != null)
            {
                lean = _combat.Combo.CurrentStep.BodyLean * _combat.Combo.StrikeBlend;
            }

            // Knocked down: flung onto the back at once, held there, then up again as control returns.
            float down = _life.IsThrown ? Mathf.Clamp01(_life.StunLeft / KnockdownGetUpTime) : 0f;
            _down = Mathf.MoveTowards(_down, down, deltaTime / (down > _down ? 0.09f : 0.2f));
            float lie = _down * _down * (3f - 2f * _down);
            if (_animated || lie > 0f)
            {
                _visual.localPosition = _visualRestPosition + Vector3.down * (KnockdownDrop * lie);
            }

            _visual.localRotation = Quaternion.Euler(_tumble + lean - KnockdownAngle * lie, 0f, 0f);
        }

        void ApplyColor(Color color)
        {
            _appliedColor = color;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            foreach (Renderer meshRenderer in GetComponentsInChildren<Renderer>())
            {
                meshRenderer.SetPropertyBlock(block);
            }
        }
    }
}
