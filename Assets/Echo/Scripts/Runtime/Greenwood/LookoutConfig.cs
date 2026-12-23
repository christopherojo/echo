using UnityEngine;

namespace Echo.Greenwood
{
    /// <summary>How the picture opens at a lookout (<see cref="LookoutFraming"/>).</summary>
    [CreateAssetMenu(menuName = "Echo/Lookout Config", fileName = "Lookout")]
    public sealed class LookoutConfig : ScriptableObject
    {
        [Tooltip("The picture opens while every living player is this near (m).")]
        [Min(0f)] public float Radius = 5.5f;

        [Tooltip("How far the camera stands off there (m).")]
        [Min(1f)] public float Distance = 26f;

        [Tooltip("How far below the middle of the picture the players stand there (1 is the edge).")]
        [Range(0f, 0.8f)] public float Lower = 0.42f;

        [Tooltip("How long it takes to open or close (s).")]
        [Min(0.01f)] public float Time = 1.6f;
    }
}
