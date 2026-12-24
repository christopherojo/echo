using System;
using UnityEngine;

namespace Echo.UI
{
    /// <summary>
    /// The two guards as painted figures for the comparison page, rendered from the game's own model by
    /// <c>Art/Blender/Claude/InterfaceKit/figures.py</c>. Big, so loaded only for that page (<c>Resources/GuardFigures</c>).
    /// </summary>
    public sealed class GuardFigures : ScriptableObject
    {
        public const int Ahead = 0;
        public const int Beside = 1;
        public const int Planted = 2;

        /// <summary>From each stand to the planted sword; walked back when the press is taken back.</summary>
        public static readonly int[] FromAhead = { Ahead, 3, 4, 5, 6, Planted };

        public static readonly int[] FromBeside = { Beside, 7, 4, 5, 6, Planted };

        [Tooltip("Player 1, looking to the right.")]
        public Texture2D[] Amber = Array.Empty<Texture2D>();

        [Tooltip("Player 2, looking to the left.")]
        public Texture2D[] Teal = Array.Empty<Texture2D>();

        public static ResourceRequest LoadAsync() => Resources.LoadAsync<GuardFigures>("GuardFigures");

        public Texture2D[] Of(int player) => player == 0 ? Amber : Teal;
    }
}
