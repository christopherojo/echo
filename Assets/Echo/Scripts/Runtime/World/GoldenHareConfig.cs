using UnityEngine;

namespace Echo.World
{
    /// <summary>Tuning values for tiny golden hares (D63). Distances in metres, times in seconds.</summary>
    [CreateAssetMenu(menuName = "Echo/Golden Hare Config", fileName = "GoldenHare")]
    public sealed class GoldenHareConfig : ScriptableObject
    {
        [Header("Detection")]
        [Tooltip("Distance at which a player spooks the hare and makes it flee (m).")]
        [Min(0.5f)] public float SightRadius = 7.5f;

        [Tooltip("Distance beyond which all players must be before a fleeing hare settles back to alert idle (m).")]
        [Min(1f)] public float CalmRadius = 11.5f;

        [Header("Movement & Cornering")]
        [Tooltip("Top fleeing speed on the ground (m/s). Slightly slower than player run/roll so one player can chase it down and two can corner it.")]
        [Min(0.5f)] public float FleeSpeed = 5.4f;

        [Tooltip("Speed multiplier when turning sharply, pinned between two players, or curving along its roam boundary.")]
        [Range(0.2f, 1f)] public float CornerSpeedFactor = 0.72f;

        [Tooltip("Horizontal distance within which a player catches the hare by running into it (m).")]
        [Min(0.3f)] public float CatchRadius = 1.15f;

        [Tooltip("Maximum distance the hare roams from its home spot so it stays in bounds and can be cut off (m).")]
        [Min(1f)] public float RoamRadius = 6.5f;

        [Tooltip("How fast the hare turns toward its flee direction (degrees/s).")]
        [Min(60f)] public float TurnSpeed = 540f;

        [Header("Visual & Celebration")]
        [Tooltip("Peak height of each hop while fleeing (m).")]
        [Min(0f)] public float HopHeight = 0.42f;

        [Tooltip("Hop oscillation rate while fleeing (rad/s).")]
        [Min(0.5f)] public float HopFrequency = 6.5f;

        [Tooltip("Uniform scale applied to the Mill Hare stand-in model.")]
        [Min(0.05f)] public float Scale = 0.28f;

        [Tooltip("Number of golden sparkle chips burst when caught.")]
        [Min(1)] public int CatchBurstCount = 16;

        [Tooltip("Outward speed of the catch sparkle burst (m/s).")]
        [Min(0.5f)] public float CatchBurstSpeed = 5.5f;

        [Tooltip("Chip size of the catch sparkle burst (m).")]
        [Min(0.02f)] public float CatchBurstSize = 0.16f;
    }
}
