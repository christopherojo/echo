using UnityEngine;

namespace Echo.Greenwood
{
    /// <summary>What moves in Greenwood behind the lodges: wood that only the woodcutter fells, and the rafts on the log pond.</summary>
    [CreateAssetMenu(menuName = "Echo/Greenwood Config", fileName = "Greenwood")]
    public sealed class GreenwoodConfig : ScriptableObject
    {
        [Header("Wood that only the woodcutter's axe goes through")]
        [Tooltip("Strokes the gate's banded bar takes. With two players half of them have to go into either side of it.")]
        [Min(1)] public int BarStrokes = 2;

        [Tooltip("Strokes the ringed cedar takes, with two players (again half of them on either side) and alone.")]
        [Min(1)] public int TreeStrokes = 4;
        [Min(1)] public int TreeStrokesAlone = 3;

        [Tooltip("The axe also bites this far beyond the reach that hurts people (m).")]
        [Min(0f)] public float Bite = 0.8f;

        [Tooltip("The gate's leaves swing open for so long, and the cedar falls for so long (s).")]
        [Min(0.05f)] public float SwingTime = 1.5f;
        [Min(0.05f)] public float FallTime = 1.7f;

        [Header("The log pond")]
        [Tooltip("How fast the rafts drift down the river (m/s).")]
        [Min(0.1f)] public float DriftSpeed = 2.6f;

        [Tooltip("A raft goes down this far under one who stands on it (m) ...")]
        [Min(0f)] public float RaftDip = 0.1f;

        [Tooltip("... and under two all the way: so far (m), in so long (s). Free again it comes up this fast (m/s).")]
        [Min(0f)] public float RaftSink = 1.3f;
        [Min(0.05f)] public float RaftSinkTime = 2.2f;
        [Min(0.05f)] public float RaftRise = 0.6f;

        [Tooltip("Deeper than this the river takes whoever is in it (m).")]
        [Min(0f)] public float WadeDepth = 0.5f;

        [Tooltip("Ground counts as firm with this much of it on all sides (m).")]
        [Min(0f)] public float FirmReach = 0.5f;
    }
}
