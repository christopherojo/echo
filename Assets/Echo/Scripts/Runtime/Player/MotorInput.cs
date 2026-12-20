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

        public MotorInput(Vector2 move, bool jumpPressed, bool jumpHeld, bool isGrounded,
            bool dodgePressed = false, Vector2 facing = default)
        {
            Move = move;
            JumpPressed = jumpPressed;
            JumpHeld = jumpHeld;
            IsGrounded = isGrounded;
            DodgePressed = dodgePressed;
            Facing = facing;
        }
    }
}
