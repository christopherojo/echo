using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Tutorial
{
    /// <summary>
    /// A small picture that stands at a place in the world, or over somebody's head: the button for what is to be done there,
    /// pressed in the right rhythm, and under it how much of it is done. No words. Both devices are shown when both are played.
    /// </summary>
    public sealed class PlaceSign : MonoBehaviour
    {
        const float Button = 62f;
        const float Pip = 24f;
        const float Loop = 1.7f;
        const float Margin = 130f;
        const int MostPips = 4;

        /// <summary>Half as wide as the party's level at the top of the screen.</summary>
        const float LevelHalf = 80f;

        /// <summary>From one tap to the next of the light chain (s).</summary>
        const float ChainBeat = 0.38f;

        Canvas _canvas;
        CanvasGroup _group;
        RectTransform _place;
        Image _back;
        Image _glow;
        Image _picture;
        Image _arrow;
        readonly Image[] _buttons = new Image[4];
        readonly Image[] _rings = new Image[4];
        readonly Image[] _pips = new Image[MostPips];
        Image _between;
        SignAct? _shown;
        Vector3 _at;
        bool _keyboard;
        PadInHand _pad;
        int _filled;
        int _of;
        float _time;
        float _flash;
        bool _beats, _beat;
        int _stressed;
        Color? _called;

        /// <summary>What it shows; null while it is gone or going.</summary>
        public SignAct? Shown => _shown;

        /// <summary>The place it stands at.</summary>
        public Vector3 At => _at;

        /// <summary>How many of its marks are lit.</summary>
        public int Filled => _shown.HasValue ? _filled : 0;

        public static PlaceSign Create(Transform parent, string name)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            Canvas canvas = InkUi.Screen(root, 44);
            PlaceSign sign = InkUi.Child<PlaceSign>("Sign", root.transform);
            sign._canvas = canvas;
            sign.Build();
            return sign;
        }

        void Build()
        {
            EchoGlyphs glyphs = EchoGlyphs.Load();
            _place = InkUi.Place(this, 0f, 0f, 0f, 0f);
            _place.anchorMin = _place.anchorMax = Vector2.zero;
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            Color night = InkUi.Night;
            night.a = 0.68f;
            _back = InkUi.Picture("Back", transform, glyphs.Board, night, 0f, 0f, 200f, Button * 1.7f);
            _glow = InkUi.Picture("Glow", transform, glyphs.Glow, Color.clear, 0f, 0f, Button * 4f, Button * 3f);
            for (int i = 0; i < _buttons.Length; i++)
            {
                _rings[i] = InkUi.Picture("Ring", transform, glyphs.Ring, InkUi.Gold, 0f, 0f, Button * 1.34f, Button * 1.34f);
                _rings[i].type = Image.Type.Filled;
                _rings[i].fillMethod = Image.FillMethod.Radial360;
                _rings[i].fillOrigin = (int)Image.Origin360.Top;
                _buttons[i] = InkUi.Picture("Button", transform, null, InkUi.Cream, 0f, 0f, Button, Button);
            }

            Color faint = InkUi.Cream;
            faint.a = 0.45f;
            _between = InkUi.Picture("Between", transform, null, faint, 0f, 0f, 3f, Button * 0.9f);
            _picture = InkUi.Picture("Picture", transform, null, InkUi.Cream, 0f, 0f, Button * 1.2f, Button * 1.2f);
            _arrow = InkUi.Picture("Arrow", transform, glyphs.Arrow, InkUi.Cream, 0f, -Button * 1.15f, Button * 0.6f, Button * 0.6f);
            _arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            for (int i = 0; i < _pips.Length; i++)
            {
                _pips[i] = InkUi.Picture("Pip", transform, glyphs.Diamond, InkUi.Cream, 0f, 0f, Pip, Pip);
            }
        }

        /// <param name="at">In the world; the sign hangs over it.</param>
        /// <param name="filled">How many of <paramref name="of"/> marks are lit; 0 of 0 shows none.</param>
        public void Show(SignAct act, Vector3 at, bool keyboard, PadInHand pad, int filled = 0, int of = 0)
        {
            of = Mathf.Min(of, MostPips);
            if (_shown == act && filled > _filled)
            {
                _flash = 1f;
            }

            _at = at;
            _filled = filled;
            if (_shown == act && _keyboard == keyboard && _pad == pad && _of == of)
            {
                return;
            }

            if (_shown != act)
            {
                _time = 0f;
                _stressed = 0;
                _beats = false;
            }

            _shown = act;
            _keyboard = keyboard;
            _pad = pad;
            _of = of;
            Lay(act);
        }

        public void Hide()
        {
            _shown = null;
            _called = null;
        }

        /// <summary>Of a sign with two buttons, the one that matters now (1 or 2); 0 for both alike.</summary>
        public void Stress(int button) => _stressed = button;

        /// <summary>The buttons are pressed when told, not in a round of their own: true at the very moment it is right.</summary>
        public void Beat(bool now)
        {
            _beats = true;
            _beat = now;
        }

        /// <summary>Nobody tells it when: the buttons go in their own round again.</summary>
        public void GoRound() => _beats = false;

        /// <summary>It is this player's turn: the sign glows in their colour. Null for an ordinary sign.</summary>
        public void Call(Color? colour) => _called = colour;

        /// <summary>It is done: all its marks and a light, and the sign goes.</summary>
        public void Done()
        {
            if (_shown.HasValue)
            {
                _filled = _of;
                _flash = 1f;
                _shown = null;
            }
        }

        static bool Points(SignAct act) => act == SignAct.Life || act == SignAct.EchoBack;

        (Sprite First, Sprite Second) Keys(SignAct act, PadInHand pad)
        {
            EchoGlyphs glyphs = EchoGlyphs.Load();
            TutorialSigns more = TutorialSigns.Load();
            Sprite walk = pad ? more.PadStick : WalksAsUsual() ? more.KeysMove : glyphs.KeysArrows;
            Sprite light = glyphs.ButtonOf(GameButton.Attack, pad, PadOf);
            Sprite heavy = glyphs.ButtonOf(GameButton.HeavyAttack, pad, PadOf);
            return act switch
            {
                SignAct.Move => (walk, null),
                SignAct.Jump => (glyphs.ButtonOf(GameButton.Jump, pad, PadOf), null),
                SignAct.Light => (light, null),
                SignAct.TripleLight => (light, null),
                // Both need a direction: a roll without one goes straight on, a parry stops only what one looks at.
                SignAct.Roll => (walk, glyphs.ButtonOf(GameButton.Dodge, pad, PadOf)),
                SignAct.Parry => (walk, glyphs.ButtonOf(GameButton.Parry, pad, PadOf)),
                SignAct.Heavy => (heavy, null),
                SignAct.ChargedHeavy => (heavy, null),
                SignAct.EchoThenLight => (glyphs.ButtonOf(GameButton.Echo, pad, PadOf), light),
                SignAct.Drink => (glyphs.ButtonOf(GameButton.Heal, pad, PadOf), null),
                SignAct.Upgrade => (pad ? glyphs.PictureOf("<Gamepad>/dpad/down", pad.Make) : glyphs.KeyTab, null),
                _ => (null, null),
            };
        }

        static bool WalksAsUsual()
        {
            for (GameButton way = GameButton.Up; way <= GameButton.Right; way++)
            {
                if (OwnButtons.Current.At(ButtonPlan.Keys, way) != ButtonPlan.UsualAt(ButtonPlan.Keys, way))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Whose pad's buttons it shows: each player may have chosen their own.</summary>
        public int PadOf
        {
            get => _padOf;
            set
            {
                if (_padOf != value)
                {
                    _padOf = value;
                    OnButtonsChosen();
                }
            }
        }

        int _padOf;

        void OnEnable() => OwnButtons.Changed += OnButtonsChosen;

        void OnDisable() => OwnButtons.Changed -= OnButtonsChosen;

        void OnButtonsChosen()
        {
            if (_shown.HasValue)
            {
                Lay(_shown.Value);
            }
        }

        static Sprite Picture(SignAct act)
        {
            switch (act)
            {
                case SignAct.Roll:
                    return TutorialSigns.Load().Roll;
                case SignAct.Drink:
                    return TutorialSigns.Load().Flask;
                case SignAct.Life:
                    return TutorialSigns.Load().Life;
                case SignAct.Upgrade:
                    return EchoGlyphs.Load().Blossom;
                case SignAct.EchoBack:
                    Sprite[] moves = EchoGlyphs.Load().Moves;
                    int echo = (int)PlayerAbility.PlantedEcho;
                    return echo < moves.Length ? moves[echo] : null;
                default:
                    return null;
            }
        }

        /// <summary>
        /// The keys on the left, the pad's buttons on the right, the picture between them, or a stroke where there is none: nobody reads
        /// both as one row (N277). The whole of it in the middle; the marks below.
        /// </summary>
        void Lay(SignAct act)
        {
            _picture.sprite = Picture(act);
            _picture.enabled = _picture.sprite != null;
            Rect drawn = _picture.enabled ? _picture.sprite.rect : new Rect(0f, 0f, 1f, 1f);
            // Two figures and their way need more room than a flask.
            float high = Button * (act == SignAct.Roll ? 1.4f : 1.2f);
            _picture.rectTransform.sizeDelta = new Vector2(high * drawn.width / drawn.height, high);
            _between.enabled = !_picture.enabled && _keyboard && _pad;
            float x = 0f;
            float middle = 0f;
            for (int hand = 0; hand < 2; hand++)
            {
                bool pad = hand == 1;
                bool used = pad ? _pad : _keyboard;
                (Sprite first, Sprite second) = Keys(act, pad ? _pad : default);
                x = Put(_buttons[hand * 2], used ? first : null, x);
                x = Put(_buttons[hand * 2 + 1], used ? second : null, x);
                if (!pad && _picture.enabled)
                {
                    middle = x + _picture.rectTransform.sizeDelta.x * 0.5f;
                    x += _picture.rectTransform.sizeDelta.x + Gap;
                }
                else if (!pad && _between.enabled)
                {
                    middle = x + Apart * 0.5f;
                    x += Apart + Gap;
                }
            }

            float whole = x - Gap;
            _picture.rectTransform.anchoredPosition = _between.rectTransform.anchoredPosition = new Vector2(middle - whole * 0.5f, 0f);
            for (int i = 0; i < _buttons.Length; i++)
            {
                _buttons[i].rectTransform.anchoredPosition -= new Vector2(whole * 0.5f, 0f);
                _rings[i].rectTransform.anchoredPosition = _buttons[i].rectTransform.anchoredPosition;
                _rings[i].enabled = _buttons[i].enabled && act == SignAct.ChargedHeavy;
            }

            _back.rectTransform.sizeDelta = new Vector2(whole + 84f, _back.rectTransform.sizeDelta.y);
            _arrow.enabled = Points(act) && _arrow.sprite != null;
            for (int i = 0; i < _pips.Length; i++)
            {
                _pips[i].enabled = i < _of && _pips[i].sprite != null;
                _pips[i].rectTransform.anchoredPosition = new Vector2((i - (_of - 1) * 0.5f) * Pip * 1.25f, -Button * 0.98f);
            }
        }

        const float Gap = 12f;

        /// <summary>Between the keys and the pad's buttons, where there is no picture.</summary>
        const float Apart = 40f;

        static float Put(Image button, Sprite sprite, float x)
        {
            button.enabled = sprite != null;
            button.sprite = sprite;
            if (sprite == null)
            {
                return x;
            }

            float wide = Button * sprite.rect.width / sprite.rect.height;
            button.rectTransform.sizeDelta = new Vector2(wide, Button);
            button.rectTransform.anchoredPosition = new Vector2(x + wide * 0.5f, 0f);
            return x + wide + Gap;
        }

        void LateUpdate()
        {
            float delta = Time.unscaledDeltaTime;
            _flash = Mathf.MoveTowards(_flash, 0f, delta * 2.4f);
            bool there = _shown.HasValue || _flash > 0.35f;
            _group.alpha = Mathf.MoveTowards(_group.alpha, there ? 1f : 0f, delta * 5f);
            if (_group.alpha <= 0f)
            {
                return;
            }

            if (!Stand())
            {
                _group.alpha = 0f;
                return;
            }

            _time += delta;
            float at = _time % Loop;
            for (int i = 0; i < _buttons.Length; i++)
            {
                // The light chain has only the one button, the others press their second.
                float press = _beats ? (_beat && i % 2 == (_shown == SignAct.TripleLight ? 0 : 1) ? 1f : 0f) : Press(at, i % 2 == 1);
                Transform button = _buttons[i].transform;
                button.localScale = Vector3.one * Mathf.Lerp(button.localScale.x, 1f - 0.18f * press, 1f - Mathf.Exp(-26f * delta));
                Color colour = Color.Lerp(InkUi.Cream, InkUi.Gold, press);
                bool other = _stressed != 0 && _stressed != i % 2 + 1;
                colour.a = Mathf.MoveTowards(_buttons[i].color.a, other ? 0.35f : 1f, delta * 7f);
                _buttons[i].color = colour;
                _rings[i].fillAmount = InkUi.Part(at, 0.1f, 1.1f);
            }

            _picture.color = Color.Lerp(InkUi.Cream, InkUi.Gold, _flash);
            _arrow.rectTransform.anchoredPosition = new Vector2(0f, -Button * (1.12f + 0.12f * Mathf.Sin(_time * 5f)));
            for (int i = 0; i < _pips.Length; i++)
            {
                bool lit = i < _filled;
                Color dim = InkUi.Cream;
                dim.a = 0.28f;
                _pips[i].color = lit ? InkUi.Gold : dim;
                _pips[i].transform.localScale = Vector3.one * (lit && i == _filled - 1 ? 1f + 0.7f * _flash : lit ? 1f : 0.8f);
            }

            Color light = _called ?? InkUi.Gold;
            float call = _called.HasValue ? 0.5f + 0.25f * Mathf.Sin(_time * 5f) : 0f;
            light.a = Mathf.Max(0.55f * _flash, call);
            _glow.color = light;
            _back.transform.localScale = Vector3.one * (1f + 0.12f * call);
        }

        /// <summary>How far a button is pressed in now, 0 to 1.</summary>
        float Press(float at, bool second)
        {
            float Tap(float when) => Mathf.Clamp01(1f - Mathf.Abs(at - when - 0.1f) * 8f);
            switch (_shown)
            {
                case SignAct.ChargedHeavy:
                    return at > 0.1f && at < 1.25f ? 1f : 0f;
                case SignAct.TripleLight:
                    return Mathf.Max(Tap(0.1f), Mathf.Max(Tap(0.1f + ChainBeat), Tap(0.1f + ChainBeat * 2f)));
                case SignAct.EchoThenLight:
                case SignAct.Parry:
                    return Tap(second ? 0.65f : 0.1f);
                case null:
                    return 0f;
                default:
                    return Tap(0.1f);
            }
        }

        /// <summary>Puts it over its place on the screen, never off its edge. False when that is behind the camera.</summary>
        bool Stand()
        {
            Camera view = Camera.main;
            if (view == null)
            {
                return false;
            }

            Vector3 screen = view.WorldToScreenPoint(_at);
            if (screen.z <= 0f)
            {
                return false;
            }

            float scale = Mathf.Max(0.01f, _canvas.scaleFactor);
            float right = Mathf.Max(Margin, Screen.width / scale - Margin);
            float x = Mathf.Clamp(screen.x / scale, Margin, right);

            // In the middle above hangs the party's level: a sign that reaches it stays below.
            float beside = Mathf.Abs(x - Screen.width / scale * 0.5f) - _back.rectTransform.sizeDelta.x * 0.5f;
            float above = Mathf.Lerp(GlyphSign.UnderTheLevel, Margin, InkUi.Part(beside, LevelHalf, LevelHalf));
            float top = Mathf.Max(Margin, Screen.height / scale - above);
            _place.anchoredPosition = new Vector2(x, Mathf.Clamp(screen.y / scale + Button, Margin, top));
            _place.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, InkUi.Out(_group.alpha));
            return true;
        }
    }
}
