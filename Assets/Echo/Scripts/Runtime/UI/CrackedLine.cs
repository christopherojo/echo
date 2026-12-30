using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>One line of a page that something breaks through (<see cref="CrackedLetters"/>). Without the game's hand nothing breaks: the line stays as it is.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CrackedLine : MaskableGraphic
    {
        readonly CrackedLetters _letters = new CrackedLetters();
        PenText _whole;
        float _where;
        float _push = -1f;

        static Handwriting Hand => EchoGlyphs.Load().Letters;

        public override Texture mainTexture => Hand.IsReady ? Hand.Picture : base.mainTexture;

        /// <summary>Takes the place of a line in the middle of its page.</summary>
        /// <param name="where">Where it is broken through, from its middle.</param>
        public static CrackedLine Instead(PenText whole, float where)
        {
            CrackedLine line = InkUi.Child<CrackedLine>("Cracked", whole.transform.parent);
            Vector2 at = whole.rectTransform.anchoredPosition;
            InkUi.Place(line, at.x, at.y, 0f, 0f);
            line.transform.SetSiblingIndex(whole.transform.GetSiblingIndex());
            line.raycastTarget = false;
            line.color = whole.color;
            line._whole = whole;
            line._where = where;
            line.Push(0f);
            return line;
        }

        /// <param name="push">0: as it was written, 1: broken through.</param>
        public void Push(float push)
        {
            if (Mathf.Approximately(push, _push))
            {
                return;
            }

            _push = push;
            bool broken = push > 0f && Hand.IsReady;
            _whole.enabled = !broken;
            enabled = broken;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            _letters.Write(Hand, _whole.text, _whole.fontSize, color, _where, _push);
            for (int i = 0; i < _letters.At.Count; i++)
            {
                mesh.AddVert(_letters.At[i], _letters.Tint[i], _letters.Uv[i]);
            }

            for (int i = 0; i < _letters.Corners.Count; i += 3)
            {
                mesh.AddTriangle(_letters.Corners[i], _letters.Corners[i + 1], _letters.Corners[i + 2]);
            }
        }
    }
}
