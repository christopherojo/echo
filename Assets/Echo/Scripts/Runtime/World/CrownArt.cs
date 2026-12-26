using System;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The crown as nine broken pieces, each boss's a different part of it: to stand in the world, and as pictures that make the
    /// whole crown when laid over each other. Made by <c>Art/Blender/Claude/Crown/build.py</c>, filled in by CrownBuilder.
    /// </summary>
    public sealed class CrownArt : ScriptableObject
    {
        public const int Pieces = 9;

        [Header("In the world, piece 1 first")]
        public Mesh[] Models = Array.Empty<Mesh>();
        [Tooltip("Its metal, and its stones.")]
        public Material[] Metal = Array.Empty<Material>();
        [Tooltip("Light without a body: how much of it is there is in the mesh's own colour.")]
        public Material Veil;

        [Header("As pictures, all in the same frame")]
        public Sprite[] Pictures = Array.Empty<Sprite>();
        [Tooltip("The outline of each empty place.")]
        public Sprite[] Lines = Array.Empty<Sprite>();
        [Tooltip("The middle of each piece as a share of the frame, y upward.")]
        public Vector2[] Places = Array.Empty<Vector2>();

        [Header("How it comes after a fight")]
        [Tooltip("How large it stands there, times the model (about 1 m high).")]
        [Min(0.1f)] public float Size = 1.35f;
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

        public static T Of<T>(T[] all, int piece) where T : class => piece >= 1 && piece <= all.Length ? all[piece - 1] : null;

        /// <summary>Where a piece belongs, from the middle of the frame, as a share of it.</summary>
        public Vector2 PlaceOf(int piece) => piece >= 1 && piece <= Places.Length ? Places[piece - 1] - new Vector2(0.5f, 0.5f) : Vector2.zero;
    }
}
