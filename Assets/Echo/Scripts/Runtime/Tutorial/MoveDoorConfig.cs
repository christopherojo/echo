using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>What the four doors that open to a combined move have in common. How their pieces move comes with the models.</summary>
    [CreateAssetMenu(menuName = "Echo/Move Door")]
    public sealed class MoveDoorConfig : ScriptableObject
    {
        [Tooltip("How long after the right blow one can walk through (s).")]
        [Range(0f, 2f)] public float ClearAfter = 0.45f;

        [Tooltip("How long a wrong blow has it swinging (s).")]
        [Range(0.1f, 2f)] public float NudgeTime = 0.75f;

        [Tooltip("How often it swings there and back in that time.")]
        [Range(0.5f, 6f)] public float NudgeSwings = 2.5f;

        [Tooltip("Whoever is this near (m) while it is shut sees the picture of the move.")]
        [Range(2f, 20f)] public float SignReach = 7.5f;

        [Range(0f, 1f)] public float OpenShake = 0.4f;
    }
}
