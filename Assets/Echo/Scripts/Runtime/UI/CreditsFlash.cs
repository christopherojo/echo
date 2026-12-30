using Echo.Session;
using Echo.Story;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>One picture beside the credits: it comes with a soft light, drifts slowly outwards and goes. The two in it wear what the two in front of it chose.</summary>
    public sealed class CreditsFlash : MonoBehaviour
    {
        const float Comes = 0.4f;
        const float Goes = 1f;
        const float LightComes = 0.2f;
        const float LightGoes = 1.3f;

        /// <summary>Its light at the brightest.</summary>
        const float Light = 0.32f;

        /// <summary>As on the story pages: how much of a colour a white cloth takes.</summary>
        const float Cloth = 0.72f;

        /// <summary>Pixels it goes outwards in a second.</summary>
        const float Drift = 5f;

        readonly StoryCut[] _cuts = new StoryCut[3];
        RectTransform _place;
        Image _light;
        Vector2 _at;
        int _side;
        float _stay;
        float _time;

        /// <summary>True once it has faded away.</summary>
        public bool IsOver => _time >= _stay;

        /// <param name="picture">The picture, and the cloth of the two (white, or null).</param>
        /// <param name="side">Where it drifts: -1, 0 or 1.</param>
        /// <param name="stay">How long it is there (s); infinity: it remains.</param>
        /// <param name="left">Who may be in it, as <see cref="Capital.WhoIsLeft.Only"/>.</param>
        public static CreditsFlash Create(Transform parent, Texture2D[] picture, Material material, Vector2 at, float width, int side, float stay, int left)
        {
            CreditsFlash flash = InkUi.Child<CreditsFlash>("Picture", parent);
            float height = width * picture[0].height / picture[0].width;
            flash._place = InkUi.Place(flash, at.x, at.y, width, height);
            flash._at = at;
            flash._side = side;
            flash._stay = stay;
            var box = new Rect(-width * 0.5f, -height * 0.5f, width, height);
            Vector2[] shape = { box.min, new Vector2(box.xMax, box.yMin), box.max, new Vector2(box.xMin, box.yMax) };
            int[] cast = Story.StoryCast.Of(Story.StoryCast.Usual, left, 0);
            for (int i = 0; i < flash._cuts.Length; i++)
            {
                if (picture[i] == null || (i > 0 && material == null))
                {
                    continue;
                }

                StoryCut cut = InkUi.Child<StoryCut>(i == 0 ? "Paint" : "Cloth", flash.transform);
                InkUi.Stretch(cut);
                cut.Init(shape, box, picture[i], i > 0, material);
                cut.color = i > 0 ? Dyed(CloakColours.For(cast[i - 1] >= 0 ? cast[i - 1] : i - 1)) : Color.white;
                flash._cuts[i] = cut;
            }

            flash._light = InkUi.Picture("Light", flash.transform, EchoGlyphs.Load().Glow, InkUi.Cream, 0f, 0f, width * 1.5f, height * 1.7f);
            flash.Tick(0f);
            return flash;
        }

        /// <summary>The story shader takes light to the power of 0.8 (reel.py wrote the cloth for that), so the colour goes the other way first.</summary>
        static Color Dyed(Color worn)
        {
            Color on = Color.Lerp(Color.white, worn, Cloth).linear;
            return new Color(Mathf.Pow(on.r, 1.25f), Mathf.Pow(on.g, 1.25f), Mathf.Pow(on.b, 1.25f)).gamma;
        }

        public void Tick(float deltaTime)
        {
            _time += deltaTime;
            float there = InkUi.InOut(InkUi.Part(_time, 0f, Comes)) * (1f - InkUi.InOut(InkUi.Part(_time, _stay - Goes, Goes)));
            foreach (StoryCut cut in _cuts)
            {
                if (cut != null)
                {
                    cut.Set(Vector3.forward, there, 1f);
                }
            }

            InkUi.Fade(_light, Light * InkUi.InOut(InkUi.Part(_time, 0f, LightComes)) * (1f - InkUi.InOut(InkUi.Part(_time, LightComes, LightGoes))));
            float along = Mathf.Min(_time, CreditsReel.LongestStay);
            _place.anchoredPosition = _at + new Vector2(_side * Drift * along, 0f);
            _place.localScale = Vector3.one * (1f + 0.007f * along);
        }
    }
}
