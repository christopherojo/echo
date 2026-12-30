using System.Collections.Generic;
using UnityEngine;

namespace Echo.UI
{
    /// <summary>
    /// A line in the game's hand that something breaks through: the letters are pushed to both sides, those nearest the most, turn, and crack
    /// into pieces. Whole, it is written just as <see cref="PenText"/> writes it. Plain data; <see cref="CrackedLine"/> brings it onto a page.
    /// </summary>
    public sealed class CrackedLetters
    {
        /// <summary>The cell of a capital against the font size, as <see cref="PenText"/> has it.</summary>
        public const float CellOfSize = 1.02f;

        /// <summary>A half of the line goes so far to the side (px at a letter size of 44), and how slowly that dies away with the distance (px).</summary>
        const float Aside = 38f, Far = 420f;

        /// <summary>So near (px) the letters turn and crack.</summary>
        const float Reach = 46f;

        /// <summary>It turns so far (degrees), and its pieces lie so far apart (px at the same size).</summary>
        const float Turns = 24f, Gapes = 7f;

        public readonly List<Vector2> At = new List<Vector2>();
        public readonly List<Vector2> Uv = new List<Vector2>();
        public readonly List<Color> Tint = new List<Color>();
        public readonly List<int> Corners = new List<int>();

        readonly List<Vector2> _whole = new List<Vector2>();
        readonly List<Vector2> _left = new List<Vector2>();
        readonly List<Vector2> _right = new List<Vector2>();
        readonly List<Vector2> _rest = new List<Vector2>();
        Rect _cell;
        Rect _ink;

        /// <param name="size">As a font size.</param>
        /// <param name="where">Where it is broken through, from the middle of the line.</param>
        /// <param name="push">How far, 0 whole to 1; a little more for a moment is fine.</param>
        public void Write(Handwriting hand, string line, float size, Color color, float where, float push)
        {
            At.Clear();
            Uv.Clear();
            Tint.Clear();
            Corners.Clear();
            Color shadow = InkUi.Night;
            shadow.a = color.a * 0.6f;
            float cell = size * CellOfSize;
            // The shadow of every letter first, so that none falls on its neighbour.
            Letters(hand, line, cell, shadow, new Vector2(cell * 0.02f, -cell * 0.045f), where, push);
            Letters(hand, line, cell, color, Vector2.zero, where, push);
        }

        void Letters(Handwriting hand, string line, float cell, Color tint, Vector2 off, float where, float push)
        {
            float x = -(PenLines.Width(hand, line) - Handwriting.Gap) * cell * 0.5f;
            float baseline = -Handwriting.Capital * 0.5f * cell;
            float larger = cell / (44f * CellOfSize);
            for (int i = 0; i < line.Length; i++)
            {
                float size = cell * PenLines.SizeOf(line[i]);
                int index = hand.IndexOf(line[i]);
                if (index >= 0)
                {
                    float bottom = baseline - (1f - Handwriting.Baseline) * size;
                    _cell = new Rect(x, bottom, (hand.To[index] - hand.From[index]) * size, size);
                    _ink = hand.Ink(index);
                    var middle = new Vector2(_cell.center.x, baseline + Handwriting.Capital * 0.5f * size);
                    float away = middle.x - where;
                    float side = away < 0f ? -1f : 1f;
                    float near = Mathf.Exp(-Mathf.Abs(away) / (Reach * Mathf.Lerp(1f, larger, 0.5f)));
                    // A half goes as one, so that no letter is pushed into the next.
                    var moved = new Vector2(side * Aside * Mathf.Lerp(1f, larger, 0.5f) * Mathf.Exp(-Mathf.Abs(away) / Far), 10f * larger * near) * push;
                    float turned = -side * Turns * near * push * (0.75f + 0.5f * Chance(i, 1));
                    _whole.Clear();
                    _whole.Add(_cell.min);
                    _whole.Add(new Vector2(_cell.xMin, _cell.yMax));
                    _whole.Add(_cell.max);
                    _whole.Add(new Vector2(_cell.xMax, _cell.yMin));
                    float gapes = Gapes * larger * push * Mathf.Clamp01(near * 1.9f - 0.45f);
                    if (gapes <= 0.05f)
                    {
                        Piece(_whole, middle, moved + off, turned, tint);
                    }
                    else
                    {
                        Crack(i, middle, moved + off, turned, gapes, tint);
                    }
                }

                x += hand.Step(line[i]) * size;
            }
        }

