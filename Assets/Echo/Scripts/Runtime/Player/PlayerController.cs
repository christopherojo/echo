using System.Collections.Generic;
using Echo.Combat;
using Echo.Session;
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

        [SerializeField] MovementConfig _config;

        [Tooltip("Placeholder body pivot (at mid-height) that tumbles forward during a roll.")]
        [SerializeField] Transform _visual;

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

        public int PlayerIndex { get; private set; }
        public Vector3 Velocity => _motor.Velocity;
        public bool IsRolling => _motor.IsRolling;
        public bool IsAttacking => _combat != null && _combat.IsAttacking;
        public PlayerInputSource InputSource => _input;
        public Color Color { get; private set; } = Color.white;

        public void Initialize(int playerIndex, PlayerInputSource input, Transform cameraTransform,
            IReadOnlyList<PlayerController> party, PartyConfig partyConfig)
        {
            PlayerIndex = playerIndex;
            _input = input;
            _cameraTransform = cameraTransform;
            _party = party;
            _partyConfig = partyConfig;
            name = $"Player {playerIndex + 1}";
            Color = partyConfig.ColorFor(playerIndex);
            ApplyColor(Color);
        }

        void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            _motor = new CharacterMotor(_config);
            _combat = GetComponent<PlayerCombat>();
        }

        void Update()
        {
            if (_input == null)
            {
                return;
            }

            // Collect this frame's presses. During hit stop they are held, not lost, and delivered when it ends.
            _pendingJump |= _input.JumpPressedThisFrame;
            _pendingDodge |= _input.DodgePressedThisFrame;
            _pendingAttack |= _input.AttackPressedThisFrame;
            _pendingHeavy |= _input.HeavyAttackPressedThisFrame;
            float deltaTime = Time.deltaTime;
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

            bool grounded = _characterController.isGrounded;
            float hitStop = 0f;
            bool attacking = false;
            Vector2 attackVelocity = Vector2.zero;
            float gravityScale = 1f;
            if (_combat != null)
            {
                Vector3 velocity = _motor.Velocity;
                var comboInput = new ComboInput(_pendingAttack, _pendingHeavy, grounded, _motor.IsRolling, _motor.RollProgress,
                    move, facing, new Vector2(velocity.x, velocity.z));
                hitStop = _combat.Tick(deltaTime, comboInput);

                ComboState combo = _combat.Combo;
                if (combo.StartedThisTick)
                {
                    if (_motor.IsRolling)
                    {
                        _motor.CancelRoll();
                    }

                    if (combo.Kind == AttackKind.Aerial)
                    {
                        _motor.SetVerticalVelocity(combo.AerialLaunchSpeed);
                    }
                }

                attacking = combo.IsAttacking;
                attackVelocity = combo.HorizontalVelocity;
                gravityScale = combo.GravityScale;
                if (attacking)
                {
                    FaceExactly(combo.AttackDirection);
                }
            }

            var motorInput = new MotorInput(move, _pendingJump, _input.JumpHeld, grounded, _pendingDodge, facing,
                isLocked: attacking, lockedHorizontalVelocity: attackVelocity, gravityScale: gravityScale);
            _pendingJump = _pendingDodge = _pendingAttack = _pendingHeavy = false;

            Vector3 delta = _motor.Tick(motorInput, deltaTime);
            delta = ApplyLeash(delta);

            CollisionFlags collisions = _characterController.Move(delta);
            if ((collisions & CollisionFlags.Above) != 0)
            {
                _motor.OnCeilingHit();
            }

            if (_motor.IsRolling)
            {
                FaceExactly(_motor.RollDirection);
            }
            else if (!attacking)
            {
                FaceDirection(move);
            }

            UpdateVisual();
            _hitStopTimer = hitStop;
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

        void UpdateVisual()
        {
            if (_visual == null)
            {
                return;
            }

            // Placeholder: one forward tumble per roll, so the roll's timing is readable without animation.
            _visual.localRotation = Quaternion.Euler(360f * _motor.RollProgress, 0f, 0f);
        }

        void ApplyColor(Color color)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            foreach (Renderer meshRenderer in GetComponentsInChildren<Renderer>())
            {
                meshRenderer.SetPropertyBlock(block);
            }
        }
    }
}
