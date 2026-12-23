using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Keeps the haze behind the action. The shared camera backs away as players spread out, so a fixed fog distance would
    /// wash them out: here the fog starts at the ground the camera is looking at and thickens beyond it.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public sealed class CameraHaze : MonoBehaviour
    {
        [Tooltip("The haze starts this far past the ground in the middle of the view (m).")]
        [SerializeField] float _start = 3f;

        [Tooltip("Everything is haze this much further on (m).")]
        [SerializeField] float _depth = 46f;

        /// <summary>The haze reaches this much further than usual (m): a view across the bay.</summary>
        public float Further { get; set; }

        void LateUpdate()
        {
            // The ground in the middle of the view, taking the road as height 0. Looking level or up, keep the last one.
            float down = -transform.forward.y;
            if (down > 0.1f && transform.position.y > 0f)
            {
                float ground = transform.position.y / down;
                RenderSettings.fogStartDistance = ground + _start;
                RenderSettings.fogEndDistance = ground + _start + _depth + Further;
            }
        }
    }
}
