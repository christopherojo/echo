using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// A sentence as a picture: something drawn on a patch of dark brushwork and an arrow that points to where it is.
    /// It comes and goes softly. One per thing to say; it is cheap to leave standing around empty.
    /// </summary>
    public sealed class GlyphSign : MonoBehaviour
    {
        const float Size = 128f;

        /// <summary>From the top edge to its middle: clear of the party level above it, whose blot ends at 141.</summary>
        public const float UnderTheLevel = 212f;

        CanvasGroup _group;
        Image _picture;
        Image _arrow;
        Image _glow;
        float _angle;
        float _time;
        bool _wanted;

        /// <summary>What it shows; null while it is gone or going.</summary>
        public Sprite Shown => _wanted ? _picture.sprite : null;

        /// <summary>At the top of the screen, <paramref name="below"/> its edge, on a canvas of its own.</summary>
        public static GlyphSign Create(Transform parent, string name, float below)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            InkUi.Screen(root, 46);
            GlyphSign sign = InkUi.Child<GlyphSign>("Sign", root.transform);
            RectTransform place = InkUi.Place(sign, 0f, 0f, Size, Size);
            place.anchorMin = place.anchorMax = new Vector2(0.5f, 1f);
            place.anchoredPosition = new Vector2(0f, -below);
            EchoGlyphs glyphs = EchoGlyphs.Load();
            sign._group = sign.gameObject.AddComponent<CanvasGroup>();
            sign._group.alpha = 0f;
            sign._group.blocksRaycasts = false;
            Color night = InkUi.Night;
            night.a = 0.78f;
            sign._glow = InkUi.Picture("Glow", sign.transform, glyphs.Glow, Color.clear, 0f, 0f, Size * 2.4f, Size * 2.4f);
            InkUi.Picture("Blot", sign.transform, glyphs.Blot, night, 0f, 0f, Size, Size);
            sign._picture = InkUi.Picture("Picture", sign.transform, null, Color.white, 0f, 0f, Size * 0.6f, Size * 0.6f);
            sign._arrow = InkUi.Picture("Arrow", sign.transform, glyphs.Arrow, InkUi.Cream, 0f, 0f, Size * 0.42f, Size * 0.42f);
            return sign;
        }

        /// <param name="angle">Where the arrow points, 0 = right, 90 = up. Null: no arrow.</param>
        public void Show(Sprite picture, Color color, float? angle)
        {
            if (!_wanted && angle.HasValue)
            {
                _angle = angle.Value;
            }

            _wanted = true;
            _picture.sprite = picture;
            _picture.enabled = picture != null;
            _picture.color = Color.Lerp(color, Color.white, 0.12f);
            Color light = color;
            light.a = 0.3f;
            _glow.color = light;
            _arrow.gameObject.SetActive(angle.HasValue);
            if (angle.HasValue)
            {
                _angle = Mathf.LerpAngle(_angle, angle.Value, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
            }
        }

        public void Hide() => _wanted = false;

        /// <summary>The way on the screen from one place in the world to another, as the arrow wants it.</summary>
        public static float Angle(Camera camera, Vector3 from, Vector3 to)
        {
            Vector3 way = camera != null ? Quaternion.Inverse(camera.transform.rotation) * (to - from) : new Vector3(to.x - from.x, to.z - from.z);
            // On the ground "further away" is up the screen, as the camera looks down at it.
            return Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
        }

        void Update()
        {
            _group.alpha = Mathf.MoveTowards(_group.alpha, _wanted ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            if (_group.alpha <= 0f)
            {
                return;
            }

            _time += Time.unscaledDeltaTime;
            float beat = 0.5f + 0.5f * Mathf.Sin(_time * 5f);
            transform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, InkUi.Out(_group.alpha));
            _picture.transform.localScale = Vector3.one * (1f + 0.04f * beat);
            var way = new Vector2(Mathf.Cos(_angle * Mathf.Deg2Rad), Mathf.Sin(_angle * Mathf.Deg2Rad));
            RectTransform arrow = _arrow.rectTransform;
            arrow.anchoredPosition = way * (Size * (0.74f + 0.07f * beat));
            arrow.localRotation = Quaternion.Euler(0f, 0f, _angle);
        }
    }
}
