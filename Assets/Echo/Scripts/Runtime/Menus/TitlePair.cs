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
    /// Who is going to play, on the title screen: two masks in the colours of their cloaks, the first lit, the second in the
    /// shade with the button that wakes it. Holding Start on a pad steps in beside the other one, holding it again steps back.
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
        HoldToSkip _hold = new HoldToSkip(HoldTime);
        Gamepad _holding;
        RectTransform _row;
        Image _ring;
        CanvasGroup _button;
        PenText _words;
        float _in;

        public int Count => _roster.PlayerCount;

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
            DrawStart(button, glyphs, 54f);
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

        void Update()
        {
            // The pages before a stage belong to those who stand here now.
            bool free = !Echo.World.StageTravel.IsTravelling;
            foreach (Gamepad pad in Gamepad.all)
            {
                if (free && pad.startButton.wasPressedThisFrame && (_roster.PlayerCount == 1 || _roster.PlayerIndexOf(pad) == 1))
                {
                    _holding = pad;
                }
            }

            bool held = free && _holding != null && _holding.added && _holding.startButton.isPressed;
            if (_hold.Tick(held && _holding.startButton.wasPressedThisFrame, held, Time.unscaledDeltaTime))
            {
                if (_roster.PlayerCount > 1 ? _roster.TryLeave(1) : _roster.TryJoin(_holding, out _))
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
            bool pad = Gamepad.all.Count > 0;
            _button.alpha = !pad ? 0f : Mathf.Lerp(0.6f + 0.4f * breath, 0.3f, _in);
            string words = !pad ? PadWords : _roster.PlayerCount > 1 ? LeaveWords : JoinWords;
            if (_words.text != words)
            {
                _words.text = words;
            }

            // Without a button before them they stand right beside the mask.
            float beside = Apart * 0.5f + Size * (pad ? 0.86f : 0.5f) + (pad ? 40f : 20f);
            _words.rectTransform.anchoredPosition = new Vector2(beside + _words.rectTransform.sizeDelta.x * 0.5f, -Size * 0.12f);
            InkUi.Fade(_words, pad && _roster.PlayerCount < 2 ? 0.95f : 0.5f);
        }
    }
}
