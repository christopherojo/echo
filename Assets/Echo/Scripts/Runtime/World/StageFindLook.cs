using System;
using UnityEngine;

namespace Echo.World
{
    /// <summary>How the things of one stage look and sound.</summary>
    [Serializable]
    public sealed class StageFindLook
    {
        public string Scene = "";
        public GameObject Model;

        [Tooltip("The same as a small white drawing, for the pages.")]
        public Sprite Picture;

        [Tooltip("The colour of its chips, its count and its glow.")]
        public Color Color = Color.white;

        [Tooltip("It rings when it is found, instead of the usual sound.")]
        public bool Rings;
    }
}
