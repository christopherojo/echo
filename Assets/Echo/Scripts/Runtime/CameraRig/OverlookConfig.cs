using UnityEngine;

namespace Echo.CameraRig
{
    /// <summary>How the shared camera looks up at a place with a view.</summary>
    [CreateAssetMenu(menuName = "Echo/Overlook Config", fileName = "Overlook")]
    public sealed class OverlookConfig : ScriptableObject
    {
        [Tooltip("How far the camera looks down at the overlook (degrees); elsewhere it keeps its own angle.")]
        [Range(0f, 60f)] public float Pitch = 11.5f;

        [Tooltip("The camera's distance there (m).")]
        [Min(5f)] public float Distance = 22f;

        [Tooltip("How far below the middle of the picture the players stand (0 the middle, 1 the edge).")]
        [Range(0f, 0.8f)] public float Below = 0.46f;

        [Tooltip("The haze reaches this much further (m), so that what the view is for can be seen.")]
        [Min(0f)] public float ClearAir = 60f;

        [Tooltip("The whole view while everybody is within the first distance of the spot; none beyond the second (m).")]
        [Min(0f)] public float Inner = 3.5f;
        [Min(0f)] public float Outer = 9f;

        [Tooltip("The camera follows with this delay (s).")]
        [Min(0.01f)] public float Smoothing = 0.55f;
    }
}
