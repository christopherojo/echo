using System;
using UnityEngine;

namespace Echo.UI
{
    /// <summary>
    /// The game's own hand: capitals, numbers and a few signs in one picture, every one in a cell as wide as high. Drawn by
    /// glyphs.py; <see cref="PenText"/> writes with it.
    /// </summary>
    [Serializable]
    public sealed class Handwriting
    {
        /// <summary>Where the letters stand in their cell, from its top.</summary>
        public const float Baseline = 94f / 110f;

        /// <summary>How high a capital is, as a share of the cell.</summary>
        public const float Capital = 80f / 110f;

        /// <summary>Between two letters, as a share of the cell.</summary>
        public const float Gap = 0.05f;

        public const float Space = 0.3f;

        public Texture2D Picture;
        public string Order = "";
        public int Across = 1;
        public int Rows = 1;

        [Tooltip("Where each sign's ink begins and ends in its cell, 0 to 1.")]
        public float[] From = Array.Empty<float>();
        public float[] To = Array.Empty<float>();

        public bool IsReady => Picture != null && Order.Length > 0 && From.Length == Order.Length && To.Length == Order.Length;

        /// <summary>The sign for a letter, -1 for a space or anything it cannot write.</summary>
        public int IndexOf(char letter)
        {
            switch (letter)
            {
                case '×':
                    letter = 'X';
                    break;
                case '–':
                case '—':
                    letter = '-';
                    break;
                case '·':
                    letter = '.';
                    break;
            }

            return Order.IndexOf(char.ToUpperInvariant(letter));
        }

        /// <summary>How far one letter moves the pen, as a share of its cell.</summary>
        public float Step(char letter)
        {
            int index = IndexOf(letter);
            return index < 0 ? Space : To[index] - From[index] + Gap;
        }

        /// <summary>The part of the picture with a sign's ink, y upward.</summary>
        public Rect Ink(int index)
        {
            float x = (index % Across + From[index]) / Across;
            float y = 1f - (float)(index / Across + 1) / Rows;
            return new Rect(x, y, (To[index] - From[index]) / Across, 1f / Rows);
        }
    }
}
