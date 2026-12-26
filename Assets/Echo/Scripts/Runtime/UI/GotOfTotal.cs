using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>"3 / 7" in the drawn numerals, around its middle.</summary>
    public sealed class GotOfTotal : MonoBehaviour
    {
        NumeralGraphic _got;

        public int Got
        {
            get => _got.Value;
            set => _got.Value = value;
        }

        /// <summary>How wide it gets at that height.</summary>
        public static float Width(int got, int total, float high) => (NumeralGraphic.Digits(got) + NumeralGraphic.Digits(total) + 1f) * high * 0.54f;

        public static GotOfTotal Create(Transform parent, int got, int total, Color color, float x, float y, float high)
        {
            EchoGlyphs glyphs = EchoGlyphs.Load();
            GotOfTotal count = InkUi.Child<GotOfTotal>("Got Of Total", parent);
            InkUi.Place(count, x, y, 0f, 0f);
            float digit = high * 0.54f;
            float left = -Width(got, total, high) * 0.5f;
            float slash = left + (NumeralGraphic.Digits(got) + 0.5f) * digit;
            count._got = Number(count.transform, glyphs, got, 1f, color, slash - digit * 0.5f, high);
            Image line = InkUi.Picture("Slash", count.transform, glyphs.Stroke, color, slash, 0f, high * 0.86f, high * 0.12f);
            line.transform.localRotation = Quaternion.Euler(0f, 0f, 66f);
            Number(count.transform, glyphs, total, 0f, color, slash + digit * 0.5f, high);
            return count;
        }

        static NumeralGraphic Number(Transform at, EchoGlyphs glyphs, int value, float pivot, Color color, float x, float high)
        {
            NumeralGraphic number = InkUi.Child<NumeralGraphic>("Number", at);
            InkUi.Place(number, x, 0f, 10f, high);
            number.Init(glyphs.Numerals, pivot);
            number.color = color;
            number.Value = value;
            return number;
        }
    }
}
