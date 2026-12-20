using UnityEngine;

namespace Echo.Level
{
    /// <summary>Level-wide tuning shared by every level.</summary>
    [CreateAssetMenu(menuName = "Echo/Level Config", fileName = "Level")]
    public sealed class LevelConfig : ScriptableObject
    {
        [Tooltip("A living player within this distance of a checkpoint activates it (m).")]
        [Min(0.1f)] public float CheckpointRadius = 2.5f;

        [Tooltip("Players must also be within this height of the checkpoint (m).")]
        [Min(0.1f)] public float CheckpointHeight = 2f;
    }
}
