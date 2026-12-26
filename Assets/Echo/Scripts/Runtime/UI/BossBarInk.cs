using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// How a boss's bar is drawn: one long pull of the brush on a stroke of ink, in the same hand as the players' own
    /// (<see cref="PlayerHealthBars"/>), its name written above. Crystals stand on it only where that boss really changes.
    /// It goes over the plain bar that the stages have, whose own pictures are put away.
    /// </summary>
    public sealed class BossBarInk
    {
        static readonly Color LifeColor = new Color(0.86f, 0.3f, 0.25f);

        readonly RectTransform _root;
        readonly EchoGlyphs _glyphs = EchoGlyphs.Load();
        readonly float _width;
        readonly Image _ghost;
        readonly Image _life;
        readonly Image _shine;
        readonly Image _flash;
        readonly List<(Image Picture, float Share)> _marks = new List<(Image, float)>();

        public BossBarInk(RectTransform root)
        {
            _root = root;
            _width = root.rect.width > 1f ? root.rect.width : 900f;
            Text plain = null;
            foreach (Transform child in root)
            {
                if (child.TryGetComponent(out Image old))
                {
                    old.enabled = false;
                }
                else if (child.TryGetComponent(out Text name))
                {
                    plain = name;
                    name.enabled = false;
                }
            }

            Color night = InkUi.Night;
            Picture("Board", _glyphs.Board, Alpha(night, 0.6f), 16f, _width + 190f, 132f);
            Picture("Life Empty", _glyphs.Stroke, Alpha(night, 0.92f), 0f, _width + 24f, 48f);
            _ghost = Pull("Life Lost", Alpha(InkUi.Cream, 0.78f), 0f, 32f);
            _life = Pull("Life", LifeColor, 0f, 36f);
            _shine = Pull("Life Light", Alpha(Color.Lerp(LifeColor, InkUi.Cream, 0.6f), 0.7f), 8f, 9f);
            _flash = Pull("Life Flash", Alpha(Color.white, 0f), 0f, 40f);
            Title = PenText.Create("Name In Ink", root, plain != null ? plain.text : string.Empty, 32, TextAnchor.MiddleCenter, InkUi.Cream);
            InkUi.Place(Title, 0f, 42f, _width, 40f);
        }

        public PenText Title { get; }

        public int MarkCount => _marks.Count;

        /// <param name="shares">What is left when it changes, 0 to 1; null or none: no marks.</param>
        public void SetMarks(IReadOnlyList<float> shares)
        {
            foreach ((Image picture, float _) in _marks)
            {
                Object.Destroy(picture.gameObject);
            }

            _marks.Clear();
            for (int i = 0; shares != null && i < shares.Count; i++)
            {
                if (shares[i] <= 0f || shares[i] >= 1f)
                {
                    continue;
                }

                Image dark = Picture("Mark", _glyphs.Diamond, InkUi.Night, 0f, 34f, 46f);
                dark.rectTransform.anchoredPosition = new Vector2((Drawn(shares[i]) - 0.5f) * _width, 0f);
                InkUi.Picture("Crystal", dark.transform, _glyphs.Diamond, InkUi.Gold, 0f, 0f, 22f, 32f);
                _marks.Add((dark, shares[i]));
            }
        }

        public void Show(BossBarState state)
        {
            _ghost.fillAmount = Drawn(state.ChipFraction);
            _life.fillAmount = Drawn(state.CurrentFraction);
            _shine.fillAmount = Drawn(state.CurrentFraction) * 0.985f;
            _flash.fillAmount = Drawn(state.CurrentFraction);
            InkUi.Fade(_flash, state.FlashAlpha);
            foreach ((Image picture, float share) in _marks)
            {
                // Behind them now: it has changed there already.
                InkUi.Fade(picture.transform.GetChild(0).GetComponent<Image>(), state.CurrentFraction <= share ? 0.28f : 1f);
            }
        }

        /// <summary>The pull of the brush begins and ends dry: this is the part where one sees it.</summary>
        static float Drawn(float share) => share <= 0f ? 0f : Mathf.Lerp(0.03f, 1f, share);

        Image Picture(string name, Sprite sprite, Color color, float y, float width, float height) =>
            InkUi.Picture(name, _root, sprite, color, 0f, y, width, height);

        Image Pull(string name, Color color, float y, float height)
        {
            Image image = Picture(name, _glyphs.Stroke, color, y, _width, height);
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            return image;
        }

        static Color Alpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
