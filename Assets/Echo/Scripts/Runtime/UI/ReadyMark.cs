using Echo.Session;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// A player's own button as a picture: it breathes until it is pressed, then their seal is stamped over it. A ring round
    /// it fills while it is held, where holding means something.
    /// </summary>
    public sealed class ReadyMark : MonoBehaviour
    {
        EchoGlyphs _glyphs;
        CanvasGroup _group;
        Image _blot;
        Image _glow;
        Image _ring;
        Image _hold;
        Image _button;
        Image _seal;
        float _size;
        float _time;
        float _ready;
        float _flare;
        float _shown;
        float _here = 1f;
        bool _wasReady;

        public static ReadyMark Create(Transform parent, Color color, float x, float y, float size)
        {
            ReadyMark mark = InkUi.Child<ReadyMark>("Ready Mark", parent);
            InkUi.Place(mark, x, y, size, size);
            mark.Build(EchoGlyphs.Load(), color, size);
            return mark;
        }

        void Build(EchoGlyphs glyphs, Color color, float size)
        {
            _glyphs = glyphs;
            _size = size;
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _glow = InkUi.Picture("Glow", transform, glyphs.Glow, color, 0f, 0f, size * 2.7f, size * 2.7f);
            _blot = InkUi.Picture("Blot", transform, glyphs.Blot, InkUi.Night, 0f, 0f, size * 1.2f, size * 1.2f);
            _ring = InkUi.Picture("Ring", transform, glyphs.Ring, Color.Lerp(InkUi.Cream, color, 0.35f), 0f, 0f, size, size);
            _hold = InkUi.Picture("Hold", transform, glyphs.Ring, color, 0f, 0f, size * 1.12f, size * 1.12f);
            _hold.type = Image.Type.Filled;
            _hold.fillMethod = Image.FillMethod.Radial360;
            _hold.fillOrigin = (int)Image.Origin360.Top;
            _hold.fillAmount = 0f;
            _button = InkUi.Picture("Button", transform, glyphs.PadSouth, Color.Lerp(InkUi.Cream, color, 0.2f), 0f, 0f, size * 0.6f, size * 0.6f);
            _seal = InkUi.Picture("Seal", transform, glyphs.Seal, Color.Lerp(color, Color.white, 0.18f), 0f, 0f, size * 1.36f, size * 1.36f);
            InkUi.Fade(_blot, 0.72f);
            Show(0f, 0f, false, true, false, 0f);
        }

        /// <param name="visible">How much of it is there, for pages that bring it in.</param>
        /// <param name="here">Whether the player has anything to press.</param>
        /// <param name="onPad">Whether it is a pad's button, and what that looks like.</param>
        /// <param name="hold">How full the ring is.</param>
        public void Show(float deltaTime, float visible, bool ready, bool here, PadInHand onPad, float hold)
        {
            _time += deltaTime;
            if (ready && !_wasReady)
            {
                _flare = 1f;
            }

            _wasReady = ready;
            _flare = Mathf.MoveTowards(_flare, 0f, deltaTime * 1.6f);
            _ready = Mathf.MoveTowards(_ready, ready ? 1f : 0f, deltaTime * (ready ? 5.5f : 7f));
            _here = Mathf.MoveTowards(_here, here ? 1f : 0f, deltaTime * 4f);
            _shown = visible;
            _group.alpha = _shown * Mathf.Lerp(0.22f, 1f, _here);

            Sprite button = _glyphs.YesOf(onPad);
            if (_button.sprite != button)
            {
                _button.sprite = button;
                _button.enabled = button != null;
                _button.rectTransform.sizeDelta = onPad ? new Vector2(_size * 0.6f, _size * 0.6f) : new Vector2(_size * 0.86f, _size * 0.43f);
            }

            float breath = 0.5f + 0.5f * Mathf.Sin(_time * 4.2f);
            float asked = (1f - _ready) * _here;
            _button.transform.localScale = Vector3.one * (Mathf.Lerp(1f, 0.6f, _ready) * (1f + 0.07f * breath * asked) * (1f - 0.12f * hold));
            InkUi.Fade(_button, 1f - _ready);
            InkUi.Fade(_ring, Mathf.Lerp(0.35f + 0.45f * breath * asked, 0f, _ready));
            _ring.transform.localScale = Vector3.one * (1f + 0.035f * breath * asked);
            _hold.fillAmount = hold;
            _blot.transform.localScale = Vector3.one * Mathf.Lerp(1f, 1.12f, _ready);
            // Stamped: it comes from close up, hits, and the light goes out from it.
            _seal.transform.localScale = Vector3.one * Mathf.LerpUnclamped(1.75f, 1f, InkUi.OutBack(_ready));
            InkUi.Fade(_seal, Mathf.Clamp01(_ready * 1.6f));
            InkUi.Fade(_glow, Mathf.Clamp01(0.13f * breath * asked + 0.42f * _ready + 0.5f * _flare));
            _glow.transform.localScale = Vector3.one * (1f + 0.5f * _flare);
        }
    }
}
