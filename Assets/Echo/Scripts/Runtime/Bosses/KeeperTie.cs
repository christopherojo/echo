using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The Lantern Keeper's chain between two of them, or between one of them and their own echo.</summary>
    public sealed class KeeperTie
    {
        public KeeperTie(int a, int b)
        {
            A = a;
            B = b;
        }

        /// <summary>Who hangs on it: two of them, or one and nobody (-1).</summary>
        public int A { get; }
        public int B { get; }

        /// <summary>It is an echo at the other end.</summary>
        public bool ToEcho => B < 0;

        /// <summary>Between which places it runs, and how long it is now (m).</summary>
        public Vector2 From { get; internal set; }
        public Vector2 To { get; internal set; }
        public float Length { get; internal set; }

        /// <summary>How tight it is: 1 and it holds them.</summary>
        public float Tight => Mathf.Clamp01((To - From).magnitude / Mathf.Max(0.1f, Length));

        /// <summary>On which side of it he was a moment ago, and how far off (m); 0 if he wasn't beside it.</summary>
        internal float Beside { get; set; }
    }
}
