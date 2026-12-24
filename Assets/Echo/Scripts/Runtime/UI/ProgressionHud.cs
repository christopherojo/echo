using System.Collections.Generic;
using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// Shared level bar at top-center + non-blocking per-player 1-of-3 upgrade cards under each player's health bar (D63).
    /// Each player picks independently on their own assigned keyboard (1/2/3) or gamepad (D-pad Left/Up/Right) without
    /// ever pausing or interrupting the other player.
    /// </summary>
    public sealed class ProgressionHud : MonoBehaviour
    {
        static readonly Color BarBackColor = new Color(0.08f, 0.06f, 0.12f, 0.72f);
        static readonly Color BarFillColor = new Color(0.76f, 0.56f, 1f, 0.95f);
        static readonly Color CardBackColor = new Color(0.1f, 0.08f, 0.16f, 0.86f);
        static readonly Color HeaderColor = new Color(1f, 0.9f, 0.48f);

        PlayerJoinManager _joinManager;
        Font _font;

        RectTransform _barRoot;
        Image _barFill;
        Text _barLabel;

        readonly ChoiceStrip[] _strips = new ChoiceStrip[PlayerDeviceRoster.MaxPlayers];

        public void Initialize(PlayerJoinManager joinManager)
        {
            _joinManager = joinManager;
        }

        void Awake()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildSharedBar();
            for (int i = 0; i < _strips.Length; i++)
            {
                _strips[i] = BuildChoiceStrip(i);
            }
        }

        void Update()
        {
            if (_joinManager == null || GamePause.IsPaused)
            {
                return;
            }

            SharedProgression prog = JourneyProgression.Current;
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            for (int i = 0; i < players.Count && i < _strips.Length; i++)
            {
                PlayerController player = players[i];
                if (player == null || player.InputSource == null || prog.PendingCountFor(i) <= 0)
                {
                    continue;
                }

                int picked = ReadPlayerChoiceInput(player.InputSource);
                if (picked >= 0)
                {
                    PickForPlayer(i, picked);
                }
            }
        }

        void LateUpdate()
        {
            if (_joinManager == null)
            {
                _barRoot.gameObject.SetActive(false);
                return;
            }

            SharedProgression prog = JourneyProgression.Current;
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            bool hasPlayers = players != null && players.Count > 0;
            _barRoot.gameObject.SetActive(hasPlayers);
            if (!hasPlayers)
            {
                return;
            }

            float fraction = prog.ProgressFraction;
            _barFill.rectTransform.anchorMax = new Vector2(fraction, 1f);
            _barLabel.text = prog.IsMaxLevel
                ? $"LV. {prog.Level}  ·  MAX"
                : $"LV. {prog.Level}  ·  {prog.Memory} / {prog.MemoryForNextLevel}";

            for (int i = 0; i < _strips.Length; i++)
            {
                ChoiceStrip strip = _strips[i];
                bool activePlayer = i < players.Count && players[i] != null;
                IReadOnlyList<UpgradeKind> offer = activePlayer ? prog.CurrentOfferFor(i) : null;
                bool show = offer != null && offer.Count > 0;
                if (strip.Root.gameObject.activeSelf != show)
                {
                    strip.Root.gameObject.SetActive(show);
                }

                if (!show)
                {
                    continue;
                }

                int pending = prog.PendingCountFor(i);
                strip.Header.text = pending > 1
                    ? $"LEVEL UP! ({pending} picks)"
                    : "LEVEL UP! Pick an upgrade";

                bool usesGamepad = HasDevice<Gamepad>(players[i].InputSource) && !HasDevice<Keyboard>(players[i].InputSource);
                string[] badges = usesGamepad ? new[] { "[←]", "[↑]", "[→]" } : new[] { "[1]", "[2]", "[3]" };
                for (int c = 0; c < strip.Cards.Length; c++)
                {
                    bool hasCard = c < offer.Count;
                    strip.Cards[c].gameObject.SetActive(hasCard);
                    if (hasCard)
                    {
                        UpgradeKind kind = offer[c];
                        strip.CardLabels[c].text = $"{badges[c]} {PlayerUpgrades.Title(kind)} — {PlayerUpgrades.Summary(kind, prog.Config)}";
                    }
                }
            }
        }

        /// <summary>Applies option <paramref name="optionIndex"/> (0..2) for <paramref name="playerIndex"/> right now.</summary>
        public bool PickForPlayer(int playerIndex, int optionIndex)
        {
            SharedProgression prog = JourneyProgression.Current;
            if (!prog.TryPick(playerIndex, optionIndex, out UpgradeKind chosen))
            {
                return false;
            }

            if (_joinManager != null && playerIndex >= 0 && playerIndex < _joinManager.Players.Count)
            {
                PlayerController player = _joinManager.Players[playerIndex];
                if (player != null)
                {
                    player.ApplyUpgrades(prog.UpgradesFor(playerIndex), grantNew: true);
                    SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.75f, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: player.transform.position);
                    FloatingText.Spawn(player.transform.position + Vector3.up * 2.7f,
                        PlayerUpgrades.Summary(chosen, prog.Config), HeaderColor);
                }
            }

            return true;
        }

        /// <summary>True if the 1-of-3 upgrade strip is currently shown for <paramref name="playerIndex"/>.</summary>
        public bool IsShowingOfferFor(int playerIndex) =>
            playerIndex >= 0 && playerIndex < _strips.Length && _strips[playerIndex].Root.gameObject.activeSelf;

        static int ReadPlayerChoiceInput(PlayerInputSource input)
        {
            IReadOnlyList<InputDevice> devices = input.Devices;
            for (int i = 0; i < devices.Count; i++)
            {
                if (devices[i] is Keyboard kb)
                {
                    if (kb.digit1Key.wasPressedThisFrame) return 0;
                    if (kb.digit2Key.wasPressedThisFrame) return 1;
                    if (kb.digit3Key.wasPressedThisFrame) return 2;
                }
                else if (devices[i] is Gamepad pad)
                {
                    if (pad.dpad.left.wasPressedThisFrame) return 0;
                    if (pad.dpad.up.wasPressedThisFrame) return 1;
                    if (pad.dpad.right.wasPressedThisFrame) return 2;
                }
            }

            return -1;
        }

        static bool HasDevice<T>(PlayerInputSource input) where T : InputDevice
        {
            if (input == null)
            {
                return false;
            }

            IReadOnlyList<InputDevice> devices = input.Devices;
            for (int i = 0; i < devices.Count; i++)
            {
                if (devices[i] is T)
                {
                    return true;
                }
            }

            return false;
        }

        void BuildSharedBar()
        {
            _barRoot = new GameObject("Shared Level Bar", typeof(RectTransform)).GetComponent<RectTransform>();
            _barRoot.SetParent(transform, false);
            _barRoot.anchorMin = _barRoot.anchorMax = _barRoot.pivot = new Vector2(0.5f, 1f);
            _barRoot.anchoredPosition = new Vector2(0f, -24f);
            _barRoot.sizeDelta = new Vector2(300f, 18f);

            Image back = CreateImage("Back", _barRoot, BarBackColor);
            _barFill = CreateImage("Fill", _barRoot, BarFillColor);
            _barFill.rectTransform.offsetMin = new Vector2(2f, 2f);
            _barFill.rectTransform.offsetMax = new Vector2(-2f, -2f);
            _barFill.rectTransform.anchorMin = Vector2.zero;
            _barFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            back.raycastTarget = _barFill.raycastTarget = false;

            _barLabel = CreateText("Label", _barRoot, 18, TextAnchor.UpperCenter, Color.white);
            _barLabel.rectTransform.anchorMin = new Vector2(0f, 0f);
            _barLabel.rectTransform.anchorMax = new Vector2(1f, 0f);
            _barLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
            _barLabel.rectTransform.sizeDelta = new Vector2(0f, 24f);
            _barLabel.rectTransform.anchoredPosition = new Vector2(0f, -2f);
        }

        ChoiceStrip BuildChoiceStrip(int playerIndex)
        {
            bool left = playerIndex % 2 == 0;
            var root = new GameObject($"Upgrade Strip P{playerIndex + 1}", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(transform, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(left ? 0f : 1f, 1f);
            root.anchoredPosition = new Vector2(left ? 32f : -32f, -124f);
            root.sizeDelta = new Vector2(360f, 146f);

            Text header = CreateText("Header", root, 18, left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, HeaderColor);
            header.rectTransform.anchorMin = new Vector2(0f, 1f);
            header.rectTransform.anchorMax = new Vector2(1f, 1f);
            header.rectTransform.pivot = new Vector2(0.5f, 1f);
            header.rectTransform.anchoredPosition = Vector2.zero;
            header.rectTransform.sizeDelta = new Vector2(0f, 24f);

            var cards = new RectTransform[SharedProgression.ChoicesPerOffer];
            var labels = new Text[SharedProgression.ChoicesPerOffer];
            for (int c = 0; c < SharedProgression.ChoicesPerOffer; c++)
            {
                var card = new GameObject($"Choice {c + 1}", typeof(RectTransform)).GetComponent<RectTransform>();
                card.SetParent(root, false);
                card.anchorMin = new Vector2(0f, 1f);
                card.anchorMax = new Vector2(1f, 1f);
                card.pivot = new Vector2(0.5f, 1f);
                card.anchoredPosition = new Vector2(0f, -28f - c * 38f);
                card.sizeDelta = new Vector2(0f, 34f);

                Image bg = CreateImage("Bg", card, CardBackColor);
                bg.raycastTarget = false;

                Text label = CreateText("Text", card, 17, TextAnchor.MiddleLeft, Color.white);
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = new Vector2(10f, 0f);
                label.rectTransform.offsetMax = new Vector2(-10f, 0f);

                cards[c] = card;
                labels[c] = label;
            }

            root.gameObject.SetActive(false);
            return new ChoiceStrip { Root = root, Header = header, Cards = cards, CardLabels = labels };
        }

        static Image CreateImage(string name, RectTransform parent, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
            image.color = color;
            return image;
        }

        Text CreateText(string name, RectTransform parent, int size, TextAnchor align, Color color)
        {
            var text = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
            text.rectTransform.SetParent(parent, false);
            text.font = _font;
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.alignment = align;
            text.color = color;
            text.raycastTarget = false;
            text.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.85f);
            return text;
        }

        sealed class ChoiceStrip
        {
            public RectTransform Root;
            public Text Header;
            public RectTransform[] Cards;
            public Text[] CardLabels;
        }
    }
}
