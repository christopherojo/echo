using System;
using UnityEngine;

namespace Echo.Player
{
    /// <summary>
    /// Engine-independent running, jumping and dodge rolling (plus a lock used by attacks). Produces a displacement per tick; the caller applies it
    /// (e.g. through a CharacterController) and reports back whether the character is grounded.
    /// </summary>
    public sealed class CharacterMotor
    {
        static readonly Vector2 DefaultFacing = Vector2.up;

        readonly MovementConfig _config;
        float _coyoteTimer;
        float _jumpBufferTimer;
        bool _jumpAscending;
        float _rollBufferTimer;
        float _rollElapsed;
        float _pushedFor;

        public CharacterMotor(MovementConfig config)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
        }

        public Vector3 Velocity { get; private set; }
        public bool IsRolling { get; private set; }

        /// <summary>Multiplier applied to horizontal walking/running speed (1 = normal).</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        /// <summary>World-space (x, z) direction of the current or most recent roll.</summary>
        public Vector2 RollDirection { get; private set; } = DefaultFacing;

        /// <summary>0 at the start of a roll to 1 at its end; 0 when not rolling.</summary>
        public float RollProgress => IsRolling ? Mathf.Clamp01(_rollElapsed / _config.RollDuration) : 0f;

        /// <summary>True while a recent dodge press is waiting for the player to become free to roll.</summary>
        public bool HasBufferedRoll => _rollBufferTimer > 0f;

        /// <summary>Remembers a dodge press so it can fire as soon as an attack or landing lets go.</summary>
        public void BufferRoll()
        {
            _rollBufferTimer = _config.RollBufferTime;
        }

        public Vector3 Tick(in MotorInput input, float deltaTime)
        {
            MovementConfig c = _config;
            Vector3 velocity = Velocity;

            _coyoteTimer = input.IsGrounded ? c.CoyoteTime : _coyoteTimer - deltaTime;
            _jumpBufferTimer = input.JumpPressed ? c.JumpBufferTime : _jumpBufferTimer - deltaTime;
            _rollBufferTimer = input.DodgePressed ? c.RollBufferTime : _rollBufferTimer - deltaTime;

            // Rolls start only from the ground; a buffered press fires on landing or when the previous roll ends.
            if (!IsRolling && !input.IsLocked && input.IsGrounded && _rollBufferTimer > 0f)
            {
                StartRoll(input);
            }

            bool rolledThisTick = IsRolling;
            var horizontal = new Vector2(velocity.x, velocity.z);
            if (IsRolling)
            {
                // Speed falls linearly from start to end speed; sampled at mid-tick so the distance matches the config.
                float t = Mathf.Clamp01((_rollElapsed + deltaTime * 0.5f) / c.RollDuration);
                horizontal = RollDirection * Mathf.Lerp(c.RollStartSpeed, c.RollEndSpeed, t);
                _rollElapsed += deltaTime;
                if (_rollElapsed >= c.RollDuration)
                {
                    IsRolling = false;
                }
            }
            else if (input.IsLocked)
            {
                horizontal = input.LockedHorizontalVelocity;
                _pushedFor = 0f;
            }
            else if (_pushedFor > 0f && !input.IsGrounded)
            {
                // Nothing slows them or turns them yet.
                _pushedFor -= deltaTime;
            }
            else
            {
                float speedScale = Mathf.Max(0.25f, SpeedMultiplier);
                Vector2 target = Vector2.ClampMagnitude(input.Move, 1f) * (c.MaxRunSpeed * speedScale);
                float rate = (input.IsGrounded
                    ? (target.sqrMagnitude > 0f ? c.GroundAcceleration : c.GroundDeceleration)
                    : c.AirAcceleration) * Mathf.Max(1f, speedScale);
                horizontal = Vector2.MoveTowards(horizontal, target, rate * deltaTime);
            }

            // Vertical: buffered jump with coyote time, variable height, faster falls. No jumping out of a roll.
            if (!rolledThisTick && !input.IsLocked && _jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                velocity.y = Mathf.Sqrt(2f * c.Gravity * c.JumpHeight);
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                _jumpAscending = true;
            }
            else if (input.IsGrounded && velocity.y <= 0f)
            {
                velocity.y = -c.GroundStickSpeed;
                _jumpAscending = false;
            }
            else
            {
                float gravity = c.Gravity * input.GravityScale;
                if (velocity.y < 0f)
                {
                    gravity *= c.FallGravityMultiplier;
                    _jumpAscending = false;
                }
                else if (_jumpAscending && !input.JumpHeld)
                {
                    gravity *= c.JumpCutGravityMultiplier;
                }

                velocity.y = Mathf.Max(velocity.y - gravity * deltaTime, -c.MaxFallSpeed);
            }

            velocity.x = horizontal.x;
            velocity.z = horizontal.y;
            Velocity = velocity;
            return velocity * deltaTime;
        }

        /// <summary>Call when the character's head hits something, so it starts falling immediately.</summary>
        public void OnCeilingHit()
        {
            if (Velocity.y > 0f)
            {
                Velocity = new Vector3(Velocity.x, 0f, Velocity.z);
            }
        }

        /// <summary>Something pushes them on in the air. Without a direction it only lifts them.</summary>
        /// <param name="along">World-space (x, z) speed (m/s).</param>
        /// <param name="time">For so long nothing slows them (s).</param>
        public void Push(Vector2 along, float up, float time)
        {
            bool aside = along.sqrMagnitude > 0.01f;
            Velocity = new Vector3(aside ? along.x : Velocity.x, Mathf.Max(Velocity.y, up), aside ? along.y : Velocity.z);
            _jumpAscending = false;
            _pushedFor = aside ? time : 0f;
        }

        /// <summary>A roll begins anew, this way.</summary>
        public void RollOn(Vector2 direction)
        {
            RollDirection = direction.sqrMagnitude > 1e-6f ? direction.normalized : RollDirection;
            IsRolling = true;
            _rollElapsed = 0f;
        }

        /// <summary>Ends a roll early (e.g. an attack out of it). Speed is then set by whatever drives the next tick.</summary>
        public void CancelRoll()
        {
            IsRolling = false;
            _rollElapsed = 0f;
        }

        /// <summary>Stops all movement and any roll (e.g. on respawn).</summary>
        public void Stop()
        {
            CancelRoll();
            Velocity = Vector3.zero;
            _pushedFor = 0f;
            _jumpAscending = false;
            _rollBufferTimer = 0f;
            _jumpBufferTimer = 0f;
        }

        /// <summary>Sets vertical speed directly (e.g. the small hop of an aerial attack). Cancels the jump's variable height.</summary>
        public void SetVerticalVelocity(float speed)
        {
            Velocity = new Vector3(Velocity.x, speed, Velocity.z);
            _jumpAscending = false;
        }

        void StartRoll(in MotorInput input)
        {
            Vector2 direction = input.Move.magnitude >= _config.RollInputDeadzone ? input.Move : input.Facing;
            RollDirection = direction.sqrMagnitude > 1e-6f ? direction.normalized : DefaultFacing;
            IsRolling = true;
            _rollElapsed = 0f;
            _rollBufferTimer = 0f;
            _jumpAscending = false;
        }
    }
}
