using UnityEngine;

namespace Echo.Player
{
    /// <summary>Tuning values for player running and jumping. Distances in metres, times in seconds.</summary>
    [CreateAssetMenu(menuName = "Echo/Movement Config", fileName = "MovementConfig")]
    public sealed class MovementConfig : ScriptableObject
    {
        [Header("Running")]
        [Tooltip("Top horizontal speed (m/s).")]
        [Min(0f)] public float MaxRunSpeed = 7f;

        [Tooltip("How fast the player reaches top speed on the ground (m/s²).")]
        [Min(0f)] public float GroundAcceleration = 60f;

        [Tooltip("How fast the player stops on the ground when input is released (m/s²).")]
        [Min(0f)] public float GroundDeceleration = 80f;

        [Tooltip("Horizontal steering while airborne (m/s²). Lower = more committed jumps.")]
        [Min(0f)] public float AirAcceleration = 30f;

        [Tooltip("How fast the character turns to face its movement direction (degrees/s).")]
        [Min(0f)] public float TurnSpeed = 1080f;

        [Header("Jumping")]
        [Tooltip("Apex height of a full (held) jump (m).")]
        [Min(0f)] public float JumpHeight = 1.6f;

        [Tooltip("Gravity while rising with the jump button held (m/s²).")]
        [Min(0.01f)] public float Gravity = 35f;

        [Tooltip("Gravity multiplier while falling. Above 1 makes jumps land snappier.")]
        [Min(1f)] public float FallGravityMultiplier = 1.6f;

        [Tooltip("Gravity multiplier while rising after the jump button is released. Gives short hops on taps.")]
        [Min(1f)] public float JumpCutGravityMultiplier = 2.5f;

        [Tooltip("Terminal fall speed (m/s).")]
        [Min(0f)] public float MaxFallSpeed = 25f;

        [Tooltip("Grace period after walking off a ledge during which a jump still works (s).")]
        [Min(0f)] public float CoyoteTime = 0.1f;

        [Tooltip("How early a jump press is remembered before landing (s).")]
        [Min(0f)] public float JumpBufferTime = 0.12f;

        [Tooltip("Small downward speed applied while grounded so slopes and steps keep contact (m/s).")]
        [Min(0f)] public float GroundStickSpeed = 2f;
    }
}
