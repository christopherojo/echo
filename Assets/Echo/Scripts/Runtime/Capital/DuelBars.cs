using System.Collections.Generic;
using Echo.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Capital
{
    /// <summary>
    /// What is left of each while they fight, large and in the middle of the screen. Side against side it is one bar for each, with the picture of
    /// what they fight for at its inner end. Both are equally long, for both have as much life in all; it is shared out among those who fight for
    /// it, each in the colour of their cloak and with their mask. So whoever stands alone against three has a bar as long as theirs together. If
    /// two fight for the crown each has a bar of their own, and the crown is in the middle of them; if more do, only the crown is there.
    /// All of it lies below what the edge at the top belongs to: the players' own corners, their level, and what they have chosen. On a very wide
    /// screen those grow with its width and come a sixth further down; there is room for that.
    /// </summary>
    public sealed class DuelBars : MonoBehaviour
    {
        const int Order = 46;

        /// <summary>On a canvas of 1920 by 1080: a bar, how far its middle is above that of the screen, and where it begins beside the middle.</summary>
        const float Wide = 520f, High = 44f, Up = 280f, Inner = 96f;

        /// <summary>The ink behind it reaches further than the bar to both sides, and up and down. How large the pictures at the inner ends and in the middle are.</summary>
        const float InkAside = 85f, InkOver = 40f, PictureSize = 84f;

        /// <summary>Between two who share a bar, and how far below it their masks hang. A mask below a bar, and one at the end of a bar.</summary>
        const float Between = 16f, Below = 40f, MaskShared = 58f, MaskAlone = 86f;

        /// <summary>What belongs to one player.</summary>
        sealed class Part
        {
            public Image Ghost, Life, Shine, Flash, Mask, Light;
            public readonly BossBarState State = new BossBarState(chipHold: 0.4f, chipDrainRate: 0.6f);
        }

        /// <summary>A bar: a side's, or one player's.</summary>
        sealed class Bar
        {
            public RectTransform Root;
            public SidePicture Picture;
            public Image Edge;
            public Color Color;
            public Side Of;

            /// <summary>-1: it is full at its right end, and the mask is on the left. 1: the other way round.</summary>
            public float Side;
            public Vector2 At, From;
        }

        readonly List<Bar> _bars = new List<Bar>();
        Part[] _parts;
        SidePicture _prize;
        CanvasGroup _group;
        EchoGlyphs _glyphs;
        IReadOnlyList<Color> _colors;
        bool _several;
        float _shown;

        public float Shown => _shown;

        /// <summary>The share of a player's own life their part shows, for tests. Of three or more who fight for the crown nobody has one.</summary>
        public float ShownFraction(int seat) => _parts[seat].State.CurrentFraction;

        /// <summary>How long a player's part is when it is full, for tests.</summary>
        public float LengthOf(int seat) => _parts[seat].Life.rectTransform.sizeDelta.x;

        /// <param name="colors">Everybody's cloak, by their seats.</param>
        public static DuelBars Create(Transform parent, DuelBout bout, IReadOnlyList<Color> colors)
        {
            var bars = new GameObject("Duel Bars").AddComponent<DuelBars>();
            bars.transform.SetParent(parent, false);
            InkUi.Screen(bars.gameObject, Order);
            bars._glyphs = EchoGlyphs.Load();
            bars._group = bars.gameObject.AddComponent<CanvasGroup>();
            bars._group.alpha = 0f;
            bars._colors = colors;
            bars._several = bout.Count > 2;
            bars._parts = new Part[bout.Count];
            if (bout.EachForThemselves)
            {
                bars.BuildCrown(bout, colors);
            }
            else
            {
                bars.BuildSide(bout, colors, Side.HoldOn, -1f);
                bars.BuildSide(bout, colors, Side.LetGo, 1f);
            }

            return bars;
        }

        /// <summary>Two have a bar each. From three on only the crown is there: everybody's own life is in their corner anyway, and rows of bars would hide who fights.</summary>
        void BuildCrown(DuelBout bout, IReadOnlyList<Color> colors)
        {
            _prize = SidePicture.Create(transform, Side.HoldOn, 0f, Up, PictureSize);
            if (bout.CountOf(Side.HoldOn) > 2)
            {
                return;
            }

            float side = -1f;
            for (int seat = 0; seat < bout.Count; seat++)
            {
                if (bout.TakesPart(seat))
                {
                    Bar bar = Begin($"Bar P{seat + 1}", side, new Vector2(side * (Inner + Wide * 0.5f), Up), Vector2.right * side);
                    bar.Of = Side.HoldOn;
                    bar.Color = colors[seat];
                    _parts[seat] = Build(bar, colors[seat], 0f, Wide, side * (Wide * 0.5f + 34f), 0f, MaskAlone);
                    side = 1f;
                }
            }
        }

        void BuildSide(DuelBout bout, IReadOnlyList<Color> colors, Side side, float at)
        {
            Bar bar = Begin($"Bar {side}", at, new Vector2(at * (Inner + Wide * 0.5f), Up), Vector2.right * at);
            bar.Of = side;
            if (_several)
            {
                // One bar, whoever shares it: a rim in the light of the side goes round all of it.
                bar.Edge = InkUi.Picture("Rim", bar.Root, _glyphs.Stroke, SideLight.Of(side), 0f, 0f, Wide + 34f, High + 28f);
            }

            int count = bout.CountOf(side), place = 0;
            float each = (Wide - (count - 1) * Between) / count;
            for (int seat = 0; seat < bout.Count; seat++)
            {
                if (bout.SideOf(seat) != side)
                {
                    continue;
                }

                // Player 1 outermost, as at the corners of the screen. Alone their mask is at the outer end; those who share a bar have one each below their own part.
                float middle = at * (Wide * 0.5f - each * 0.5f - place * (each + Between));
                _parts[seat] = count > 1 ? Build(bar, colors[seat], middle, each, middle, -Below, MaskShared) : Build(bar, colors[seat], middle, each, at * (Wide * 0.5f + 34f), 0f, MaskAlone);
                bar.Color = _several ? SideLight.Of(side) : colors[seat];
                place++;
            }

            bar.Picture = SidePicture.Create(bar.Root, side, -at * (Wide * 0.5f + 8f), 0f, PictureSize);
        }

        Bar Begin(string name, float side, Vector2 at, Vector2 from)
        {
            var bar = new Bar { Side = side, At = at, From = from, Root = InkUi.Child<RectTransform>(name, transform) };
            InkUi.Place(bar.Root, at.x, at.y, Wide, High);
            Color night = InkUi.Night;
            night.a = 0.7f;
            InkUi.Picture("Board", bar.Root, _glyphs.Board, night, 0f, 0f, Wide + 2f * InkAside, High + 2f * InkOver);
            _bars.Add(bar);
            return bar;
        }

        /// <param name="x">Where their mask is, seen from the middle of the bar.</param>
        Part Build(Bar bar, Color color, float middle, float wide, float x, float y, float size)
        {
            var part = new Part();
            Color dark = InkUi.Night;
            dark.a = 0.92f;
            const float high = High;
            InkUi.Picture("Empty", bar.Root, _glyphs.Stroke, dark, middle, 0f, wide + 20f, high + 14f);
            part.Ghost = Pull(bar, "Lost", InkUi.Cream, middle, 0f, wide, high - 4f);
            part.Life = Pull(bar, "Life", color, middle, 0f, wide, high);
            part.Shine = Pull(bar, "Shine", Color.Lerp(color, InkUi.Cream, 0.6f), middle, high * 0.21f, wide, high * 0.23f);
            part.Flash = Pull(bar, "Flash", Color.white, middle, 0f, wide, high + 6f);
            part.Light = InkUi.Picture("Light", bar.Root, _glyphs.Glow, color, x, y, size * 1.95f, size * 1.95f);
            InkUi.Picture("Blot", bar.Root, _glyphs.Blot, dark, x, y, size * 1.27f, size * 1.27f);
            part.Mask = InkUi.Picture("Mask", bar.Root, _glyphs.Guard, Color.Lerp(color, InkUi.Cream, 0.3f), x, y, size, size);

            // They look at each other.
            part.Mask.transform.localScale = new Vector3(-bar.Side, 1f, 1f);
            return part;
        }

        /// <summary>Full at the inner end and empty from the outer one, so that both sides run towards the middle as they shrink.</summary>
        Image Pull(Bar bar, string name, Color color, float x, float up, float wide, float high)
        {
            Image image = InkUi.Picture(name, bar.Root, _glyphs.Stroke, color, x, up, wide, high);
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = bar.Side < 0f ? (int)Image.OriginHorizontal.Right : (int)Image.OriginHorizontal.Left;
            return image;
        }

        /// <param name="visible">They are wanted.</param>
        public void Show(bool visible, DuelBout bout, float dt)
        {
            _shown = Mathf.MoveTowards(_shown, visible ? 1f : 0f, dt * 2.6f);
            _group.alpha = _shown;
            for (int seat = 0; seat < _parts.Length; seat++)
            {
                if (_parts[seat] != null)
                {
                    Show(_parts[seat], bout.Left(seat), bout.HasWon(seat), bout.IsOver && !bout.HasWon(seat), dt);
                }
            }

            foreach (Bar bar in _bars)
            {
                if (bar.Picture != null)
                {
                    bool won = bout.Winner == bar.Of, lost = bout.IsOver && !won;
                    bar.Picture.Show(lost ? 0.35f : 1f, bar.Color, won ? 1f : 0.5f, dt);
                    if (bar.Edge != null)
                    {
                        InkUi.Fade(bar.Edge, lost ? 0.15f : won ? 1f : 0.75f);
                    }
                }

                // They come in from both sides.
                bar.Root.anchoredPosition = bar.At + bar.From * ((1f - InkUi.Out(_shown)) * 260f);
            }

            if (_prize != null)
            {
                // Nobody's, until it is somebody's.
                _prize.Show(1f, bout.King >= 0 ? _colors[bout.King] : InkUi.Gold, bout.IsOver ? 1f : 0.5f, dt);
            }
        }

        void Show(Part part, float left, bool won, bool lost, float dt)
        {
            part.State.SetFraction(Mathf.Clamp01(left));
            part.State.Tick(dt);
            bool down = lost || !won && left <= 0f;
            part.Ghost.fillAmount = part.State.ChipFraction;
            part.Life.fillAmount = part.Shine.fillAmount = part.Flash.fillAmount = part.State.CurrentFraction;
            InkUi.Fade(part.Ghost, 0.78f);
            InkUi.Fade(part.Shine, 0.7f);
            InkUi.Fade(part.Flash, part.State.FlashAlpha);
            InkUi.Fade(part.Light, down ? 0.05f : won ? 0.9f : 0.45f);
            InkUi.Fade(part.Mask, down ? 0.4f : 1f);
            part.Mask.sprite = down ? _glyphs.Fall : part.State.CurrentFraction < 0.3f && !won ? _glyphs.Take : _glyphs.Guard;
        }
    }
}
