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

        public MotorInput(Vector2 move, bool jumpPressed, bool jumpHeld, bool isGrounded)
        {
            Move = move;
            JumpPressed = jumpPressed;
            JumpHeld = jumpHeld;
            IsGrounded = isGrounded;
        }
    }
}
