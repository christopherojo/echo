using UnityEngine;

namespace Echo.World
{
    /// <summary>Tuning for the twin bells (docs/production/tasks/005-lock.md, test version).</summary>
    [CreateAssetMenu(menuName = "Echo/Tide Lock Config", fileName = "TideLock")]
    public sealed class TideLockConfig : ScriptableObject
    {
        [Tooltip("How long a struck bell sounds (s). Both must sound at once, so two strikes may be this far apart. Must stay "
            + "shorter than one player needs to strike both without an echo: measured at 0.59 s with bells 9 m apart (a cut broken off by a roll, then a lunge).")]
        [Min(0.1f)] public float RingTime = 0.5f;

        [Tooltip("How long the gate takes to sink out of the way (s).")]
        [Min(0.1f)] public float GateTime = 1.4f;

        [Tooltip("How far the gate sinks (m).")]
        [Min(0f)] public float GateDrop = 3.6f;

        [Tooltip("The gate stops blocking once it has sunk this far (0 to 1).")]
        [Range(0f, 1f)] public float GateClearAt = 0.85f;

        [Tooltip("Misses before the hint about the echo.")]
        [Min(1)] public int HintAfterMisses = 2;

        [Tooltip("What to do is only said while somebody is this close to the gate (m).")]
        [Min(0f)] public float HintRange = 15f;

        [Tooltip("Glow on a sounding bell's dial. Above 1 it blooms.")]
        [ColorUsage(false, true)] public Color Light = new Color(1.9f, 1.2f, 0.4f);

        [Header("Spring")]
        [Tooltip("A player this close to the spring with no echo charge gets one (m).")]
        [Min(0f)] public float SpringRadius = 1.5f;
    }
}
