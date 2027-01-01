using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Tutorial
{
    /// <summary>
    /// How to do a move, as a picture: the buttons, pressed one after the other or held until they flash, and the guard doing
    /// it. With a keyboard and a pad in the party both are shown. Lights up once somebody has done it, then goes.
    /// </summary>
    public sealed class MoveSign : MonoBehaviour
    {
        const float Button = 78f;
        const float Picture = 138f;
        const float Loop = 1.9f;

        /// <summary>From the top edge to its middle: clear of the party level above it, whose blot ends at 141.</summary>
        const float Below = 218f;

        CanvasGroup _group;
        Image _back;
        Image _move;
        Image _glow;
        readonly Image[] _buttons = new Image[4];
        readonly Image[] _rings = new Image[4];
        PlayerAbility? _shown;
        bool _keyboard;
        PadInHand _pad;
        float _time;
        float _done;

        public PlayerAbility? Shown => _shown;

        public static MoveSign Create(Transform parent)
        {
            var root = new GameObject("Ability Guide Canvas");
            root.transform.SetParent(parent, false);
            InkUi.Screen(root, 45);
            MoveSign sign = InkUi.Child<MoveSign>("Move Sign", root.transform);
            RectTransform place = InkUi.Place(sign, 0f, 0f, 0f, 0f);
            place.anchorMin = place.anchorMax = new Vector2(0.5f, 1f);
            place.anchoredPosition = new Vector2(0f, -Below);
            sign.Build(EchoGlyphs.Load());
            return sign;
        }

        void Build(EchoGlyphs glyphs)
        {
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            Color night = InkUi.Night;
            night.a = 0.72f;
            _back = InkUi.Picture("Back", transform, glyphs.Board, night, 0f, 0f, 500f, Picture);
            _glow = InkUi.Picture("Glow", transform, glyphs.Glow, Color.clear, 0f, 0f, Picture * 2.4f, Picture * 2.2f);
            for (int i = 0; i < _buttons.Length; i++)
            {
                _rings[i] = InkUi.Picture("Ring", transform, glyphs.Ring, InkUi.Gold, 0f, 0f, Button * 1.34f, Button * 1.34f);
                _rings[i].type = Image.Type.Filled;
                _rings[i].fillMethod = Image.FillMethod.Radial360;
                _rings[i].fillOrigin = (int)Image.Origin360.Top;
                _buttons[i] = InkUi.Picture("Button", transform, null, InkUi.Cream, 0f, 0f, Button, Button);
            }

            _move = InkUi.Picture("Move", transform, null, InkUi.Cream, 0f, 0f, Picture, Picture);
        }

        public void Show(PlayerAbility ability, bool keyboard, PadInHand pad)
        {
            if (_shown == ability && _keyboard == keyboard && _pad == pad)
            {
                return;
            }

            if (_shown != ability)
            {
                _time = 0f;
                _done = 0f;
            }

            _shown = ability;
            _keyboard = keyboard;
            _pad = pad;
            Lay(EchoGlyphs.Load());
        }

        public void Hide() => _shown = null;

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
                Lay(EchoGlyphs.Load());
            }
        }

        /// <summary>Somebody did it: it says well done with a light, and goes.</summary>
        public void Done()
        {
            _done = 1f;
            _shown = null;
        }

        static bool Held(PlayerAbility ability) => ability == PlayerAbility.ChargedHeavy;

        (Sprite First, Sprite Second) Keys(EchoGlyphs glyphs, PlayerAbility ability, PadInHand pad)
        {
            Sprite roll = glyphs.ButtonOf(GameButton.Dodge, pad, PadOf);
            Sprite jump = glyphs.ButtonOf(GameButton.Jump, pad, PadOf);
            Sprite light = glyphs.ButtonOf(GameButton.Attack, pad, PadOf);
            Sprite heavy = glyphs.ButtonOf(GameButton.HeavyAttack, pad, PadOf);
            Sprite echo = glyphs.ButtonOf(GameButton.Echo, pad, PadOf);
            return ability switch
            {
                PlayerAbility.ChargedHeavy => (heavy, null),
                PlayerAbility.DashSlash => (roll, light),
                PlayerAbility.RollingLunge => (roll, heavy),
                PlayerAbility.AerialSlash => (jump, light),
                PlayerAbility.PlungingSmash => (jump, heavy),
                PlayerAbility.EchoPush => (jump, echo),
                PlayerAbility.EchoDodge => (roll, echo),
                PlayerAbility.EchoStrike => (heavy, echo),
                PlayerAbility.EchoGuard => (glyphs.ButtonOf(GameButton.Parry, pad, PadOf), echo),
                _ => (echo, null),
            };
        }

        /// <summary>The keys on the left, the pad's buttons on the right, the move between them (N277), the whole of it in the middle.</summary>
        void Lay(EchoGlyphs glyphs)
        {
            PlayerAbility ability = _shown.Value;
            float x = 0f;
            float middle = 0f;
            for (int hand = 0; hand < 2; hand++)
            {
                bool pad = hand == 1;
                bool used = pad ? _pad : _keyboard;
                (Sprite first, Sprite second) = Keys(glyphs, ability, pad ? _pad : default);
                x = Put(hand * 2, used ? first : null, x);
                x = Put(hand * 2 + 1, used ? second : null, x);
                if (!pad)
                {
                    x += used ? Apart : 0f;
                    middle = x + Picture * 0.5f;
                    x += Picture + (_pad ? Apart : 0f);
                }
            }

            int index = (int)ability;
            _move.sprite = index < glyphs.Moves.Length ? glyphs.Moves[index] : null;
            _move.enabled = _move.sprite != null;
            float whole = _pad ? x - Beside : x;
            for (int i = 0; i < _buttons.Length; i++)
            {
                Shift(_buttons[i], -whole * 0.5f);
                _rings[i].rectTransform.anchoredPosition = _buttons[i].rectTransform.anchoredPosition;
                _rings[i].enabled = _buttons[i].enabled && Held(ability);
            }

            _move.rectTransform.anchoredPosition = _glow.rectTransform.anchoredPosition = new Vector2(middle - whole * 0.5f, 0f);
            _back.rectTransform.sizeDelta = new Vector2(whole + 120f, _back.rectTransform.sizeDelta.y);
        }

        float Put(int slot, Sprite sprite, float x)
        {
            Image button = _buttons[slot];
            button.enabled = sprite != null;
            button.sprite = sprite;
            if (sprite == null)
            {
                return x;
            }

            float wide = Button * sprite.rect.width / sprite.rect.height;
            button.rectTransform.sizeDelta = new Vector2(wide, Button);
            button.rectTransform.anchoredPosition = new Vector2(x + wide * 0.5f, 0f);
            return x + wide + Beside;
        }

        const float Beside = 16f;
        const float Apart = 26f;

        static void Shift(Image image, float by)
        {
            image.rectTransform.anchoredPosition += new Vector2(by, 0f);
        }

        void Update()
        {
            float delta = Time.unscaledDeltaTime;
            _done = Mathf.MoveTowards(_done, 0f, delta * 1.2f);
            bool there = _shown.HasValue || _done > 0.35f;
            _group.alpha = Mathf.MoveTowards(_group.alpha, there ? 1f : 0f, delta * 4f);
            if (_group.alpha <= 0f)
            {
                return;
            }

            _time += delta;
            float at = _time % Loop;
            bool held = _rings[0].enabled || _rings[2].enabled;
            for (int i = 0; i < _buttons.Length; i++)
            {
                float since = at - (held ? 0.1f : i % 2 * 0.42f + 0.1f);
                // Pressed in, and back; or held in until the flash.
                float press = held ? (since > 0f && since < 1.2f ? 1f : 0f) : Mathf.Clamp01(1f - Mathf.Abs(since - 0.1f) * 7f);
                _buttons[i].transform.localScale = Vector3.one * Mathf.Lerp(_buttons[i].transform.localScale.x, 1f - 0.16f * press, 1f - Mathf.Exp(-24f * delta));
                _buttons[i].color = Color.Lerp(InkUi.Cream, InkUi.Gold, press);
                _rings[i].fillAmount = held ? InkUi.Part(since, 0f, 1.1f) : 0f;
                InkUi.Fade(_rings[i], since < 1.2f ? 1f : 1f - InkUi.Part(since, 1.2f, 0.3f));
            }

            float hit = InkUi.Part(at, held ? 1.3f : 0.72f, 0.45f);
            float bump = hit > 0f && hit < 1f ? Mathf.Sin(hit * Mathf.PI) : 0f;
            _move.transform.localScale = Vector3.one * (1f + 0.09f * bump + 0.14f * _done);
            _move.color = Color.Lerp(InkUi.Cream, InkUi.Gold, Mathf.Max(bump * 0.7f, _done));
            Color light = InkUi.Gold;
            light.a = 0.28f * bump + 0.7f * _done;
            _glow.color = light;
        }
    }
}
