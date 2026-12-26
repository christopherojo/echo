using System;
using UnityEngine;

namespace Echo.Level
{
    /// <summary>
    /// What a checkpoint looks like in each stage: always the same small flame that wakes, on a stand that belongs to the place.
    /// Modelled in <c>Art/Blender/Claude/Checkpoints</c>, filled in by CheckpointMarkBuilder (<c>Resources/CheckpointMarks</c>).
    /// </summary>
    public sealed class CheckpointMarks : ScriptableObject
    {
        [Serializable]
        public sealed class Stand
        {
            public string Scene;
            public GameObject Model;

            [Tooltip("Where its flame burns, from its foot.")]
            public Vector3 Flame;

            [Tooltip("How big that flame is.")]
            [Min(0.1f)] public float Size = 1f;
        }

        public GameObject Flame;
        public Stand[] Stands = Array.Empty<Stand>();

        [Tooltip("The flame asleep and awake.")]
        [ColorUsage(false, true)] public Color Asleep = new Color(0.62f, 0.44f, 1.15f);
        [ColorUsage(false, true)] public Color Awake = new Color(2.2f, 1.5f, 0.62f);

        [Tooltip("How far beside the place where the party comes back it stands (m).")]
        [Min(0f)] public float Beside = 1.9f;

        public static CheckpointMarks Load() => Resources.Load<CheckpointMarks>("CheckpointMarks");

        public Stand For(string scene) => Array.Find(Stands, stand => stand.Scene == scene && stand.Model != null);
    }
}
