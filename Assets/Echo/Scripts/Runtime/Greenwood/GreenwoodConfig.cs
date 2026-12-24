using UnityEngine;

namespace Echo.Greenwood
{
    /// <summary>What moves in Greenwood behind the lodges: wood that only the woodcutter fells, and the rafts on the log pond.</summary>
    [CreateAssetMenu(menuName = "Echo/Greenwood Config", fileName = "Greenwood")]
    public sealed class GreenwoodConfig : ScriptableObject
    {
        [Header("Wood that only the woodcutter's axe goes through")]
        [Tooltip("Strokes the gate's banded bar takes.")]
        [Min(1)] public int BarStrokes = 2;

        [Tooltip("Strokes the ringed cedar takes, with two players and alone.")]
        [Min(1)] public int TreeStrokes = 5;
        [Min(1)] public int TreeStrokesAlone = 3;

        [Tooltip("The axe also bites this far beyond the reach that hurts people (m).")]
        [Min(0f)] public float Bite = 0.8f;

        [Tooltip("The gate's leaves swing open for so long, and the cedar falls for so long (s).")]
        [Min(0.05f)] public float SwingTime = 1.5f;
        [Min(0.05f)] public float FallTime = 1.7f;

        [Header("The log pond")]
        [Tooltip("How fast the rafts drift down the river (m/s).")]
        [Min(0.1f)] public float DriftSpeed = 2.6f;

        [Tooltip("How quickly the drift picks up and dies down (m/s per second).")]
        [Min(0.1f)] public float DriftChange = 2.4f;

        [Tooltip("Somebody this near a lever holds it (m).")]
        [Min(0.1f)] public float LeverReach = 1.7f;

        [Tooltip("The boom stays shut so long after the lever is let go: with two, and alone (s).")]
        [Min(0f)] public float BoomHold = 1f;
        [Min(0f)] public float BoomHoldAlone = 7f;

        [Tooltip("The boom's halves take so long to swing (s).")]
        [Min(0.05f)] public float BoomTime = 0.9f;

        [Tooltip("A raft goes down this far under whoever stands on it (m).")]
        [Min(0f)] public float RaftDip = 0.1f;

        [Tooltip("Deeper than this the river takes whoever is in it (m), and that costs them so much; alone, this share of it.")]
        [Min(0f)] public float WadeDepth = 0.5f;
        [Min(0f)] public float WaterDamage = 14f;
        [Range(0f, 1f)] public float AloneDamage = 0.6f;

        [Tooltip("Ground counts as firm with this much of it on all sides (m).")]
        [Min(0f)] public float FirmReach = 0.5f;
    }
}
