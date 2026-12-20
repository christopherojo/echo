using UnityEngine;

namespace Echo.Player
{
    /// <summary>One frame of input for <see cref="CharacterMotor"/>.</summary>
    public readonly struct MotorInput
    {
        /// <summary>Desired horizontal direction in world space (x, z). Magnitude is clamped to 1.</summary>
        public readonly Vector2 Move;
        public readonly bool JumpPressed;
        public readonly bool JumpHeld;
        public readonly bool IsGrounded;
        public readonly bool DodgePressed;

        /// <summary>Direction the character currently faces in world space (x, z); used when rolling without input.</summary>
        public readonly Vector2 Facing;

        /// <summary>
        /// When set (e.g. during an attack), horizontal velocity is exactly <see cref="LockedHorizontalVelocity"/> and no
        /// jump or roll may start. Buffered presses still count down and can fire once the lock ends.
        /// </summary>
        public readonly bool IsLocked;

        /// <summary>World-space (x, z) velocity to use while <see cref="IsLocked"/> (m/s).</summary>
        public readonly Vector2 LockedHorizontalVelocity;

        /// <summary>Gravity multiplier this tick (e.g. an aerial attack hangs in the air). Not applied while grounded.</summary>
        public readonly float GravityScale;

        public MotorInput(Vector2 move, bool jumpPressed, bool jumpHeld, bool isGrounded,
            bool dodgePressed = false, Vector2 facing = default, bool isLocked = false, Vector2 lockedHorizontalVelocity = default,
            float gravityScale = 1f)
        {
            Move = move;
            JumpPressed = jumpPressed;
            JumpHeld = jumpHeld;
            IsGrounded = isGrounded;
            DodgePressed = dodgePressed;
            Facing = facing;
            IsLocked = isLocked;
            LockedHorizontalVelocity = lockedHorizontalVelocity;
            GravityScale = gravityScale;
        }
    }
}
