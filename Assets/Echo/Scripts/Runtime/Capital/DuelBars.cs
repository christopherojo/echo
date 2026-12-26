using Echo.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Capital
{
    /// <summary>
    /// The two against each other on the screen: a large bar for each in the colour of their cloak, their mask at the outer end and the
    /// picture of what they fight for at the inner one.
    /// </summary>
    public sealed class DuelBars : MonoBehaviour
    {
        const int Order = 46;
        const float Wide = 560f, High = 58f, Up = 392f, Inner = 96f;

        sealed class Half
        {
            public RectTransform Root;
            public Image Ghost, Life, Shine, Flash, Mask, Light;
            public SidePicture Picture;
            public readonly BossBarState State = new BossBarState(chipHold: 0.4f, chipDrainRate: 0.6f);
            public Color Color;
            public float Side;
        }

        readonly Half[] _halves = new Half[2];
        CanvasGroup _group;
        EchoGlyphs _glyphs;
        float _shown;

        public float Shown => _shown;

        /// <summary>The share a bar shows, for tests: 0 the throne's side, 1 the tree's.</summary>
        public float ShownFraction(int half) => _halves[half].State.CurrentFraction;

        public static DuelBars Create(Transform parent, Color west, Color east)
        {
            var bars = new GameObject("Duel Bars").AddComponent<DuelBars>();
            bars.transform.SetParent(parent, false);
            InkUi.Screen(bars.gameObject, Order);
            bars._glyphs = EchoGlyphs.Load();
            bars._group = bars.gameObject.AddComponent<CanvasGroup>();
            bars._group.alpha = 0f;
            bars._halves[0] = bars.Build(Side.HoldOn, -1f, west);
            bars._halves[1] = bars.Build(Side.LetGo, 1f, east);
            return bars;
        }

        Half Build(Side side, float at, Color color)
        {
            var half = new Half { Side = at, Color = color, Root = InkUi.Child<RectTransform>($"Bar {side}", transform) };
            InkUi.Place(half.Root, at * (Inner + Wide * 0.5f), Up, Wide, High);
            Color night = InkUi.Night, dark = night;
            night.a = 0.7f;
            dark.a = 0.92f;
            InkUi.Picture("Board", half.Root, _glyphs.Board, night, 0f, 0f, Wide + 210f, 190f);
            InkUi.Picture("Empty", half.Root, _glyphs.Stroke, dark, 0f, 0f, Wide + 20f, High + 14f);
            half.Ghost = Pull(half, "Lost", InkUi.Cream, 0f, High - 4f);
            half.Life = Pull(half, "Life", color, 0f, High);
            half.Shine = Pull(half, "Shine", Color.Lerp(color, InkUi.Cream, 0.6f), 12f, 13f);
            half.Flash = Pull(half, "Flash", Color.white, 0f, High + 6f);
            half.Light = InkUi.Picture("Light", half.Root, _glyphs.Glow, color, at * (Wide * 0.5f + 34f), 0f, 230f, 230f);
            InkUi.Picture("Blot", half.Root, _glyphs.Blot, dark, at * (Wide * 0.5f + 34f), 0f, 150f, 150f);
            half.Mask = InkUi.Picture("Mask", half.Root, _glyphs.Guard, Color.Lerp(color, InkUi.Cream, 0.3f), at * (Wide * 0.5f + 34f), 0f, 118f, 118f);

            // They look at each other.
            half.Mask.transform.localScale = new Vector3(-at, 1f, 1f);
            half.Picture = SidePicture.Create(half.Root, side, -at * (Wide * 0.5f + 8f), 0f, 116f);
            return half;
        }

        /// <summary>Full at the inner end and empty from the outer one, so that both run towards the middle as they shrink.</summary>
        Image Pull(Half half, string name, Color color, float up, float high)
        {
            Image image = InkUi.Picture(name, half.Root, _glyphs.Stroke, color, 0f, up, Wide, high);
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = half.Side < 0f ? (int)Image.OriginHorizontal.Right : (int)Image.OriginHorizontal.Left;
            return image;
        }

        /// <param name="visible">They are wanted.</param>
        /// <param name="west">What is left of whoever fights for the throne, 0 to 1.</param>
        /// <param name="won">Whose side has won: 0, 1, or -1.</param>
        public void Show(bool visible, float west, float east, int won, float dt)
        {
            _shown = Mathf.MoveTowards(_shown, visible ? 1f : 0f, dt * 2.6f);
            _group.alpha = _shown;
            for (int i = 0; i < 2; i++)
            {
                Half half = _halves[i];
                half.State.SetFraction(Mathf.Clamp01(i == 0 ? west : east));
                half.State.Tick(dt);
                bool lost = won >= 0 && won != i;
                half.Ghost.fillAmount = half.State.ChipFraction;
                half.Life.fillAmount = half.Shine.fillAmount = half.Flash.fillAmount = half.State.CurrentFraction;
                InkUi.Fade(half.Ghost, 0.78f);
                InkUi.Fade(half.Shine, 0.7f);
                InkUi.Fade(half.Flash, half.State.FlashAlpha);
                InkUi.Fade(half.Light, lost ? 0.05f : won == i ? 0.9f : 0.45f);
                InkUi.Fade(half.Mask, lost ? 0.4f : 1f);
                half.Mask.sprite = lost ? _glyphs.Fall : half.State.CurrentFraction < 0.3f && won < 0 ? _glyphs.Take : _glyphs.Guard;
                half.Picture.Show(lost ? 0.35f : 1f, half.Color, won == i ? 1f : 0.5f, dt);

                // They come in from both sides.
                float away = (1f - InkUi.Out(_shown)) * 260f;
                half.Root.anchoredPosition = new Vector2(half.Side * (Inner + Wide * 0.5f + away), Up);
            }
        }
    }
}
