using Echo.UI;
using Echo.World;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Capital
{
    /// <summary>
    /// What a side of the last choice is, as a picture that moves, and no more than one sees beforehand. The throne: the crown, whole, and a golden
    /// ring that closes round it and pushes the violet away. The tree: the crown sinks into dark earth, its light goes out, and nothing comes after it.
    /// </summary>
    public sealed class SidePicture : MonoBehaviour
    {
        const int Blots = 6;

        /// <summary>So long until it begins again (s).</summary>
        const float Round = 5.5f;

        static readonly Color Violet = new Color(0.52f, 0.3f, 0.86f), Earth = new Color(0.17f, 0.11f, 0.09f);

        readonly Image[] _blots = new Image[Blots];
        CanvasGroup _group;
        CanvasGroup _whole;
        Image _light;
        Image _ring;
        RectTransform _crown;
        Side _side;
        float _size;
        float _time;

        public static SidePicture Create(Transform parent, Side side, float x, float y, float size)
        {
            SidePicture made = InkUi.Child<SidePicture>(side.ToString(), parent);
            InkUi.Place(made, x, y, size, size);
            made.Build(side, size);
            return made;
        }

        void Build(Side side, float size)
        {
            EchoGlyphs glyphs = EchoGlyphs.Load();
            _side = side;
            _size = size;
            _group = gameObject.AddComponent<CanvasGroup>();
            _light = InkUi.Picture("Light", transform, glyphs.Glow, InkUi.Gold, 0f, 0f, size * 1.7f, size * 1.7f);
            InkUi.Fade(InkUi.Picture("Blot", transform, glyphs.Blot, InkUi.Night, 0f, 0f, size * 1.12f, size * 1.12f), 0.86f);
            Transform holder = transform;
            if (side == Side.HoldOn)
            {
                for (int i = 0; i < Blots; i++)
                {
                    _blots[i] = InkUi.Picture("Violet", transform, glyphs.Blot, Violet, 0f, 0f, size * 0.3f, size * 0.3f);
                    _blots[i].transform.localRotation = Quaternion.Euler(0f, 0f, i * 77f);
                }

                _ring = InkUi.Picture("Ring", transform, glyphs.Ring, InkUi.Gold, 0f, 0f, size * 0.92f, size * 0.92f);
                _ring.type = Image.Type.Filled;
                _ring.fillMethod = Image.FillMethod.Radial360;
                _ring.fillOrigin = (int)Image.Origin360.Bottom;
            }
            else
            {
                // Whatever of the crown is below the ground isn't seen.
                RectTransform air = InkUi.Child<RectTransform>("Over the Ground", transform);
                InkUi.Place(air, 0f, size * 0.28f, size * 1.1f, size * 0.9f);
                air.gameObject.AddComponent<RectMask2D>();
                holder = air;
            }

            _crown = InkUi.Child<RectTransform>("Crown", holder);
            InkUi.Place(_crown, 0f, 0f, size, size);
            _whole = _crown.gameObject.AddComponent<CanvasGroup>();
            foreach (Sprite piece in CrownArt.Load().Pictures)
            {
                float wide = size * 0.56f;
                InkUi.Picture("Piece", _crown, piece, Color.white, 0f, 0f, wide, piece != null ? wide * piece.rect.height / piece.rect.width : wide);
            }

            if (side == Side.LetGo)
            {
                InkUi.Picture("Earth", transform, glyphs.Stroke, Earth, 0f, -size * 0.27f, size * 0.86f, size * 0.24f);
                InkUi.Fade(InkUi.Picture("Edge", transform, glyphs.Stroke, Color.Lerp(Earth, InkUi.Cream, 0.3f), 0f, -size * 0.18f, size * 0.7f, size * 0.035f), 0.8f);
            }
        }

        /// <param name="color">The light behind it.</param>
        public void Show(float alpha, Color color, float glows, float dt)
        {
            _time += dt;
            _group.alpha = alpha;
            float t = _time % Round;
            color.a = 0.25f + 0.6f * glows;
            if (_side == Side.HoldOn)
            {
                Close(t);
            }
            else
            {
                color.a *= Sink(t);
            }

            _light.color = color;
        }

        /// <summary>The ring closes, holds, and lets go only to close again.</summary>
        void Close(float t)
        {
            float closed = InkUi.InOut(InkUi.Part(t, 0.4f, 1.9f)), goes = InkUi.Part(t, Round - 0.5f, 0.5f);
            _ring.fillAmount = closed;
            InkUi.Fade(_ring, 1f - goes);
            _crown.localScale = Vector3.one * (1f + 0.03f * Mathf.Sin(_time * 1.9f));
            for (int i = 0; i < Blots; i++)
            {
                // Each is pushed off when the ring gets to it, from the south all the way round.
                float at = (i + 0.5f) / Blots, pushed = InkUi.Out(InkUi.Part(closed, at - 0.08f, 0.16f)) * (1f - goes);
                float turn = (-90f - at * 360f) * Mathf.Deg2Rad, far = Mathf.Lerp(0.33f, 0.62f, pushed) + 0.015f * Mathf.Sin(_time * 2.3f + i * 1.9f);
                _blots[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * (far * _size);
                InkUi.Fade(_blots[i], Mathf.Lerp(0.85f, 0.45f, pushed));
            }
        }

        /// <summary>It sinks, and then there is only earth.</summary>
        /// <returns>What is left of its light, 0 to 1.</returns>
        float Sink(float t)
        {
            float sunk = InkUi.InOut(InkUi.Part(t, 0.9f, 1.9f)), comes = InkUi.Part(t, 0f, 0.5f);
            _whole.alpha = comes;
            _crown.anchoredPosition = new Vector2(0f, Mathf.Lerp(-0.14f, -0.82f, sunk) * _size);
            return Mathf.Lerp(0.25f, 1f, comes * (1f - InkUi.Part(t, 1.5f, 1.2f)));
        }
    }
}
