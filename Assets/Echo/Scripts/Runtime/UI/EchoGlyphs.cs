using System;
using UnityEngine;

namespace Echo.UI
{
    /// <summary>
    /// The small drawn pictures the game says things with instead of words, all white so that the one who uses them gives the
    /// colour. Drawn by <c>Art/Blender/Claude/InterfaceKit/glyphs.py</c>, filled in by InterfaceKitBuilder.
    /// </summary>
    public sealed class EchoGlyphs : ScriptableObject
    {
        [Header("What each of them did")]
        public Sprite Deal;
        public Sprite Take;
        public Sprite Mask;
        public Sprite Fall;
        public Sprite Hand;
        public Sprite Hare;

        [Header("Signs")]
        public Sprite Guard;
        public Sprite Shard;
        public Sprite Arrow;
        public Sprite Seal;

        [Header("Buttons")]
        public Sprite PadSouth;
        public Sprite PadWest;
        public Sprite PadNorth;
        public Sprite PadTrigger;
        public Sprite PadShoulder;
        public Sprite KeySpace;
        public Sprite KeyShift;
        public Sprite KeyJ;
        public Sprite KeyK;
        public Sprite KeyE;

        [Header("Moves, in the order of PlayerAbility")]
        public Sprite[] Moves = Array.Empty<Sprite>();

        [Header("Ornament")]
        public Sprite Petal;
        public Sprite Heart;
        public Sprite Twig;
        public Sprite Rule;
        public Sprite Stroke;
        [Tooltip("A broad dry pull of the brush, to stand several signs on.")]
        public Sprite Board;
        public Sprite Diamond;
        public Sprite Ring;
        public Sprite Glow;
        public Sprite Blot;
        public Sprite Air;

        [Tooltip("0 to 9 side by side, each in a cell of 64 by 100.")]
        public Texture2D Numerals;

        static EchoGlyphs _loaded;

        /// <summary>Never null: without the asset everything is simply not drawn.</summary>
        public static EchoGlyphs Load()
        {
            if (_loaded == null)
            {
                _loaded = Resources.Load<EchoGlyphs>("EchoGlyphs");
                if (_loaded == null)
                {
                    _loaded = CreateInstance<EchoGlyphs>();
                }
            }

            return _loaded;
        }
    }
}
