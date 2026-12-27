using UnityEngine;

namespace Echo.World
{
    /// <summary>The way between two stages: timings and the picture shown while the next one loads.</summary>
    [CreateAssetMenu(menuName = "Echo/Stage Travel Config")]
    public sealed class StageTravelConfig : ScriptableObject
    {
        [Tooltip("Seconds the whole party stands at the way out before it leaves.")]
        [Min(0f)] public float GatherTime = 0.4f;

        [Tooltip("Whoever the others wait for is led to the way out after this long (s).")]
        [Min(0f)] public float LeadAfter = 4f;

        [Tooltip("The arrow that leads them comes and goes in this time (s).")]
        [Min(0f)] public float ArrowFade = 0.8f;

        [Tooltip("It goes while they walk the right way this fast (m/s), and comes back once they haven't for so long (s).")]
        [Min(0f)] public float ArrowPace = 1.5f;
        [Min(0f)] public float ArrowAgain = 3f;

        [Tooltip("Fade out of the old stage (s).")]
        [Min(0f)] public float FadeTime = 0.35f;

        [Tooltip("The party runs on the picture's road for so long (s), easing to a stop.")]
        [Min(0.1f)] public float CardTime = 2.6f;

        [Tooltip("What each of them did comes over the picture after so long (s), while they still run.")]
        [Min(0f)] public float CompareAfter = 1.1f;

        [Tooltip("After the last one is ready, so long until it goes on (s): long enough to see, and to take it back.")]
        [Min(0f)] public float ReadyBeat = 0.45f;

        [Tooltip("The picture fades to the new stage in this time (s), while the party runs in.")]
        [Min(0f)] public float RevealTime = 0.45f;

        [Tooltip("The party runs in on its own for this long (s), then control returns.")]
        [Range(0f, 0.8f)] public float RunInTime = 0.6f;

        [Header("Picture")]
        [Tooltip("The road from above. Without it the card is plain dark.")]
        public Texture2D Picture;

        [Tooltip("Frames of the guard running, one loop. Without them the picture stays still.")]
        public Texture2D[] Runner = new Texture2D[0];

        [Min(1f)] public float RunnerFrameRate = 16f;

        [Tooltip("Frames of the guard standing, one loop. Without them the runner just stops.")]
        public Texture2D[] Standing = new Texture2D[0];

        [Min(1f)] public float StandingFrameRate = 6f;

        [Tooltip("They never run further than this, however long the road is (shares of the picture): further is faster, and they are not in a hurry.")]
        [Min(0f)] public float RunDistance = 0.325f;

        [Tooltip("From one runner to the next, along the road.")]
        [Min(0f)] public float RunnerGap = 0.034f;

        [Tooltip("Where the runners go, in the picture (0-1 from the bottom left), and how tall they are there (share of the picture's height).")]
        public Vector3[] Path = new Vector3[0];

        /// <summary>Where runner <paramref name="place"/> of <paramref name="count"/> is after so many seconds: a short run that eases to a stop.</summary>
        public Vector3 RunAt(float seconds, int place, int count)
        {
            float whole = 0f;
            for (int i = 1; i < Path.Length; i++)
            {
                whole += Vector2.Distance(Path[i - 1], Path[i]);
            }

            if (whole <= 0f)
            {
                return At(0f);
            }

            float party = RunnerGap * (count - 1);
            float eased = Mathf.Sin(Mathf.Clamp01(seconds / CardTime) * Mathf.PI * 0.5f);
            float gone = Mathf.Max(0f, Mathf.Min(whole, RunDistance) - party) * eased;
            return At((RunnerGap * (count - 1 - place) + gone) / whole);
        }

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
