using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// Words in the game's own hand instead of a font, for the few places that cannot do without them. It is a Text in every
    /// other way: its size, colour and alignment. A line that does not fit breaks, and a word that does not fit gets smaller.
    /// </summary>
    public sealed class PenText : Text
    {
        /// <summary>The cell of a capital against the font size, so that it stands as high as in a font.</summary>
        const float CellOfSize = 1.02f;
        const float LineStep = 1.02f;

        readonly List<string> _lines = new List<string>();

        /// <summary>Never breaks: if it does not fit its place it is written smaller.</summary>
        public bool StaysOnOneLine { get; set; }

        static Handwriting Hand => EchoGlyphs.Load().Letters;

        public override Texture mainTexture => Hand.IsReady ? Hand.Picture : base.mainTexture;
        public override float preferredWidth => Hand.IsReady ? Measure(0f) * fontSize * CellOfSize : base.preferredWidth;

        public override float preferredHeight
        {
            get
            {
                if (!Hand.IsReady)
                {
                    return base.preferredHeight;
                }

                Measure(Most(fontSize * CellOfSize));
                return _lines.Count * LineStep * fontSize * CellOfSize;
            }
        }

        public static PenText Create(string name, Transform parent, string words, int size, TextAnchor alignment, Color color)
        {
            PenText text = InkUi.Child<PenText>(name, parent);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.text = words;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        float Most(float cell) => horizontalOverflow == HorizontalWrapMode.Overflow ? 0f : rectTransform.rect.width / Mathf.Max(1f, cell);

        /// <summary>Sets the lines and says how wide the widest is, in cells.</summary>
        float Measure(float most)
        {
            PenLines.Break(Hand, text, most, _lines);
            float widest = 0f;
            foreach (string line in _lines)
            {
                widest = Mathf.Max(widest, PenLines.Width(Hand, line));
            }

            return widest;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            if (!Hand.IsReady)
            {
                base.OnPopulateMesh(mesh);
                return;
            }

            mesh.Clear();
            Rect rect = rectTransform.rect;
            float cell = fontSize * CellOfSize;
            float most = StaysOnOneLine ? rect.width / Mathf.Max(1f, cell) : Most(cell);
            float widest = Measure(StaysOnOneLine ? 0f : most);
            if (most > 0f && widest > most)
            {
                cell *= most / widest;
            }

            int column = (int)alignment % 3;
            int row = (int)alignment / 3;
            float high = _lines.Count * LineStep * cell;
            float top = row == 0 ? rect.yMax : row == 1 ? rect.center.y + high * 0.5f : rect.yMin + high;
            Color shadow = InkUi.Night;
            shadow.a = color.a * 0.6f;
            for (int i = 0; i < _lines.Count; i++)
            {
                float width = (PenLines.Width(Hand, _lines[i]) - Handwriting.Gap) * cell;
                float x = column == 0 ? rect.xMin : column == 1 ? rect.center.x - width * 0.5f : rect.xMax - width;
                // The capitals, not their cells, stand in the middle of the line.
                float baseline = top - (i + 0.5f) * LineStep * cell - Handwriting.Capital * 0.5f * cell;
                Write(mesh, _lines[i], x + cell * 0.02f, baseline - cell * 0.045f, cell, shadow);
                Write(mesh, _lines[i], x, baseline, cell, color);
            }
        }

        static void Write(VertexHelper mesh, string line, float x, float baseline, float cell, Color tint)
        {
            Handwriting hand = Hand;
            foreach (char letter in line)
            {
                float size = cell * PenLines.SizeOf(letter);
                int index = hand.IndexOf(letter);
                if (index >= 0)
                {
                    Rect ink = hand.Ink(index);
                    float left = x;
                    float right = x + (hand.To[index] - hand.From[index]) * size;
                    float bottom = baseline - (1f - Handwriting.Baseline) * size;
                    int first = mesh.currentVertCount;
                    mesh.AddVert(new Vector3(left, bottom), tint, new Vector4(ink.xMin, ink.yMin));
                    mesh.AddVert(new Vector3(left, bottom + size), tint, new Vector4(ink.xMin, ink.yMax));
                    mesh.AddVert(new Vector3(right, bottom + size), tint, new Vector4(ink.xMax, ink.yMax));
                    mesh.AddVert(new Vector3(right, bottom), tint, new Vector4(ink.xMax, ink.yMin));
                    mesh.AddTriangle(first, first + 1, first + 2);
                    mesh.AddTriangle(first + 2, first + 3, first);
                }

                x += hand.Step(letter) * size;
            }
        }
    }
}
