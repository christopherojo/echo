using System;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Every stage's things to find: models and drawings (Art/Blender/Claude/ThingsToFind, put in by ThingsToFindBuilder), and how they
    /// hover, are handed over and picked up. Where they are is in <see cref="StageCollectiblesCatalog"/>.
    /// </summary>
    public sealed class ThingsToFindConfig : ScriptableObject
    {
        public StageFindLook[] Stages = Array.Empty<StageFindLook>();
        public GameObject Box;
        public GameObject Star;
        public Material Chips;

        [Header("Drawings for the pages")]
        public Sprite StarFull;
        public Sprite StarOpen;
        public Sprite LastBlow;

        [Tooltip("How many things somebody found, whatever they are in that stage.")]
        public Sprite Found;

        public Sprite Streak;

        [Tooltip("Lies round the head of whoever came out ahead on the whole journey.")]
        public Sprite Wreath;

        [Header("Lying about")]
        [Tooltip("Its middle, above the ground (m).")]
        [Min(0f)] public float Hover = 0.75f;

        [Tooltip("How far it rises and falls (m).")]
        [Min(0f)] public float Bob = 0.12f;

        [Tooltip("Rises per second.")]
        [Min(0f)] public float BobRate = 0.45f;

        [Tooltip("How fast it turns (degrees per second).")]
        public float Turn = 40f;

        [Tooltip("How far its glow reaches at dusk (m).")]
        [Min(0f)] public float GlowReach = 3.2f;

        [Header("Picking up")]
        [Tooltip("This close (m).")]
        [Min(0.1f)] public float Reach = 1.3f;

        [Tooltip("And no more than this above or below (m).")]
        [Min(0.1f)] public float ReachHeight = 2f;

        [Tooltip("How long the count stays beside it (s).")]
        [Min(0.1f)] public float CountTime = 1.7f;

        [Header("Out of a box, a hand, the ground")]
        [Tooltip("From box, hand or ground to where it hovers (s).")]
        [Min(0.05f)] public float HopTime = 0.6f;

        [Tooltip("How high it hops (m).")]
        [Min(0f)] public float HopHeight = 1.3f;

        [Tooltip("Held out this high (m).")]
        [Min(0f)] public float HandHeight = 1.35f;

        [Tooltip("Somebody has to be this near to who holds it (m).")]
        [Min(0.1f)] public float GiveReach = 2.8f;

        [Tooltip("For this long (s).")]
        [Min(0f)] public float GiveAfter = 0.6f;

        [Header("All of them")]
        [Tooltip("They circle up and become the star in this time (s).")]
        [Min(0.1f)] public float GatherTime = 1.5f;

        [Tooltip("The star stays this long (s).")]
        [Min(0.1f)] public float StarTime = 1.8f;

        static ThingsToFindConfig _loaded;

        /// <summary>Never null: without the asset there is simply nothing to find.</summary>
        public static ThingsToFindConfig Load()
        {
            if (_loaded == null)
            {
                _loaded = Resources.Load<ThingsToFindConfig>("ThingsToFind");
                if (_loaded == null)
                {
                    _loaded = CreateInstance<ThingsToFindConfig>();
                }
            }

            return _loaded;
        }

        /// <summary>Null for a stage with nothing to find.</summary>
        public StageFindLook LookOf(string scene) => Array.Find(Stages, look => look.Scene == scene);
    }
}
