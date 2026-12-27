using System.Collections.Generic;
using Echo.Session;
using Echo.Story;
using Echo.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// Who is going to play, on the title screen: masks in the colours of their cloaks, the first lit, the next one in the
    /// shade with the button that wakes it. Holding Start on a pad steps in beside the others; whoever came last steps back by
    /// holding it again. A third and a fourth mask only show when there is a pad left that could wake them.
    /// Whoever stands there starts the next stage with their own pad. Beside the button stands in a few words what it does.
    /// </summary>
    public sealed class TitlePair : MonoBehaviour
    {
        /// <summary>As long as in a stage.</summary>
        public const float HoldTime = 0.8f;
        const float Apart = 118f;
        const float Size = 104f;
        public const string JoinWords = "Hold Start to join";
        public const string LeaveWords = "Hold Start to leave";
        public const string PadWords = "Connect a controller for player 2";

        readonly PlayerDeviceRoster _roster = new PlayerDeviceRoster();
        readonly Image[] _lights = new Image[PlayerDeviceRoster.MaxPlayers];
        readonly Image[] _masks = new Image[PlayerDeviceRoster.MaxPlayers];
        readonly RectTransform[] _places = new RectTransform[PlayerDeviceRoster.MaxPlayers];
        readonly float[] _in = new float[PlayerDeviceRoster.MaxPlayers];
        HoldToSkip _hold = new HoldToSkip(HoldTime);
        Gamepad _holding;
        RectTransform _row;
        Image _ring;
        CanvasGroup _button;
        PenText _words;

        public int Count => _roster.PlayerCount;

        /// <summary>How many masks show: always two, more as soon as more could play.</summary>
        int Shown => Mathf.Clamp(_roster.PlayerCount + (_roster.PlayerCount > 1 && AnotherPad() ? 1 : 0), 2, _masks.Length);

        /// <summary>A pad with which somebody could still step in.</summary>
        bool AnotherPad()
        {
            foreach (Gamepad pad in Gamepad.all)
            {
                int owner = _roster.PlayerIndexOf(pad);
                if (owner < 0 || owner == 0 && _roster.DevicesFor(0).Count > 1)
                {
                    return _roster.PlayerCount < PlayerDeviceRoster.MaxPlayers;
                }
            }

            return false;
        }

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

        void Awake() => _roster.StartSolo(InputSystem.devices);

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
                RectTransform place = _places[i] = InkUi.Child<RectTransform>($"Place {i + 1}", row);
                InkUi.Place(place, 0f, 0f, 0f, 0f);
                _lights[i] = InkUi.Picture("Light", place, glyphs.Glow, Color.white, 0f, 0f, Size * 2.2f, Size * 2.2f);
                InkUi.Fade(InkUi.Picture("Blot", place, glyphs.Blot, InkUi.Night, 0f, 0f, Size * 1.15f, Size * 1.15f), 0.7f);
                _masks[i] = InkUi.Picture($"Player {i + 1}", place, glyphs.Guard, Color.white, 0f, 0f, Size * 0.86f, Size * 0.86f);
                SymbolNames.Write(place, $"Player {i + 1}", InkUi.Cream, 0f, -Size * 0.62f, Apart, 22);
            }

            _ring = InkUi.Picture("Hold", row, glyphs.Ring, InkUi.Cream, 0f, 0f, Size * 1.2f, Size * 1.2f);
            _ring.type = Image.Type.Filled;
            _ring.fillMethod = Image.FillMethod.Radial360;
            _ring.fillOrigin = (int)Image.Origin360.Top;
            RectTransform button = InkUi.Child<RectTransform>("Start Button", row);
            InkUi.Place(button, 0f, 0f, 0f, 0f);
            _button = button.gameObject.AddComponent<CanvasGroup>();
            DrawStart(button, glyphs, 54f);
            const float wide = 420f;
            _words = PenText.Create("What It Does", row, JoinWords, 26, TextAnchor.MiddleLeft, InkUi.Cream);
            _words.StaysOnOneLine = true;
            InkUi.Place(_words, 0f, 0f, wide, 34f);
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

        void Update()
        {
            // The pages before a stage belong to those who stand here now.
            bool free = !Echo.World.StageTravel.IsTravelling;
            foreach (Gamepad pad in Gamepad.all)
            {
                if (free && pad.startButton.wasPressedThisFrame && (IsLast(pad) || _roster.PlayerCount == 1 || _roster.PlayerIndexOf(pad) <= 0 && AnotherPad()))
                {
                    _holding = pad;
                }
            }

            bool held = free && _holding != null && _holding.added && _holding.startButton.isPressed;
            if (_hold.Tick(held && _holding.startButton.wasPressedThisFrame, held, Time.unscaledDeltaTime))
            {
                if (IsLast(_holding) ? _roster.TryLeave(_roster.PlayerCount - 1) : _roster.TryJoin(_holding, out _))
                {
                    MenuUi.PlayConfirmSfx();
                }

                // Let go first: the same hold must not take it back.
                _hold = new HoldToSkip(HoldTime);
                _holding = null;
            }

            for (int i = 0; i < _in.Length; i++)
            {
                _in[i] = Mathf.MoveTowards(_in[i], i < _roster.PlayerCount ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            }

            Show();
        }

        /// <summary>This pad belongs to whoever stepped in last.</summary>
        bool IsLast(Gamepad pad) => _roster.PlayerCount > 1 && _roster.PlayerIndexOf(pad) == _roster.PlayerCount - 1;

        void Show()
        {
            float breath = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f);
            int shown = Shown;
            for (int i = 0; i < _masks.Length; i++)
            {
                _places[i].gameObject.SetActive(i < shown);
                _places[i].anchoredPosition = new Vector2((i - (shown - 1) * 0.5f) * Apart, 0f);
                float here = i == 0 ? 1f : _in[i];
                Color cloak = CloakColours.For(i);
                Color mask = Color.Lerp(InkUi.Cream, cloak, Mathf.Lerp(0.3f, 0.85f, here));
                mask.a = Mathf.Lerp(0.36f, 1f, here);
                _masks[i].color = mask;
                _masks[i].transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.86f, 1f, InkUi.OutBack(here));
                cloak.a = 0.5f * here;
                _lights[i].color = cloak;
            }

            _ring.fillAmount = _hold.Share;
            bool pad = Gamepad.all.Count > 0;
            // The next one's button, or with nobody to come that of whoever came last.
            bool full = _roster.PlayerCount >= shown;
            float last = (shown - 1) * 0.5f * Apart;
            int leaves = Mathf.Max(1, _roster.PlayerCount - 1);
            _ring.rectTransform.anchoredPosition = _holding != null && IsLast(_holding) ? _places[leaves].anchoredPosition : new Vector2(last, 0f);
            ((RectTransform)_button.transform).anchoredPosition = new Vector2(last + Size * 0.86f, -Size * 0.12f);
            _button.alpha = !pad ? 0f : Mathf.Lerp(0.6f + 0.4f * breath, 0.3f, _in[shown - 1]);
            string words = !pad ? PadWords : full ? LeaveWords : JoinWords;
            if (_words.text != words)
            {
                _words.text = words;
            }

            // Without a button before them they stand right beside the mask.
            float beside = last + Size * (pad ? 0.86f : 0.5f) + (pad ? 40f : 20f);
            _words.rectTransform.anchoredPosition = new Vector2(beside + _words.rectTransform.sizeDelta.x * 0.5f, -Size * 0.12f);
            InkUi.Fade(_words, pad && !full ? 0.95f : 0.5f);
        }
    }
}
