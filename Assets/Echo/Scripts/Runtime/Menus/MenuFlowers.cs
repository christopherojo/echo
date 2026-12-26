using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.Menus
{
    /// <summary>
    /// The blossoms beside a line of a menu. One in gold before it while there is one mark for everybody; with two players the
    /// first has theirs before the line and the second behind it, each in the colour of their cloak, and so is the light behind it.
    /// </summary>
    public sealed class MenuFlowers
    {
        const float Change = 7f;

        readonly OpeningBlossom[] _flowers = new OpeningBlossom[MenuPair.Players];
        readonly float[] _open = new float[MenuPair.Players];

        public MenuFlowers(Transform line, float size)
        {
            for (int i = 0; i < _flowers.Length; i++)
            {
                _flowers[i] = OpeningBlossom.Create(line, EchoGlyphs.Load(), 0f, 0f, size);
            }
        }

        /// <summary>How far the line is lit: as far as the flower that is open furthest.</summary>
        public float Lit { get; private set; }

        /// <summary>Whether that player's flower is out or coming out.</summary>
        public static bool IsHere(int player, int who, bool chosen) => who == MenuPair.Everybody ? player == 0 && chosen : (who >> player & 1) == 1;

        /// <param name="who">As in <see cref="IMenuMark.Mark"/>.</param>
        /// <param name="chosen">Whether the menu's one mark is here; asked only while there is one for everybody.</param>
        public void Tick(int who, bool chosen, float deltaTime)
        {
            Lit = 0f;
            for (int i = 0; i < _flowers.Length; i++)
            {
                _open[i] = Mathf.MoveTowards(_open[i], IsHere(i, who, chosen) ? 1f : 0f, deltaTime * Change);
                _flowers[i].Open(_open[i]);
                if (_open[i] > 0f)
                {
                    if (who == MenuPair.Everybody)
                    {
                        _flowers[i].PaintGold();
                    }
                    else
                    {
                        _flowers[i].Paint(ColourOf(i), CloakColours.For(i));
                    }
                }

                Lit = Mathf.Max(Lit, _open[i]);
            }
        }

        /// <summary>A little lighter than the cloak, to be seen on the ink.</summary>
        public static Color ColourOf(int player) => Color.Lerp(CloakColours.For(player), InkUi.Cream, 0.18f);

        /// <param name="before">Where the first one is, from the middle of the line.</param>
        public void Place(float before, float behind)
        {
            ((RectTransform)_flowers[0].transform).anchoredPosition = new Vector2(before, 0f);
            ((RectTransform)_flowers[1].transform).anchoredPosition = new Vector2(behind, 0f);
        }
    }
}
