using System;
using UnityEngine;

namespace Echo.Player
{
    /// <summary>
    /// Engine-independent running and jumping. Produces a displacement per tick; the caller applies it
    /// (e.g. through a CharacterController) and reports back whether the character is grounded.
    /// </summary>
    public sealed class CharacterMotor
    {
        readonly MovementConfig _config;
        float _coyoteTimer;
        float _jumpBufferTimer;
        bool _jumpAscending;

        public CharacterMotor(MovementConfig config)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
        }

        public Vector3 Velocity { get; private set; }

        public Vector3 Tick(in MotorInput input, float deltaTime)
        {
            MovementConfig c = _config;
            Vector3 velocity = Velocity;

            _coyoteTimer = input.IsGrounded ? c.CoyoteTime : _coyoteTimer - deltaTime;
            _jumpBufferTimer = input.JumpPressed ? c.JumpBufferTime : _jumpBufferTimer - deltaTime;

            // Horizontal: accelerate toward the target velocity.
            var horizontal = new Vector2(velocity.x, velocity.z);
            Vector2 target = Vector2.ClampMagnitude(input.Move, 1f) * c.MaxRunSpeed;
            float rate = input.IsGrounded
                ? (target.sqrMagnitude > 0f ? c.GroundAcceleration : c.GroundDeceleration)
                : c.AirAcceleration;
            horizontal = Vector2.MoveTowards(horizontal, target, rate * deltaTime);

            // Vertical: buffered jump with coyote time, variable height, faster falls.
            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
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
                float gravity = c.Gravity;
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
    }
}
