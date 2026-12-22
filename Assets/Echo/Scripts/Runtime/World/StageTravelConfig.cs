using UnityEngine;

namespace Echo.World
{
    /// <summary>The way between two stages: timings and the picture shown while the next one loads.</summary>
    [CreateAssetMenu(menuName = "Echo/Stage Travel Config")]
    public sealed class StageTravelConfig : ScriptableObject
    {
        [Tooltip("Seconds the whole party stands at the way out before it leaves.")]
        [Min(0f)] public float GatherTime = 0.4f;

        [Tooltip("Fade out of the old stage (s).")]
        [Min(0f)] public float FadeTime = 0.35f;

        [Tooltip("How long the picture stays unless skipped (s). Loading can hold it longer.")]
        [Min(0f)] public float CardTime = 2.6f;

        [Tooltip("The picture fades to the new stage in this time (s), while the party runs in.")]
        [Min(0f)] public float RevealTime = 0.45f;

        [Tooltip("The party runs in on its own for this long (s), then control returns.")]
        [Range(0f, 0.8f)] public float RunInTime = 0.6f;

        [Header("Picture")]
        [Tooltip("The road from above. Without it the card is plain dark.")]
        public Texture2D Picture;

        public string Title = "The First War Front";

        [Tooltip("Silhouette frames of a run, one loop. Without them the picture stays still.")]
        public Texture2D[] Runner = new Texture2D[0];

        [Min(1f)] public float RunnerFrameRate = 16f;

        [Tooltip("Where the runners go, in the picture (0-1 from the bottom left), and how tall they are there (share of the picture's height).")]
        public Vector3[] Path = new Vector3[0];

        /// <summary>Position and size at <paramref name="t"/> (0-1) of the way along the path, by distance.</summary>
        public Vector3 At(float t)
        {
            if (Path.Length == 0)
            {
                return Vector3.zero;
            }

            float whole = 0f;
            for (int i = 1; i < Path.Length; i++)
            {
                whole += Vector2.Distance(Path[i - 1], Path[i]);
            }

            float left = Mathf.Clamp01(t) * whole;
            for (int i = 1; i < Path.Length; i++)
            {
                float step = Vector2.Distance(Path[i - 1], Path[i]);
                if (left <= step && step > 0f)
                {
                    return Vector3.Lerp(Path[i - 1], Path[i], left / step);
                }

                left -= step;
            }

            return Path[Path.Length - 1];
        }
    }
}
