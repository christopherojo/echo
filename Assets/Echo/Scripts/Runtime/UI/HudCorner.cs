using Echo.Session;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// A player's own corner of the screen: player 1's at the top left, player 2's the same seen in a mirror. Three and four have
    /// the corners below them, with everything counted from the bottom edge upwards.
    /// </summary>
    public readonly struct HudCorner
    {
        readonly RectTransform _root;
        readonly float _side;
        readonly float _way;

        public HudCorner(Transform parent, int player, string name)
        {
            bool left = player % 2 == 0;
            _side = left ? 1f : -1f;
            _way = IsBelow(player) ? 1f : -1f;
            _root = InkUi.Child<RectTransform>(name, parent);
            _root.anchorMin = _root.anchorMax = new Vector2(left ? 0f : 1f, IsBelow(player) ? 0f : 1f);
            _root.anchoredPosition = Vector2.zero;
            _root.sizeDelta = Vector2.zero;
        }

        public RectTransform Root => _root;

        /// <summary>Whether this player's corner is at the bottom of the screen.</summary>
        public static bool IsBelow(int player) => player % 4 > 1;

        /// <summary>From the corner inwards, as a place on the canvas; "down" is away from the edge the corner is at.</summary>
        public Vector2 At(float inwards, float down) => new Vector2(inwards * _side, down * _way);

        /// <summary>A picture; its left is the screen's edge for both, unless it is something to read.</summary>
        public Image Picture(string name, Sprite sprite, Color color, float inwards, float down, float width, float height, bool mirrored = false)
        {
            Image image = InkUi.Picture(name, _root, sprite, color, inwards * _side, down * _way, width, height);
            image.transform.localScale = new Vector3(mirrored ? _side : 1f, 1f, 1f);
            return image;
        }

        public NumeralGraphic Number(string name, Color color, float inwards, float down, float height)
        {
            NumeralGraphic number = InkUi.Child<NumeralGraphic>(name, _root);
            InkUi.Place(number, inwards * _side, down * _way, 10f, height);
            number.Init(EchoGlyphs.Load().Numerals, 0.5f);
            number.color = color;
            return number;
        }

        /// <summary>Whether to draw a pad's buttons for this player: what they used last, of what is theirs.</summary>
        public static bool OnPad(PlayerInputSource input) => LastInput.OnPad(input?.Devices);

        /// <summary>The same, and of which make their pad is.</summary>
        public static PadInHand InHand(PlayerInputSource input) => LastInput.InHand(input?.Devices);
    }
}
