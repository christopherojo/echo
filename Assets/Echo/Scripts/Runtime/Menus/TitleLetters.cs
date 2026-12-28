using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// The game's name on the title screen. It stands there broken and mended; its two echoes, in the colours the two players
    /// wear, come out from behind it and keep drifting, and a twig grows to either side.
    /// </summary>
    public sealed class TitleLetters : MonoBehaviour
    {
        const float Width = 690f;
        const float High = 195f;
        const float Apart = 16f;
        const float ComeTime = 1.6f;

        readonly Image[] _echoes = new Image[2];
        readonly Image[] _twigs = new Image[2];
        Image _name;
        float _time;

        public static TitleLetters Create(Transform column, float height)
        {
            EchoGlyphs glyphs = EchoGlyphs.Load();
            TitleLetters letters = InkUi.Child<TitleLetters>("Echo", column);
            letters.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            Transform at = letters.transform;
            Color dark = InkUi.Night;
            dark.a = 0.75f;
            // The words below stand in the same dark.
            InkUi.Picture("Dark", at, glyphs.Glow, dark, 0f, -190f, 1500f, 1150f);
            InkUi.Picture("Light", at, glyphs.Glow, new Color(1f, 0.72f, 0.3f, 0.2f), 0f, 40f, 1050f, 420f);
            for (int i = 0; i < 2; i++)
            {
                letters._echoes[i] = InkUi.Picture("Echo", at, glyphs.TitleEcho, Color.white, 0f, 0f, Width, High);
            }

            letters._name = InkUi.Picture("Name", at, glyphs.Title, InkUi.Cream, 0f, 45f, Width, High);
            for (int i = 0; i < 2; i++)
            {
                float hand = i == 0 ? -1f : 1f;
                Image twig = InkUi.Picture("Twig", at, glyphs.Twig, InkUi.Gold, hand * 190f, -88f, 360f, 90f);
                twig.type = Image.Type.Filled;
                twig.fillMethod = Image.FillMethod.Horizontal;
                // The drawing's blossom end points outwards.
                twig.fillOrigin = (int)Image.OriginHorizontal.Right;
                twig.transform.localScale = new Vector3(-hand, 1f, 1f);
                letters._twigs[i] = twig;
            }

            letters.Show();
            return letters;
        }

        /// <summary>It stands there as the other one does, and goes on from there.</summary>
        public void GoOnFrom(TitleLetters other)
        {
            _time = other._time;
            Show();
        }

        void Update()
        {
            _time += Time.unscaledDeltaTime;
            Show();
        }

        void Show()
        {
            float here = InkUi.InOut(InkUi.Part(_time, 0.1f, 0.7f));
            InkUi.Fade(_name, here);
            float come = InkUi.Out(InkUi.Part(_time, 0.6f, ComeTime));
            for (int i = 0; i < 2; i++)
            {
                float hand = i == 0 ? -1f : 1f;
                float drift = Mathf.Sin(_time * 0.7f + i * 2.4f);
                Color color = CloakColours.For(i);
                color.a = come * (0.68f + 0.12f * drift);
                _echoes[i].color = color;
                _echoes[i].rectTransform.anchoredPosition = new Vector2(
                    hand * Apart * come * (1f + 0.35f * drift),
                    45f + hand * 8f * come * (1f + 0.4f * Mathf.Cos(_time * 0.53f + i)));
                _twigs[i].fillAmount = InkUi.InOut(InkUi.Part(_time, 0.9f, 1.1f));
            }
        }
    }
}
