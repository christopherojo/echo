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

        [Tooltip("Height of the lowest ground people walk on (m). Below it the haze would close in on them.")]
        [SerializeField] float _ground;

        /// <summary>The haze reaches this much further than usual (m): a view across the bay.</summary>
        public float Further { get; set; }

        /// <summary>The air of a place indoors: the height of its floor, and how far past it the haze starts and hides all (m).</summary>
        public (float Level, float Start, float Depth)? Indoors { get; set; }

        /// <summary>A storm that closes in: the height of the ground it blows over, how far one still sees past it (m), and how strong it is (0 to 1).</summary>
        public (float Level, float Sight, float Strength) Storm { get; set; }

        void LateUpdate()
        {
            // The ground in the middle of the view, at the road's lowest height. Looking level or up, keep the last one.
            float down = -transform.forward.y;
            if (Indoors is { } air)
            {
                if (down > 0.1f)
                {
                    RenderSettings.fogStartDistance = (transform.position.y - air.Level) / down + air.Start;
                    RenderSettings.fogEndDistance = RenderSettings.fogStartDistance + air.Depth;
                }

                return;
            }

            if (down > 0.1f && transform.position.y > _ground)
            {
                float ground = (transform.position.y - _ground) / down;
                float near = ground + _start, far = near + _depth + Further;
                if (Storm.Strength > 0f)
                {
                    float over = (transform.position.y - Storm.Level) / down;
                    near = Mathf.Lerp(near, over - 1f, Storm.Strength);
                    far = Mathf.Lerp(far, over + Storm.Sight, Storm.Strength);
                }

                RenderSettings.fogStartDistance = near;
                RenderSettings.fogEndDistance = far;
            }
        }
    }
}
