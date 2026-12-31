using System;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The crown as nine broken pieces, and the three clasps that hold it together where it broke, each boss's a different part of
    /// it: to stand in the world, and as pictures that make the whole crown when laid over each other, the clasps last. Made by
    /// <c>Art/Blender/Claude/Crown/build.py</c>, filled in by CrownAndCloakBuilder.
    /// </summary>
    public sealed class CrownArt : ScriptableObject
    {
        /// <summary>The pieces of the band, 1 to 9.</summary>
        public const int Pieces = 9;

        /// <summary>And with the clasps of the three guards on the way, 10 to 12: a drum, a cable hook, an oar.</summary>
        public const int Parts = 12;

        /// <summary>Every part in the order in which the journey comes to it.</summary>
        static readonly int[] Journey = { 1, 2, 3, 4, 10, 5, 6, 11, 7, 12, 8, 9 };

        [Header("In the world: pieces 1 to 9, then the clasps")]
        public Mesh[] Models = Array.Empty<Mesh>();
        [Tooltip("Its metal, and its stones.")]
        public Material[] Metal = Array.Empty<Material>();
        [Tooltip("Light without a body: how much of it is there is in the mesh's own colour.")]
        public Material Veil;

        [Header("As pictures, all in the same frame")]
        public Sprite[] Pictures = Array.Empty<Sprite>();
        [Tooltip("The outline of each empty place.")]
        public Sprite[] Lines = Array.Empty<Sprite>();
        [Tooltip("The middle of each part as a share of the frame, y upward.")]
        public Vector2[] Places = Array.Empty<Vector2>();

        [Header("How it comes after a fight")]
        [Tooltip("How large it stands there, times the model (about 1 m high).")]
        [Min(0.1f)] public float Size = 1.35f;

        [Tooltip("The same for a clasp, which is a smaller thing: it hangs there as large as a piece does.")]
        [Min(0.1f)] public float ClaspSize = 1.9f;
        [Tooltip("The middle of it above the ground (m).")]
        [Min(0f)] public float Height = 1.75f;
        [Tooltip("How far beyond that it rises first (m).")]
        [Min(0f)] public float Leap = 1.5f;
        [Tooltip("From the body it comes out of, towards the players (m).")]
        [Min(0f)] public float Aside = 2.8f;
        [Tooltip("How strongly the camera looks at it while it rises; a player counts 1.")]
        [Min(0f)] public float Look = 2f;

        static CrownArt _loaded;

        /// <summary>Never null: without the asset there is only its light.</summary>
        public static CrownArt Load()
        {
            if (_loaded == null)
            {
                _loaded = Resources.Load<CrownArt>("CrownArt");
                if (_loaded == null)
                {
                    _loaded = CreateInstance<CrownArt>();
                }
            }

            return _loaded;
        }

        /// <summary>It lies over the break between two pieces instead of filling a place in the band.</summary>
        public static bool IsClasp(int part) => part > Pieces;

        /// <summary>Which part the journey comes to at this step, 0 to 11.</summary>
        public static int At(int step) => Journey[step];

        /// <summary>At which step of the journey a part is won, 0 to 11.</summary>
        public static int StepOf(int part) => Array.IndexOf(Journey, part);

        public static T Of<T>(T[] all, int piece) where T : class => piece >= 1 && piece <= all.Length ? all[piece - 1] : null;

        /// <summary>Where a part belongs, from the middle of the frame, as a share of it.</summary>
        public Vector2 PlaceOf(int piece) => piece >= 1 && piece <= Places.Length ? Places[piece - 1] - new Vector2(0.5f, 0.5f) : Vector2.zero;
    }
}
