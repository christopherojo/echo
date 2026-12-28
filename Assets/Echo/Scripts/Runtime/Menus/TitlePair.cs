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
    /// Who is going to play, on the title screen: two masks in the colours of their cloaks, the first lit, the second in the
    /// shade with the button that wakes it. Holding Start on a pad steps in beside the other one, holding it again steps back.
    /// Where player 1 began with a pad, the keyboard steps in as well: Enter held, and Backspace held to step back.
    /// Whoever stands there starts the next stage with their own. Beside the button stands in a few words what it does.
    /// </summary>
    public sealed class TitlePair : MonoBehaviour
    {
        /// <summary>As long as in a stage.</summary>
        public const float HoldTime = 0.8f;
        const float Apart = 118f;
        const float Size = 104f;
        public const string JoinWords = "Hold Start to join";
        public const string LeaveWords = "Hold Start to leave";
        public const string JoinByKeysWords = "Hold Enter to join";
        public const string JoinEitherWords = "Hold Start or Enter to join";
        public const string LeaveByKeysWords = "Hold Backspace to leave";
        public const string PadWords = "Connect a controller for player 2";

        readonly PlayerDeviceRoster _roster = new PlayerDeviceRoster();
        readonly Image[] _lights = new Image[PlayerDeviceRoster.MaxPlayers];
        readonly Image[] _masks = new Image[PlayerDeviceRoster.MaxPlayers];
        HoldToSkip _hold = new HoldToSkip(HoldTime);
        ButtonControl _holding;
        RectTransform _row;
        Image _ring;
        CanvasGroup _button;
        GameObject _start;
        Image _key;
        PenText _words;
        float _in;
        bool _enterCounts;

        public int Count => _roster.PlayerCount;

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
                if (_roster.PlayerCount > 1 && (_roster.DevicesFor(0).Count == 0 || _roster.DevicesFor(1).Count == 0))
                {
                    _roster.TryLeave(1);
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
                float x = (i - (_masks.Length - 1) * 0.5f) * Apart;
                _lights[i] = InkUi.Picture("Light", row, glyphs.Glow, Color.white, x, 0f, Size * 2.2f, Size * 2.2f);
                InkUi.Fade(InkUi.Picture("Blot", row, glyphs.Blot, InkUi.Night, x, 0f, Size * 1.15f, Size * 1.15f), 0.7f);
                _masks[i] = InkUi.Picture($"Player {i + 1}", row, glyphs.Guard, Color.white, x, 0f, Size * 0.86f, Size * 0.86f);
            }

            float second = Apart * 0.5f;
            _ring = InkUi.Picture("Hold", row, glyphs.Ring, InkUi.Cream, second, 0f, Size * 1.2f, Size * 1.2f);
            _ring.type = Image.Type.Filled;
            _ring.fillMethod = Image.FillMethod.Radial360;
            _ring.fillOrigin = (int)Image.Origin360.Top;
            RectTransform button = InkUi.Child<RectTransform>("Start Button", row);
            InkUi.Place(button, second + Size * 0.86f, -Size * 0.12f, 0f, 0f);
            _button = button.gameObject.AddComponent<CanvasGroup>();
            _start = InkUi.Place(InkUi.Child<RectTransform>("Start", button), 0f, 0f, 0f, 0f).gameObject;
            DrawStart(_start.transform, glyphs, 54f);
            _key = InkUi.Picture("Key", button, null, InkUi.Cream, 0f, 0f, 66f, 66f);
            _key.preserveAspect = true;
            for (int i = 0; i < _masks.Length; i++)
            {
                SymbolNames.Write(row, $"Player {i + 1}", InkUi.Cream, (i - (_masks.Length - 1) * 0.5f) * Apart, -Size * 0.62f, Apart, 22);
            }

            const float wide = 420f;
            _words = PenText.Create("What It Does", row, JoinWords, 26, TextAnchor.MiddleLeft, InkUi.Cream);
            _words.StaysOnOneLine = true;
            InkUi.Place(_words, second + Size * 0.86f + 40f + wide * 0.5f, -Size * 0.12f, wide, 34f);
            Show();
        }

        /// <summary>A pad's Start: a round button with its three strokes.</summary>
        public static void DrawStart(Transform parent, EchoGlyphs glyphs, float size)
        {
            InkUi.Picture("Blot", parent, glyphs.Blot, InkUi.Night, 0f, 0f, size * 1.15f, size * 1.15f);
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
            bool alone = _roster.PlayerCount == 1;
            if (alone ? !_roster.MayJoin(device) : _roster.PlayerIndexOf(device) != 1)
            {
                return null;
            }

            switch (device)
            {
                case Gamepad pad:
                    return pad.startButton;
                case Keyboard keys when !alone:
                    return keys.backspaceKey;
                case Keyboard keys when _roster.First is Gamepad:
                    return keys.enterKey;
                default:
                    return null;
            }
        }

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
                    _holding = button;
                }
            }

            bool held = free && _holding != null && _holding.device.added && _holding.isPressed;
            if (_hold.Tick(held && _holding.wasPressedThisFrame, held, Time.unscaledDeltaTime))
            {
                if (_roster.PlayerCount > 1 ? _roster.TryLeave(1) : _roster.TryJoin(_holding.device, out _))
                {
                    MenuUi.PlayConfirmSfx();
                }

                // Let go first: the same hold must not take it back.
                _hold = new HoldToSkip(HoldTime);
                _holding = null;
            }

            _in = Mathf.MoveTowards(_in, _roster.PlayerCount > 1 ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            Show();
        }

        void Show()
        {
            float breath = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f);
            for (int i = 0; i < _masks.Length; i++)
            {
                float here = i == 0 ? 1f : _in;
                Color cloak = CloakColours.For(i);
                Color mask = Color.Lerp(InkUi.Cream, cloak, Mathf.Lerp(0.3f, 0.85f, here));
                mask.a = Mathf.Lerp(0.36f, 1f, here);
                _masks[i].color = mask;
                _masks[i].transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.86f, 1f, InkUi.OutBack(here));
                cloak.a = 0.5f * here;
                _lights[i].color = cloak;
            }

            _ring.fillAmount = _hold.Share;
            bool pads = false, keys = false;
            foreach (InputDevice device in InputSystem.devices)
            {
                ButtonControl button = HoldOn(device);
                pads |= button != null && device is Gamepad;
                keys |= button != null && device is Keyboard;
            }

            bool any = pads || keys, two = _roster.PlayerCount > 1;
            _button.alpha = !any ? 0f : Mathf.Lerp(0.6f + 0.4f * breath, 0.3f, _in);
            _start.SetActive(pads);
            _key.enabled = keys && !pads;
            _key.sprite = EchoGlyphs.Load().PictureOf(two ? "<Keyboard>/backspace" : "<Keyboard>/enter");
            string words = !any ? PadWords : two ? pads ? LeaveWords : LeaveByKeysWords : !pads ? JoinByKeysWords : keys ? JoinEitherWords : JoinWords;
            if (_words.text != words)
            {
                _words.text = words;
            }

            // Without a button before them they stand right beside the mask.
            float beside = Apart * 0.5f + Size * (any ? 0.86f : 0.5f) + (any ? 40f : 20f);
            _words.rectTransform.anchoredPosition = new Vector2(beside + _words.rectTransform.sizeDelta.x * 0.5f, -Size * 0.12f);
            InkUi.Fade(_words, any && !two ? 0.95f : 0.5f);
        }
    }
}
