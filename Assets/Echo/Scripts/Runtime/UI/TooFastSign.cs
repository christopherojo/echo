using Echo.Audio;
using Echo.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// Beside a player who strikes faster than the sword can (N391): a red hourglass in a ring that runs down. It comes with the press
    /// that was too soon, shakes with every further one, and turns gold when the sword takes a press again. In lessons and fights alike,
    /// for each player by themselves.
    /// </summary>
    public sealed class TooFastSign : MonoBehaviour
    {
        const float Size = 104f, Beside = 96f, Margin = 74f, High = 1.25f;

        /// <summary>Another player this near on one side of the screen, and it hangs on the other.</summary>
        const float Room = 190f;

        static readonly Color Red = new Color(1f, 0.33f, 0.2f);

        readonly TooFastState _state = new TooFastState();
        PlayerController _player;
        Canvas _canvas;
        CanvasGroup _group;
        RectTransform _place;
        Image _glow, _ring, _glass, _under;
        PenText _name;
        int _seen;
        float _side = 1f, _turn;

        public TooFastState State => _state;

        public static TooFastSign Attach(PlayerController player)
        {
            TooFastSign sign = player.gameObject.AddComponent<TooFastSign>();
            sign._player = player;
            sign._seen = player.TooSoon;
            return sign;
        }

        void Build()
        {
            var root = new GameObject("Too Fast");
            root.transform.SetParent(transform, false);
            _canvas = InkUi.Screen(root, 43);
            RectTransform sign = InkUi.Child<RectTransform>("Sign", root.transform);
            _place = InkUi.Place(sign, 0f, 0f, 0f, 0f);
            _place.anchorMin = _place.anchorMax = Vector2.zero;
            _group = sign.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            EchoGlyphs glyphs = EchoGlyphs.Load();
            Color night = InkUi.Night, faint = InkUi.Cream;
            night.a = 0.8f;
            faint.a = 0.2f;
            _glow = InkUi.Picture("Glow", sign, glyphs.Glow, Red, 0f, 0f, Size * 2.3f, Size * 2.3f);
            InkUi.Picture("Blot", sign, glyphs.Blot, night, 0f, 0f, Size * 1.12f, Size * 1.12f);
            InkUi.Picture("Rest", sign, glyphs.Ring, faint, 0f, 0f, Size * 0.86f, Size * 0.86f);
            _ring = InkUi.Picture("Wait", sign, glyphs.Ring, Red, 0f, 0f, Size * 0.86f, Size * 0.86f);
            _ring.type = Image.Type.Filled;
            _ring.fillMethod = Image.FillMethod.Radial360;
            _ring.fillOrigin = (int)Image.Origin360.Top;
            _ring.fillClockwise = false;
            _glass = InkUi.Picture("Hourglass", sign, glyphs.TooFast, Red, 0f, 0f, Size * 0.5f, Size * 0.5f);
            // The way is often paler than the letters: a dark pull of the brush lies under them.
            _under = InkUi.Picture("Stroke", sign, glyphs.Stroke, night, 0f, -Size * 0.7f, 176f, 46f);
            _name = SymbolNames.Write(sign, "Too fast", InkUi.Cream, 0f, -Size * 0.7f, 200f, 30);
        }

        void LateUpdate()
        {
            int soon = _player.TooSoon;
            float wait = _player.UntilPress;
            if (soon != _seen)
            {
                _seen = soon;
                if (_canvas == null)
                {
                    Build();
                }

                if (!_state.IsOn)
                {
                    _side = 0f;
                    _turn = 0f;
                    _name.enabled = _under.enabled = SymbolNames.Shown;
                }

                _state.Press(wait);
                SoundPlayer.PlayCue(lib => lib.TooFast, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.09f, worldPos: transform.position);
            }

            if (_canvas == null)
            {
                return;
            }

            _state.Tick(Time.deltaTime, wait);
            if (_player.IsDead)
            {
                _state.Clear();
            }

            bool shows = _state.Alpha > 0f && Stand();
            if (_canvas.enabled != shows)
            {
                _canvas.enabled = shows;
            }

            if (shows)
            {
                Draw();
            }
        }

        void Draw()
        {
            _group.alpha = _state.Alpha;
            float shake = _state.Shake;
            float swell = 1f + 0.3f * shake * shake + 0.05f * Mathf.Min(_state.InARow - 1, 4);
            _place.anchoredPosition += new Vector2(Mathf.Sin(Time.time * 75f) * 9f * shake, 0f);
            _place.localScale = Vector3.one * (swell * Mathf.Lerp(0.8f, 1f, _state.Alpha));

            // The glass is turned over when the sand has run through.
            _turn = Mathf.MoveTowards(_turn, _state.IsReady ? 1f : 0f, Time.deltaTime * 5f);
            _glass.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f * InkUi.InOut(_turn));
            Color color = _state.IsReady ? InkUi.Gold : Color.Lerp(Red, Color.white, 0.55f * shake);
            _glass.color = _ring.color = color;
            _ring.fillAmount = _state.IsReady ? 1f : _state.Left;
            color.a = _state.IsReady ? 0.5f : 0.3f + 0.35f * shake;
            _glow.color = color;
        }

        /// <summary>Puts it beside its player on the screen, away from the others. False when that is behind the camera.</summary>
        bool Stand()
        {
            Camera view = Camera.main;
            if (view == null)
            {
                return false;
            }

            Vector3 at = view.WorldToScreenPoint(transform.position + Vector3.up * High);
            if (at.z <= 0f)
            {
                return false;
            }

            float scale = Mathf.Max(0.01f, _canvas.scaleFactor);
            float wide = Screen.width / scale;
            float x = at.x / scale, y = at.y / scale;
            if (_side == 0f)
            {
                _side = x > wide - Beside - Margin || CrowdedRight(view, at.x / scale, scale) ? -1f : 1f;
            }

            _place.anchoredPosition = new Vector2(Mathf.Clamp(x + _side * Beside, Margin, Mathf.Max(Margin, wide - Margin)), Mathf.Clamp(y, Margin * 1.6f, Mathf.Max(Margin * 1.6f, Screen.height / scale - Margin)));
            return true;
        }

        bool CrowdedRight(Camera view, float x, float scale)
        {
            if (_player.Party == null)
            {
                return false;
            }

            foreach (PlayerController other in _player.Party)
            {
                if (other == null || other == _player)
                {
                    continue;
                }

                float away = view.WorldToScreenPoint(other.transform.position + Vector3.up * High).x / scale - x;
                if (away > 0f && away < Room)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
