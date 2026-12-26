using Echo.UI;
using Echo.World;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Capital
{
    /// <summary>
    /// What a side of the last choice means, as a picture that moves. Hold on: the crown, whole, and a ring that goes round it for ever.
    /// Let go: a twig in blossom, and its petals that rise and are gone.
    /// </summary>
    public sealed class SidePicture : MonoBehaviour
    {
        const int Petals = 5;

        readonly Image[] _petals = new Image[Petals];
        CanvasGroup _group;
        Image _light;
        RectTransform _turns;
        Transform _breathes;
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
            if (side == Side.HoldOn)
            {
                _turns = InkUi.Child<RectTransform>("Round and Round", transform);
                InkUi.Place(_turns, 0f, 0f, size, size);
                InkUi.Picture("Ring", _turns, glyphs.Ring, InkUi.Gold, 0f, 0f, size * 0.92f, size * 0.92f);
                for (int i = 0; i < 2; i++)
                {
                    // Each point of the ring chases the other one.
                    Image arrow = InkUi.Picture("Arrow", _turns, glyphs.Arrow, InkUi.Gold, i == 0 ? size * 0.44f : -size * 0.44f, 0f, size * 0.2f, size * 0.2f);
                    arrow.transform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? -90f : 90f);
                }

                RectTransform crown = InkUi.Child<RectTransform>("Crown", transform);
                InkUi.Place(crown, 0f, 0f, size, size);
                _breathes = crown;
                CrownArt art = CrownArt.Load();
                foreach (Sprite piece in art.Pictures)
                {
                    float wide = size * 0.56f;
                    InkUi.Picture("Piece", crown, piece, Color.white, 0f, 0f, wide, piece != null ? wide * piece.rect.height / piece.rect.width : wide);
                }

                return;
            }

            RectTransform twig = InkUi.Child<RectTransform>("Twig", transform);
            InkUi.Place(twig, 0f, 0f, size, size);
            _breathes = twig;
            InkUi.Picture("Wood", twig, glyphs.Twig, InkUi.Cream, 0f, -size * 0.2f, size * 0.74f, size * 0.19f);
            InkUi.Picture("Blossom", twig, glyphs.Blossom, new Color(1f, 0.8f, 0.86f), -size * 0.05f, -size * 0.06f, size * 0.4f, size * 0.4f);
            for (int i = 0; i < Petals; i++)
            {
                _petals[i] = InkUi.Picture("Petal", transform, glyphs.Petal, new Color(0.86f, 0.74f, 1f), 0f, 0f, size * 0.13f, size * 0.13f);
            }
        }

        /// <param name="color">The light behind it.</param>
        public void Show(float alpha, Color color, float glows, float dt)
        {
            _time += dt;
            _group.alpha = alpha;
            color.a = 0.25f + 0.6f * glows;
            _light.color = color;
            _breathes.localScale = Vector3.one * (1f + 0.03f * Mathf.Sin(_time * 1.9f));
            if (_side == Side.HoldOn)
            {
                _turns.localRotation = Quaternion.Euler(0f, 0f, -_time * 42f);
                return;
            }

            for (int i = 0; i < Petals; i++)
            {
                float t = (_time * 0.32f + i / (float)Petals) % 1f;
                float aside = Mathf.Sin(t * 5f + i * 1.7f) * 0.09f + (i - 2) * 0.09f;
                _petals[i].rectTransform.anchoredPosition = new Vector2(aside, Mathf.Lerp(-0.05f, 0.62f, t)) * _size;
                _petals[i].transform.localRotation = Quaternion.Euler(0f, 0f, _time * 60f + i * 70f);
                InkUi.Fade(_petals[i], Mathf.Sin(t * Mathf.PI));
            }
        }
    }
}
