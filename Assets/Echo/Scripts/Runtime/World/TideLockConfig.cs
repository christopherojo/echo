using UnityEngine;

namespace Echo.World
{
    /// <summary>Tuning for the twin bells (docs/production/tasks/005-lock.md).</summary>
    [CreateAssetMenu(menuName = "Echo/Tide Lock Config", fileName = "TideLock")]
    public sealed class TideLockConfig : ScriptableObject
    {
        [Tooltip("How long a struck bell sounds (s). Both must sound at once, so two strikes may be this far apart. Must stay "
            + "shorter than one player needs to strike both without an echo: measured at 0.59 s with bells 9 m apart (a cut broken off by a roll, then a lunge).")]
        [Min(0.1f)] public float RingTime = 0.5f;

        [Tooltip("The same while two play (s): two echoes and two blades have to fall within it. Shorter than one echo needs "
            + "to strike both bells, as above, so that each player has to bring one.")]
        [Min(0.1f)] public float RingTimeTogether = 0.55f;

        [Tooltip("The same while three or four play (s): each has a bell of their own then, which nobody else can strike for them, "
            + "so it may be longer. Every one of them has to bring a blade and an echo within it.")]
        [Min(0.1f)] public float RingTimeMany = 0.8f;

        [Tooltip("How long the gate takes to sink out of the way (s).")]
        [Min(0.1f)] public float GateTime = 1.4f;

        [Tooltip("How far the gate sinks (m).")]
        [Min(0f)] public float GateDrop = 3.6f;

        [Tooltip("The gate stops blocking once it has sunk this far (0 to 1).")]
        [Range(0f, 1f)] public float GateClearAt = 0.85f;

        [Header("The gate answers the bells")]
        [Tooltip("How far it shakes to either side when all but one sound (m). One bell alone shakes it less.")]
        [Min(0f)] public float ShakeWidth = 0.11f;

        [Tooltip("How far it gives when all but one sound (m).")]
        [Min(0f)] public float ShakeDrop = 0.4f;

        [Tooltip("How long the hardest shake takes to die away (s).")]
        [Min(0.05f)] public float ShakeTime = 0.9f;

        [Header("Light")]
        [Tooltip("Glow on the dial of a bell a blade has struck. Above 1 it blooms.")]
        [ColorUsage(false, true)] public Color Light = new Color(1.9f, 1.2f, 0.4f);

        [Tooltip("Glow on the dial of a bell an echo has struck, while two play.")]
        [ColorUsage(false, true)] public Color EchoLight = new Color(1.1f, 0.6f, 2.3f);

        [Header("The bells that only three and four need")]
        [Tooltip("They come up out of the floor in this time (s).")]
        [Min(0.05f)] public float BellRise = 0.9f;

        [Tooltip("A stand that has come up blocks nobody as long as somebody is this near its middle (m).")]
        [Min(0f)] public float BellRoom = 1.4f;

        [Header("Spring")]
        [Tooltip("A player this close to the spring with no echo charge gets one (m).")]
        [Min(0f)] public float SpringRadius = 1.5f;

        [Tooltip("Its light takes so long to reach them; then they have the charge (s).")]
        [Min(0.05f)] public float SpringFlowTime = 0.5f;

        [Tooltip("The crystal grows in this time once somebody has no echo left; then it can give (s).")]
        [Min(0.1f)] public float SpringFillTime = 2.2f;

        [Tooltip("Whoever needs an echo and is this near (m) without one for so long (s) is called by drops of light.")]
        [Min(0f)] public float SpringCallRange = 16f;
        [Min(0f)] public float SpringCallAfter = 3f;
    }
}