        /// <summary>Two cracks through the letter: three pieces, or four.</summary>
        void Crack(int letter, Vector2 middle, Vector2 moved, float turned, float gapes, Color tint)
        {
            float tall = _cell.height * Handwriting.Capital;
            Vector2 first = middle + new Vector2(Chance(letter, 2) - 0.5f, (Chance(letter, 3) - 0.5f) * 0.5f) * (tall * 0.3f);
            float lean = Mathf.Lerp(48f, 132f, Chance(letter, 4)) * Mathf.Deg2Rad;
            Cut(_whole, first, new Vector2(Mathf.Cos(lean), Mathf.Sin(lean)), _left, _right);
            for (int k = 0; k < 2; k++)
            {
                List<Vector2> part = k == 0 ? _left : _right;
                Vector2 second = middle + new Vector2(0f, (k == 0 ? 0.2f : -0.16f) * tall * (0.6f + 0.8f * Chance(letter, 5 + k)));
                float across = Mathf.Lerp(-32f, 32f, Chance(letter, 7 + k)) * Mathf.Deg2Rad;
                Cut(part, second, new Vector2(Mathf.Cos(across), Mathf.Sin(across)), _rest, _whole);
                Broken(_rest, letter * 4 + k * 2, middle, moved, turned, gapes, tint);
                Broken(_whole, letter * 4 + k * 2 + 1, middle, moved, turned, gapes, tint);
            }
        }

        void Broken(List<Vector2> piece, int number, Vector2 middle, Vector2 moved, float turned, float gapes, Color tint)
        {
            if (piece.Count < 3)
            {
                return;
            }

            Vector2 centre = Vector2.zero;
            foreach (Vector2 corner in piece)
            {
                centre += corner / piece.Count;
            }

            Vector2 way = (centre - middle).normalized * gapes;
            Piece(piece, middle, moved + way + new Vector2(0f, -gapes * 0.5f * Chance(number, 11)), turned + (Chance(number, 12) - 0.5f) * 3.2f * gapes, tint);
        }

        void Piece(List<Vector2> piece, Vector2 middle, Vector2 moved, float turned, Color tint)
        {
            float cos = Mathf.Cos(turned * Mathf.Deg2Rad), sin = Mathf.Sin(turned * Mathf.Deg2Rad);
            int first = At.Count;
            for (int i = 0; i < piece.Count; i++)
            {
                Vector2 off = piece[i] - middle;
                At.Add(middle + moved + new Vector2(off.x * cos - off.y * sin, off.x * sin + off.y * cos));
                Uv.Add(new Vector2(
                    Mathf.Lerp(_ink.xMin, _ink.xMax, (piece[i].x - _cell.xMin) / _cell.width),
                    Mathf.Lerp(_ink.yMin, _ink.yMax, (piece[i].y - _cell.yMin) / _cell.height)));
                Tint.Add(tint);
                if (i > 1)
                {
                    Corners.Add(first);
                    Corners.Add(first + i - 1);
                    Corners.Add(first + i);
                }
            }
        }

        /// <summary>What lies left of a line, and what lies right of it.</summary>
        static void Cut(List<Vector2> shape, Vector2 through, Vector2 along, List<Vector2> left, List<Vector2> right)
        {
            left.Clear();
            right.Clear();
            for (int i = 0; i < shape.Count; i++)
            {
                Vector2 a = shape[i], b = shape[(i + 1) % shape.Count];
                float sideA = along.x * (a.y - through.y) - along.y * (a.x - through.x);
                float sideB = along.x * (b.y - through.y) - along.y * (b.x - through.x);
                (sideA >= 0f ? left : right).Add(a);
                if (sideA >= 0f != sideB >= 0f)
                {
                    Vector2 cut = Vector2.Lerp(a, b, sideA / (sideA - sideB));
                    left.Add(cut);
                    right.Add(cut);
                }
            }
        }

        /// <summary>Always the same for the same letter, 0 to 1: a crack stays where it is.</summary>
        static float Chance(int letter, int of) => Mathf.Repeat(Mathf.Sin(letter * 12.9898f + of * 78.233f) * 43758.547f, 1f);
    }
}
