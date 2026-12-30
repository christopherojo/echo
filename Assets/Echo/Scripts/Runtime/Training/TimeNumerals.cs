using Echo.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Training
{
    /// <summary>A time in the drawn numerals: the seconds large, a point, and the tenths smaller. Or only a whole number.</summary>
    public sealed class TimeNumerals
    {
        const float TenthSize = 0.62f, Step = 0.535f;

        readonly RectTransform _root;
        readonly NumeralGraphic _whole;
        readonly NumeralGraphic _tenth;
        readonly Image _point;
        readonly float _height;

        /// <param name="height">Of the large ones.</param>
        public TimeNumerals(Transform parent, string name, float height)
        {
            _height = height;
            EchoGlyphs glyphs = EchoGlyphs.Load();
            _root = InkUi.Child<RectTransform>(name, parent);
            InkUi.Place(_root, 0f, 0f, 0f, 0f);
            _whole = Number("Whole", glyphs, 1f, height);
            _tenth = Number("Tenth", glyphs, 0f, height * TenthSize);
            _point = InkUi.Picture("Point", _root, glyphs.Diamond, Color.white, 0f, 0f, height * 0.2f, height * 0.2f);
            Hide();
        }

        public RectTransform Root => _root;

        public bool IsShown => _root.gameObject.activeSelf;

        NumeralGraphic Number(string name, EchoGlyphs glyphs, float pivot, float height)
        {
            NumeralGraphic number = InkUi.Child<NumeralGraphic>(name, _root);
            InkUi.Place(number, 0f, 0f, 10f, height);
            number.Init(glyphs.Numerals, pivot);
            return number;
        }

        public void ShowTime(float seconds, Color color)
        {
            // Never better than it was: what is left over is dropped.
            int tenths = Mathf.FloorToInt(Mathf.Max(0f, seconds) * 10f + 0.001f);
            Show(tenths / 10, tenths % 10, color);
        }

        public void ShowNumber(int number, Color color) => Show(number, null, color);

        void Show(int whole, int? tenth, Color color)
        {
            _root.gameObject.SetActive(true);
            _whole.Value = whole;
            _whole.color = color;
            _tenth.enabled = _point.enabled = tenth.HasValue;
            float wide = NumeralGraphic.Digits(whole) * Step * _height;
            float after = tenth.HasValue ? _height * (0.24f + Step * TenthSize) : 0f;
            // The whole of it in the middle.
            float x = (wide - after) * 0.5f;
            _whole.rectTransform.anchoredPosition = new Vector2(x, 0f);
            if (tenth.HasValue)
            {
                _tenth.Value = tenth.Value;
                _tenth.color = _point.color = color;
                _point.rectTransform.anchoredPosition = new Vector2(x + _height * 0.12f, -_height * 0.36f);
                _tenth.rectTransform.anchoredPosition = new Vector2(x + _height * 0.24f, -_height * (1f - TenthSize) * 0.5f);
            }
        }

        public void Hide() => _root.gameObject.SetActive(false);
    }
}
