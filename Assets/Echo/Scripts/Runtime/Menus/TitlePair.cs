using System.Collections.Generic;
using Echo.Session;
using Echo.Story;
using Echo.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// Who is going to play, on the title screen: a mask for each in the colour of their cloak. At first there is only player 1's; for
    /// every other controller that is connected one more comes in beside it (N357), in its colour but faint, until somebody steps in with
    /// it and it is lit. Holding Start on a pad steps in, and whoever came last steps back by holding it again.
    /// Where player 1 began with a pad, the keyboard steps in as well: Enter held, and Backspace held to step back.
    /// Whoever stands there starts the next stage with their own. Beside them stands in a short sentence, with the button drawn in it, what it does; where a pad and the keyboard would do,
    /// or pads of two makes, the drawing goes slowly from one to the other. On a PlayStation pad the light shows whose it is.
    /// </summary>
    public sealed class TitlePair : MonoBehaviour
    {
        /// <summary>As long as in a stage.</summary>
        public const float HoldTime = 0.8f;
        const float Apart = 118f;
        const float Size = 104f;
        const float ButtonSize = 60f;

        /// <summary>Each of several buttons shows so long before the other comes, the fading included (s).</summary>
        public const float TurnTime = 2.4f;
        const float FadeTime = 0.8f;
        public const string HoldWord = "Hold";
        public const string JoinWords = "to join";
        public const string LeaveWords = "to leave";
        public const string PadWords = "Connect a controller for player 2";

        readonly PlayerDeviceRoster _roster = new PlayerDeviceRoster();
        readonly Image[] _lights = new Image[PlayerDeviceRoster.MaxPlayers];
        readonly Image[] _masks = new Image[PlayerDeviceRoster.MaxPlayers];
        readonly RectTransform[] _places = new RectTransform[PlayerDeviceRoster.MaxPlayers];
        readonly CanvasGroup[] _groups = new CanvasGroup[PlayerDeviceRoster.MaxPlayers];

        /// <summary>How far each mask has come onto the page, and how far it is lit (0 to 1).</summary>
        readonly float[] _here = new float[PlayerDeviceRoster.MaxPlayers], _in = new float[PlayerDeviceRoster.MaxPlayers];
        HoldToSkip _hold = new HoldToSkip(HoldTime);
        ButtonControl _holding;
        RectTransform _row;
        Image _ring;
        CanvasGroup _sentence;
        CanvasGroup _start;
        CanvasGroup _options;
        Image _key;
        readonly PadLights _padLights = new PadLights();
        PenText _holdWord;
        PenText _what;
        PenText _connect;
        RectTransform _beside;
        bool _enterCounts;

        public int Count => _roster.PlayerCount;

        /// <summary>How many masks there are to be: everybody who plays, and one for each controller with which somebody still could.</summary>
        public int Shown
        {
            get
            {
                int free = 0, theirs = 0;
                foreach (Gamepad pad in Gamepad.all)
                {
                    bool may = _roster.MayJoin(pad);
                    free += may ? 1 : 0;
                    theirs += may && _roster.PlayerIndexOf(pad) == 0 ? 1 : 0;
                }

                // Player 1 always keeps something to play with.
                if (theirs > 0 && theirs == _roster.DevicesFor(0).Count)
                {
                    free--;
                }

                // Whoever steps in with the keyboard comes in while they hold its key.
                bool steps = _hold.Share > 0f && _holding != null && _roster.MayJoin(_holding.device);
                return Mathf.Clamp(_roster.PlayerCount + Mathf.Max(free, steps ? 1 : 0), 1, _masks.Length);
            }
        }

        /// <summary>
        /// Whether Enter takes in this frame what player 1 is on: at once when it is pressed, but where holding it steps in only
        /// when it is let go before that.
        /// </summary>
        public bool EnterGoesOn { get; private set; }

        /// <summary>The devices of everybody who stands there.</summary>
        public IReadOnlyList<IReadOnlyList<InputDevice>> Seats
        {
            get
            {
                var seats = new List<IReadOnlyList<InputDevice>>();
                for (int i = 0; i < _roster.PlayerCount; i++)
                {
                    seats.Add(_roster.DevicesFor(i));
                }

                return seats;
            }
        }

        /// <param name="page">Where the masks stand; it may be hidden without anybody leaving.</param>
        public static TitlePair Create(GameObject on, Transform page)
        {
            TitlePair pair = on.AddComponent<TitlePair>();
            pair.Draw(page);
            return pair;
        }

        /// <summary>The page they stand on is built anew: they come along.</summary>
        public void MoveTo(Transform page) => _row.SetParent(page, false);

        void Awake() => Begin(PartyHandoff.Began);

        /// <summary>One alone, with everything that is plugged in; what they begin with nobody can take from them.</summary>
        public void Begin(InputDevice with)
        {
            enabled = true;
            _roster.First = with;
            _roster.StartSolo(InputSystem.devices);
        }

        void OnEnable() => InputSystem.onDeviceChange += OnDeviceChange;

        void OnDisable() => InputSystem.onDeviceChange -= OnDeviceChange;

        void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected)
            {
                _roster.AddDevice(device);
            }
            else if (change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected)
            {
                _roster.RemoveDevice(device);
                for (int i = _roster.PlayerCount - 1; i >= 0; i--)
                {
                    _roster.CloseUp(i);
                }
            }
        }

        void Draw(Transform page)
        {
            EchoGlyphs glyphs = EchoGlyphs.Load();
            RectTransform row = _row = InkUi.Child<RectTransform>("Players", page);
            InkUi.Place(row, 0f, 0f, 0f, 0f);
            row.anchorMin = row.anchorMax = new Vector2(0.5f, 0f);
            row.anchoredPosition = new Vector2(0f, 86f);
            for (int i = 0; i < _masks.Length; i++)
            {
                RectTransform place = _places[i] = InkUi.Place(InkUi.Child<RectTransform>($"Place {i + 1}", row), 0f, 0f, 0f, 0f);
                _groups[i] = place.gameObject.AddComponent<CanvasGroup>();
                _lights[i] = InkUi.Picture("Light", place, glyphs.Glow, Color.white, 0f, 0f, Size * 2.2f, Size * 2.2f);
                InkUi.Fade(InkUi.Picture("Blot", place, glyphs.Blot, InkUi.Night, 0f, 0f, Size * 1.15f, Size * 1.15f), 0.7f);
                _masks[i] = InkUi.Picture($"Player {i + 1}", place, glyphs.Guard, Color.white, 0f, 0f, Size * 0.86f, Size * 0.86f);
                SymbolNames.Write(place, $"Player {i + 1}", InkUi.Cream, 0f, -Size * 0.62f, Apart, 22);
            }

            // Whoever stands there already doesn't come in first.
            for (int i = 0; i < _masks.Length; i++)
            {
                _here[i] = i < Shown ? 1f : 0f;
                _in[i] = i < _roster.PlayerCount ? 1f : 0f;
            }

            _ring = InkUi.Picture("Hold", row, glyphs.Ring, InkUi.Cream, 0f, 0f, Size * 1.2f, Size * 1.2f);
            _ring.type = Image.Type.Filled;
            _ring.fillMethod = Image.FillMethod.Radial360;
            _ring.fillOrigin = (int)Image.Origin360.Top;
            RectTransform beside = _beside = InkUi.Place(InkUi.Child<RectTransform>("What It Does", row), 0f, 0f, 0f, 0f);
            _connect = Say("Connect", beside, PadWords, 0f);
            RectTransform sentence = InkUi.Place(InkUi.Child<RectTransform>("Sentence", beside), 0f, 0f, 0f, 0f);
            _sentence = sentence.gameObject.AddComponent<CanvasGroup>();
            _holdWord = Say("Hold", sentence, HoldWord, 0f);
            float at = _holdWord.preferredWidth + 10f + ButtonSize * 0.5f;
            _start = DrawStart("Start", sentence, at, glyphs, PadMake.Usual);
            _options = DrawStart("Options", sentence, at, glyphs, PadMake.PlayStation);
            _key = InkUi.Picture("Key", sentence, glyphs.PictureOf("<Keyboard>/enter"), InkUi.Cream, at, 0f, ButtonSize, ButtonSize);
            _key.preserveAspect = true;
            _what = Say("What", sentence, JoinWords, at + ButtonSize * 0.5f + 10f);
            Show();
        }

        /// <summary>Written from there to the right.</summary>
        static PenText Say(string name, Transform parent, string words, float from)
        {
            const float wide = 420f;
            PenText text = PenText.Create(name, parent, words, 26, TextAnchor.MiddleLeft, InkUi.Cream);
            text.StaysOnOneLine = true;
            InkUi.Place(text, from + wide * 0.5f, 0f, wide, 34f);
            return text;
        }

        static CanvasGroup DrawStart(string name, Transform sentence, float at, EchoGlyphs glyphs, PadMake make)
        {
            RectTransform place = InkUi.Place(InkUi.Child<RectTransform>(name, sentence), at, 0f, 0f, 0f);
            DrawStart(place, glyphs, ButtonSize * 0.9f, make);
            return place.gameObject.AddComponent<CanvasGroup>();
        }

        /// <summary>A pad's Start: a round button with its three strokes, unless a pad of that make has a picture of its own for it.</summary>
        public static void DrawStart(Transform parent, EchoGlyphs glyphs, float size, PadMake make = PadMake.Usual)
        {
            InkUi.Picture("Blot", parent, glyphs.Blot, InkUi.Night, 0f, 0f, size * 1.15f, size * 1.15f);
            Sprite own = glyphs.PictureOf("<Gamepad>/start", make);
            if (own != null)
            {
                InkUi.Picture("Drawing", parent, own, InkUi.Cream, 0f, 0f, size, size).preserveAspect = true;
                return;
            }

            InkUi.Picture("Ring", parent, glyphs.Ring, InkUi.Cream, 0f, 0f, size, size);
            for (int i = -1; i <= 1; i++)
            {
                InkUi.Picture("Stroke", parent, glyphs.Stroke, InkUi.Cream, 0f, i * size * 0.16f, size * 0.46f, size * 0.13f);
            }
        }

        /// <summary>
        /// What is held on this device to step in, or to step back; null if nobody does either with it. The keyboard steps in
        /// only where a pad began: otherwise it is player 1's, or nobody has been asked.
        /// </summary>
        ButtonControl HoldOn(InputDevice device)
        {
            bool joins = _roster.MayJoin(device);
            if (!joins && !IsLast(device))
            {
                return null;
            }

            switch (device)
            {
                case Gamepad pad:
                    return pad.startButton;
                case Keyboard keys when !joins:
                    return keys.backspaceKey;
                case Keyboard keys when _roster.First is Gamepad:
                    return keys.enterKey;
                default:
                    return null;
            }
        }

        /// <summary>It belongs to whoever stepped in last.</summary>
        bool IsLast(InputDevice device) => _roster.PlayerCount > 1 && _roster.PlayerIndexOf(device) == _roster.PlayerCount - 1;

        void HearEnter(bool isFree)
        {
            EnterGoesOn = false;
            foreach (InputDevice device in InputSystem.devices)
            {
                if (!(device is Keyboard keys))
                {
                    continue;
                }

                EnterGoesOn |= isFree && keys.numpadEnterKey.wasPressedThisFrame;
                if (HoldOn(keys) != keys.enterKey)
                {
                    _enterCounts = false;
                    EnterGoesOn |= isFree && keys.enterKey.wasPressedThisFrame;
                    continue;
                }

                _enterCounts = isFree && (_enterCounts || keys.enterKey.wasPressedThisFrame);
                if (_enterCounts && !keys.enterKey.isPressed)
                {
                    _enterCounts = false;
                    EnterGoesOn = true;
                }
            }
        }

        void Update()
        {
            // The pages before a stage belong to those who stand here now, and a button that is being chosen means only that.
            bool free = !Echo.World.StageTravel.IsTravelling && !MenuKeys.Choosing;
            HearEnter(free);
            foreach (InputDevice device in InputSystem.devices)
            {
                ButtonControl button = HoldOn(device);
                if (free && button != null && button.wasPressedThisFrame)
                {
                    // Of one that is there twice only what it really is counts, also if that says no.
                    _holding = HoldOn(PadTwins.Really(device));
                }
            }

            bool held = free && _holding != null && _holding.device.added && _holding.isPressed;
            if (_hold.Tick(held && _holding.wasPressedThisFrame, held, Time.unscaledDeltaTime))
            {
                if (_roster.MayJoin(_holding.device) ? _roster.TryJoin(_holding.device, out _) : IsLast(_holding.device) && _roster.TryLeave(_roster.PlayerCount - 1))
                {
                    MenuUi.PlayConfirmSfx();
                }

                // Let go first: the same hold must not take it back.
                _hold = new HoldToSkip(HoldTime);
                _holding = null;
            }

            int shown = Shown;
            for (int i = 0; i < _masks.Length; i++)
            {
                _here[i] = Mathf.MoveTowards(_here[i], i < shown ? 1f : 0f, Time.unscaledDeltaTime * 3.5f);
                _in[i] = Mathf.MoveTowards(_in[i], i < _roster.PlayerCount ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            }

            _padLights.Tick(Seats, null, Time.unscaledDeltaTime);
            Show();
        }

        void OnApplicationQuit() => _padLights.Rest();

        void Show()
        {
            float breath = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f);
            float wide = 0f;
            foreach (float here in _here)
            {
                wide += InkUi.InOut(here);
            }

            // They stay in the middle: as one more comes in, the others move over for it.
            float half = (wide - 1f) * 0.5f * Apart;
            for (int i = 0; i < _masks.Length; i++)
            {
                float here = InkUi.InOut(_here[i]), lit = _in[i];
                _places[i].gameObject.SetActive(here > 0f);
                _places[i].anchoredPosition = new Vector2(i * Apart - half, 0f);
                _groups[i].alpha = here;
                Color cloak = CloakColours.For(i);
                Color mask = Color.Lerp(InkUi.Cream, cloak, Mathf.Lerp(0.7f, 0.85f, lit));
                mask.a = Mathf.Lerp(0.5f + 0.14f * breath, 1f, lit);
                _masks[i].color = mask;
                _masks[i].transform.localScale = Vector3.one * (Mathf.LerpUnclamped(0.86f, 1f, InkUi.OutBack(lit)) * Mathf.LerpUnclamped(0.5f, 1f, InkUi.OutBack(_here[i])));
                cloak.a = Mathf.Lerp(0.14f, 0.5f, lit);
                _lights[i].color = cloak;
            }

            _beside.anchoredPosition = new Vector2(half + Size * 0.5f + 20f, -Size * 0.12f);
            _ring.fillAmount = _hold.Share;
            if (_holding != null)
            {
                int whose = _roster.MayJoin(_holding.device) ? _roster.PlayerCount : _roster.PlayerCount - 1;
                _ring.rectTransform.anchoredPosition = _places[Mathf.Min(whose, _places.Length - 1)].anchoredPosition;
            }

            // Whoever could step in is told how; only when nobody can any more, how the last one steps back.
            bool leaves = true;
            foreach (InputDevice device in InputSystem.devices)
            {
                leaves &= !_roster.MayJoin(device) || HoldOn(device) == null;
            }

            bool pads = false, own = false, keys = false;
            foreach (InputDevice device in InputSystem.devices)
            {
                bool counts = HoldOn(device) != null && _roster.MayJoin(device) != leaves;
                bool isOwn = PadInHand.MakeOf(device) == PadMake.PlayStation;
                pads |= counts && device is Gamepad && !isOwn;
                own |= counts && isOwn;
                keys |= counts && device is Keyboard;
            }

            int turns = (pads ? 1 : 0) + (own ? 1 : 0) + (keys ? 1 : 0), turn = 0;
            bool any = turns > 0;
            InkUi.Fade(_connect, any ? 0f : 0.5f);
            _sentence.alpha = !any ? 0f : leaves ? 0.5f : 0.95f;
            _start.alpha = pads ? Alpha(turn++, turns, breath) : 0f;
            _options.alpha = own ? Alpha(turn++, turns, breath) : 0f;
            InkUi.Fade(_key, keys ? Alpha(turn, turns, breath) : 0f);
            _key.sprite = EchoGlyphs.Load().PictureOf(leaves ? "<Keyboard>/backspace" : "<Keyboard>/enter");
            string what = leaves ? LeaveWords : JoinWords;
            if (_what.text != what)
            {
                _what.text = what;
            }
        }

        /// <summary>One is nearly gone before the next comes: two drawings in one place can't be read. One alone breathes.</summary>
        static float Alpha(int turn, int turns, float breath) =>
            turns > 1 ? Mathf.Clamp01(1.5f * ShareOf(turn, turns, Time.unscaledTime) - 0.5f) : 0.7f + 0.3f * breath;

        /// <summary>Of two that take turns: 1 while the first shows, 0 while the second does, and slowly from one to the other.</summary>
        public static float ShareOfFirst(float time) => ShareOf(0, 2, time);

        /// <summary>The same for one of any number (from 0 on): together they are always 1.</summary>
        public static float ShareOf(int turn, int turns, float time)
        {
            float at = Mathf.Repeat(time - turn * TurnTime, turns * TurnTime);
            float goes = InkUi.InOut(InkUi.Part(at, TurnTime - FadeTime, FadeTime));
            float comes = InkUi.InOut(InkUi.Part(at, turns * TurnTime - FadeTime, FadeTime));
            return at < TurnTime ? 1f - goes : comes;
        }
    }
}
