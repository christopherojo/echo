using UnityEngine;

namespace Echo.Combat
{
    /// <summary>One frame of input and character state for <see cref="ComboState"/>.</summary>
    public readonly struct ComboInput
    {
        public readonly bool LightPressed;
        public readonly bool HeavyPressed;

        /// <summary>The heavy button is down this tick (charges the heavy attack).</summary>
        public readonly bool HeavyHeld;
        public readonly bool IsGrounded;
        public readonly bool IsRolling;

        /// <summary>0 at the start of a roll to 1 at its end.</summary>
        public readonly float RollProgress;

        /// <summary>World-space (x, z) stick direction, used to aim a swing as it starts.</summary>
        public readonly Vector2 Move;

        /// <summary>World-space (x, z) facing, used when the stick is near neutral.</summary>
        public readonly Vector2 Facing;

        /// <summary>World-space (x, z) velocity, part of which an aerial attack carries.</summary>
        public readonly Vector2 HorizontalVelocity;

        public ComboInput(bool lightPressed, bool heavyPressed, bool isGrounded, bool isRolling, float rollProgress,
            Vector2 move, Vector2 facing, Vector2 horizontalVelocity = default, bool heavyHeld = false)
        {
            LightPressed = lightPressed;
            HeavyPressed = heavyPressed;
            IsGrounded = isGrounded;
            IsRolling = isRolling;
            RollProgress = rollProgress;
            Move = move;
            Facing = facing;
            HorizontalVelocity = horizontalVelocity;
            HeavyHeld = heavyHeld;
        }
    }
}
