using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>A pear blossom that opens petal by petal: the mark of the better side of a row.</summary>
    public sealed class OpeningBlossom : MonoBehaviour
    {
        const int Petals = 5;

        /// <summary>The warm light behind the gold one.</summary>
        static readonly Color GoldGlow = new Color(1f, 0.72f, 0.3f);

        readonly Image[] _petals = new Image[Petals];
        Image _glow;
        Image _heart;
        float _size;

        public static OpeningBlossom Create(Transform parent, EchoGlyphs glyphs, float x, float y, float size)
        {
            OpeningBlossom blossom = InkUi.Child<OpeningBlossom>("Blossom", parent);
            InkUi.Place(blossom, x, y, size, size);
            blossom._size = size;
            blossom._glow = InkUi.Picture("Glow", blossom.transform, glyphs.Glow, new Color(GoldGlow.r, GoldGlow.g, GoldGlow.b, 0f), 0f, 0f, size * 2.6f, size * 2.6f);
            for (int i = 0; i < Petals; i++)
            {
                blossom._petals[i] = InkUi.Picture("Petal", blossom.transform, glyphs.Petal, InkUi.Gold, 0f, 0f, size, size);
            }

            blossom._heart = InkUi.Picture("Heart", blossom.transform, glyphs.Heart, new Color(0.55f, 0.24f, 0.1f), 0f, 0f, size * 0.42f, size * 0.42f);
            blossom.Open(0f);
            return blossom;
        }

        /// <summary>Petals of another colour than gold, and the light behind them.</summary>
        public void Paint(Color petals, Color glow)
        {
            foreach (Image petal in _petals)
            {
                petals.a = petal.color.a;
                petal.color = petals;
            }

            glow.a = _glow.color.a;
            _glow.color = glow;
        }

        /// <summary>Gold again, as it was made.</summary>
        public void PaintGold() => Paint(InkUi.Gold, GoldGlow);

        /// <param name="t">0 closed and unseen, 1 open.</param>
        public void Open(float t)
        {
            bool any = t > 0f;
            if (gameObject.activeSelf != any)
            {
                gameObject.SetActive(any);
            }

            if (!any)
            {
                return;
            }

            for (int i = 0; i < Petals; i++)
            {
                float open = InkUi.OutBack(InkUi.Part(t, i * 0.09f, 0.6f));
                Transform petal = _petals[i].transform;
                petal.localRotation = Quaternion.Euler(0f, 0f, -72f * i * Mathf.Lerp(0.35f, 1f, open) + 14f);
                petal.localScale = new Vector3(open * Mathf.Lerp(0.5f, 1f, open), open, 1f);
            }

            float light = InkUi.Part(t, 0.3f, 0.3f);
            InkUi.Fade(_glow, light * Mathf.Lerp(0.75f, 0.32f, InkUi.Part(t, 0.6f, 0.4f)));
            _heart.transform.localScale = Vector3.one * InkUi.OutBack(InkUi.Part(t, 0.45f, 0.5f));
        }
    }
}
