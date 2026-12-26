using System;
using UnityEngine;

namespace Echo.UI
{
    /// <summary>
    /// The guard as a painted figure for the comparison page, rendered from the game's own model by
    /// <c>Art/Blender/Claude/InterfaceKit/figures.py</c>. What wears the player's colour (cloth, the light on the edge, the echo) is
    /// a second picture that lies on top in that colour. Big, so loaded only for that page (<c>Resources/GuardFigures</c>).
    /// </summary>
    public sealed class GuardFigures : ScriptableObject
    {
        public const int Ahead = 0;
        public const int Beside = 1;
        public const int Planted = 2;

        /// <summary>From each stand to the planted sword; walked back when the press is taken back.</summary>
        public static readonly int[] FromAhead = { Ahead, 3, 4, 5, 6, Planted };

        public static readonly int[] FromBeside = { Beside, 7, 4, 5, 6, Planted };

        [Tooltip("Looking to the right, in the guard's own paint. For player 2 it is turned round.")]
        public Texture2D[] Frames = Array.Empty<Texture2D>();

        [Tooltip("To each the picture of what is dyed.")]
        public Texture2D[] Dyes = Array.Empty<Texture2D>();

        public bool IsReady => Frames.Length > Planted && Dyes.Length == Frames.Length;

        public static ResourceRequest LoadAsync() => Resources.LoadAsync<GuardFigures>("GuardFigures");
    }
}
