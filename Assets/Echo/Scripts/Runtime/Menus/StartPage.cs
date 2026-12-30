using System;
using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// The first thing the game shows (N341): its name in the middle of the painting, and what to press. Whoever begins with
    /// Enter is player 1 on the keyboard, whoever begins with A (or cross) is player 1 on that controller (N342). Then the name goes up to
    /// its place on the title and the choices come in around it.
    /// </summary>
    public sealed class StartPage : MonoBehaviour
    {
        public const string PressWord = "Press";
        public const string OrWord = "or";
        public const string BeginWords = "to begin";

        const float High = 60f, Scale = 1.3f;
        const float LineDown = -250f;
        const float GlideTime = 0.7f, FadeTime = 0.35f;

        CanvasGroup _group;
        CanvasGroup _line;
        Image _yes;
        TitleLetters _letters;
        Transform _to;
        Func<InputDevice, TitleLetters> _begin;
        Action _arrived;
        Vector3 _from;
        float _time;
        bool _hasBegun;
        bool _isThere;

        /// <summary>Somebody has begun since the game was started: whoever comes back to the title from a stage isn't asked again.</summary>
        public static bool IsOver { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => IsOver = false;

        /// <param name="begin">Somebody has begun with this device. Gives back the name where it stands on the title, whose page must show by then.</param>
        /// <param name="arrived">The name has come to its place: the title may listen now.</param>
        public static StartPage Open(Transform canvas, Func<InputDevice, TitleLetters> begin, Action arrived)
        {
            StartPage page = InkUi.Child<StartPage>("Start", canvas);
            page._begin = begin;
            page._arrived = arrived;
            page.Draw();
            return page;
        }

        void Draw()
        {
            var ground = gameObject.AddComponent<Image>();
            ground.color = MenuUi.DeepNight;
            InkUi.Stretch(ground);
            _group = gameObject.AddComponent<CanvasGroup>();
            // The painting of the title, which moves by the clock alone: when this page fades, the same one is behind it.
            MenuBackdrop.Attach(transform, "Title", "Title Splash Art");
            _letters = TitleLetters.Create(transform, 0f);
            InkUi.Place(_letters, 0f, High, 0f, 0f);
            _letters.transform.localScale = Vector3.one * Scale;

            RectTransform line = InkUi.Child<RectTransform>("What To Press", transform);
            InkUi.Place(line, 0f, LineDown, 0f, 0f);
            _line = line.gameObject.AddComponent<CanvasGroup>();
            _line.alpha = 0f;
            DrawLine(line);
        }

        void DrawLine(RectTransform line)
        {
            const float gap = 20f, picture = 78f;
            EchoGlyphs glyphs = EchoGlyphs.Load();
            float x = 0f;
            Word(PressWord);
            Button("Enter", glyphs.PictureOf("<Keyboard>/enter"));
            Word(OrWord);
            _yes = Button("A", glyphs.PadSouth);
            ShowPad();
            Word(BeginWords);
            // Written from the left, and then the whole of it in the middle.
            foreach (RectTransform part in line)
            {
                part.anchoredPosition -= new Vector2((x - gap) * 0.5f, 0f);
            }

            void Word(string words)
            {
                PenText text = PenText.Create(words, line, words, 40, TextAnchor.MiddleCenter, InkUi.Cream);
                float wide = text.preferredWidth;
                InkUi.Place(text, x + wide * 0.5f, 0f, wide, 50f);
                x += wide + gap;
            }

            // Its drawing alone says which it is.
            Image Button(string name, Sprite drawing)
            {
                Image button = InkUi.Picture(name, line, drawing, InkUi.Gold, x + picture * 0.5f, 0f, picture, picture);
                button.preserveAspect = true;
                x += picture + gap;
                return button;
            }
        }

        /// <summary>It is for everybody: the button as it looks on the pad that was used last, or on the first that is connected.</summary>
        void ShowPad() => _yes.sprite = EchoGlyphs.Load().YesOf(new PadInHand(true, PadInHand.MakeOf(LastInput.PadOf(InputSystem.devices))));

        /// <summary>The keyboard whose Enter, or the pad whose A or Start, was pressed in this frame.</summary>
        static InputDevice Pressed()
        {
            foreach (InputDevice device in InputSystem.devices)
            {
                if (device is Keyboard keys && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)
                    || device is Gamepad pad && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame))
                {
                    return PadTwins.Really(device);
                }
            }

            return null;
        }

        void Update()
        {
            _time += Time.unscaledDeltaTime;
            if (!_hasBegun)
            {
                float here = InkUi.InOut(InkUi.Part(_time, 0.9f, 0.6f));
                _line.alpha = here * (0.8f + 0.2f * Mathf.Cos(_time * 2.4f));
                ShowPad();
                InputDevice with = Pressed();
                if (with == null)
                {
                    return;
                }

                _hasBegun = true;
                _time = 0f;
                TitleLetters there = _begin(with);
                there.GoOnFrom(_letters);
                _to = there.transform;
                _from = _letters.transform.position;
            }

            _line.alpha = Mathf.Min(_line.alpha, 1f - InkUi.Part(_time, 0f, 0.25f));
            float way = InkUi.InOut(InkUi.Part(_time, 0f, GlideTime));
            var place = (RectTransform)_to;
            _letters.transform.position = Vector3.LerpUnclamped(_from, place.TransformPoint(place.rect.center), way);
            _letters.transform.localScale = Vector3.one * Mathf.Lerp(Scale, 1f, way);
            if (_time < GlideTime)
            {
                return;
            }

            if (!_isThere)
            {
                _isThere = true;
                _group.blocksRaycasts = false;
                _arrived();
            }

            float gone = InkUi.Part(_time, GlideTime, FadeTime);
            _group.alpha = 1f - gone;
            if (gone >= 1f)
            {
                Destroy(gameObject);
            }
        }
    }
}
