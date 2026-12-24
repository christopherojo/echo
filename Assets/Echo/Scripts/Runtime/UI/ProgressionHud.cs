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
    /// Shared level bar at top-center + toggleable non-blocking per-player 1-of-3 upgrade drawers under each player's
    /// health bar (D63). When a level-up is earned, a compact pulsing badge appears on that player's side; pressing
    /// [Tab] (Keyboard) or [D-pad Down] (Gamepad) opens ONLY that player's upgrade drawer without ever pausing
    /// or interrupting the other player.
    /// </summary>
    public sealed class ProgressionHud : MonoBehaviour
    {
        static readonly Color BarBackColor = new Color(0.024f, 0.055f, 0.114f, 0.80f);
        static readonly Color BarFillColor = new Color(1f, 0.80f, 0.47f, 0.96f);
        static readonly Color CardBackColor = new Color(0.024f, 0.055f, 0.114f, 0.90f);
        static readonly Color GoldHairlineColor = new Color(0.871f, 0.718f, 0.471f, 0.78f);
        static readonly Color P1Accent = new Color(1f, 0.780f, 0.467f, 1f);
        static readonly Color P2Accent = new Color(0.467f, 0.929f, 0.980f, 1f);
        static readonly Color IvoryText = new Color(1f, 0.961f, 0.875f, 1f);
        static readonly Color HeaderColor = P1Accent;

        PlayerJoinManager _joinManager;
        Font _font;

        RectTransform _barRoot;
        Image _barFill;
        Text _barLabel;

        readonly ChoiceStrip[] _strips = new ChoiceStrip[PlayerDeviceRoster.MaxPlayers];
        readonly bool[] _drawerOpen = new bool[PlayerDeviceRoster.MaxPlayers];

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
                    _drawerOpen[i] = false;
                    continue;
                }

                if (ReadToggleDrawerInput(player.InputSource))
                {
                    _drawerOpen[i] = !_drawerOpen[i];
                    continue;
                }

                if (_drawerOpen[i])
                {
                    int picked = ReadPlayerChoiceInput(player.InputSource);
                    if (picked >= 0)
                    {
                        PickForPlayer(i, picked);
                    }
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
                bool hasOffer = offer != null && offer.Count > 0;
                if (!hasOffer)
                {
                    _drawerOpen[i] = false;
                    strip.BadgeRoot.gameObject.SetActive(false);
                    strip.DrawerRoot.gameObject.SetActive(false);
                    continue;
                }

                bool usesGamepad = HasDevice<Gamepad>(players[i].InputSource) && !HasDevice<Keyboard>(players[i].InputSource);
                int pending = prog.PendingCountFor(i);
                string toggleKey = usesGamepad ? "D-pad ↓" : "Tab";

                strip.BadgeRoot.gameObject.SetActive(!_drawerOpen[i]);
                strip.DrawerRoot.gameObject.SetActive(_drawerOpen[i]);

                if (!_drawerOpen[i])
                {
                    float pulse = 0.86f + 0.14f * Mathf.Sin(Time.unscaledTime * 5f);
                    strip.BadgeBg.color = CardBackColor;
                    Color accent = i % 2 == 0 ? P1Accent : P2Accent;
                    strip.BadgeAccent.color = accent * pulse;
                    strip.BadgeLabel.color = accent;
                    strip.BadgeLabel.text = pending > 1
                        ? $"◆ LEVEL UP ({pending}) · [{toggleKey}]"
                        : $"◆ LEVEL UP · [{toggleKey}]";
                    continue;
                }

                strip.Header.text = pending > 1
                    ? $"UPGRADES ({pending}) · [{toggleKey}]"
                    : $"CHOOSE UPGRADE · [{toggleKey}]";

                string[] badges = usesGamepad ? new[] { "[←]", "[↑]", "[→]" } : new[] { "[1]", "[2]", "[3]" };
                for (int c = 0; c < strip.Cards.Length; c++)
                {
                    bool hasCard = c < offer.Count;
                    strip.Cards[c].gameObject.SetActive(hasCard);
                    if (hasCard)
                    {
                        UpgradeKind kind = offer[c];
                        strip.CardLabels[c].text = $"{badges[c]}  {PlayerUpgrades.Title(kind)}  ·  {PlayerUpgrades.Summary(kind, prog.Config)}";
                    }
                }
            }
        }

        /// <summary>Opens or closes <paramref name="playerIndex"/>'s upgrade drawer directly.</summary>
        public void SetDrawerOpen(int playerIndex, bool open)
        {
            if (playerIndex >= 0 && playerIndex < _drawerOpen.Length)
            {
                _drawerOpen[playerIndex] = open && JourneyProgression.Current.PendingCountFor(playerIndex) > 0;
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

            if (prog.PendingCountFor(playerIndex) == 0 && playerIndex >= 0 && playerIndex < _drawerOpen.Length)
            {
                _drawerOpen[playerIndex] = false;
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

        /// <summary>True if <paramref name="playerIndex"/> has a pending upgrade indicator (badge or open drawer).</summary>
        public bool IsShowingOfferFor(int playerIndex) =>
            playerIndex >= 0 && playerIndex < _strips.Length
            && (_strips[playerIndex].BadgeRoot.gameObject.activeSelf || _strips[playerIndex].DrawerRoot.gameObject.activeSelf);

        /// <summary>True while <paramref name="playerIndex"/>'s 1-of-3 upgrade drawer is actively expanded.</summary>
        public bool IsDrawerOpenFor(int playerIndex) =>
            playerIndex >= 0 && playerIndex < _drawerOpen.Length && _drawerOpen[playerIndex];

        static bool ReadToggleDrawerInput(PlayerInputSource input)
        {
            IReadOnlyList<InputDevice> devices = input.Devices;
            for (int i = 0; i < devices.Count; i++)
            {
                if (devices[i] is Keyboard kb && kb.tabKey.wasPressedThisFrame)
                {
                    return true;
                }

                if (devices[i] is Gamepad pad && pad.dpad.down.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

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
            CreateGoldHairlines(_barRoot, 1f);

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
            float anchorX = left ? 0f : 1f;
            float posX = left ? 32f : -32f;
            Color accent = left ? P1Accent : P2Accent;

            // Compact level-up notification badge (shown when pending & drawer is collapsed).
            var badgeRoot = new GameObject($"Upgrade Badge P{playerIndex + 1}", typeof(RectTransform)).GetComponent<RectTransform>();
            badgeRoot.SetParent(transform, false);
            badgeRoot.anchorMin = badgeRoot.anchorMax = badgeRoot.pivot = new Vector2(anchorX, 1f);
            badgeRoot.anchoredPosition = new Vector2(posX, -124f);
            badgeRoot.sizeDelta = new Vector2(310f, 34f);

            Image badgeBg = CreateImage("Bg", badgeRoot, CardBackColor);
            badgeBg.raycastTarget = false;
            CreateGoldHairlines(badgeRoot, 1.5f);
            Image badgeAccent = CreateAccentStripe(badgeRoot, accent);
            Text badgeLabel = CreateText("Label", badgeRoot, 17, TextAnchor.MiddleCenter, accent);
            badgeLabel.rectTransform.anchorMin = Vector2.zero;
            badgeLabel.rectTransform.anchorMax = Vector2.one;
            badgeLabel.rectTransform.offsetMin = new Vector2(12f, 0f);
            badgeLabel.rectTransform.offsetMax = new Vector2(-10f, 0f);
            badgeRoot.gameObject.SetActive(false);

            // Expanded 1-of-3 side drawer (shown only while that player opens it).
            var drawerRoot = new GameObject($"Upgrade Drawer P{playerIndex + 1}", typeof(RectTransform)).GetComponent<RectTransform>();
            drawerRoot.SetParent(transform, false);
            drawerRoot.anchorMin = drawerRoot.anchorMax = drawerRoot.pivot = new Vector2(anchorX, 1f);
            drawerRoot.anchoredPosition = new Vector2(posX, -124f);
            drawerRoot.sizeDelta = new Vector2(390f, 160f);

            Text header = CreateText("Header", drawerRoot, 17, left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, accent);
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
                card.SetParent(drawerRoot, false);
                card.anchorMin = new Vector2(0f, 1f);
                card.anchorMax = new Vector2(1f, 1f);
                card.pivot = new Vector2(0.5f, 1f);
                card.anchoredPosition = new Vector2(0f, -28f - c * 42f);
                card.sizeDelta = new Vector2(0f, 36f);

                Image bg = CreateImage("Bg", card, CardBackColor);
                bg.raycastTarget = false;
                CreateGoldHairlines(card, 1.5f);
                CreateAccentStripe(card, accent);

                Text label = CreateText("Text", card, 17, TextAnchor.MiddleLeft, IvoryText);
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = new Vector2(14f, 0f);
                label.rectTransform.offsetMax = new Vector2(-10f, 0f);

                cards[c] = card;
                labels[c] = label;
            }

            drawerRoot.gameObject.SetActive(false);
            return new ChoiceStrip
            {
                BadgeRoot = badgeRoot,
                BadgeBg = badgeBg,
                BadgeAccent = badgeAccent,
                BadgeLabel = badgeLabel,
                DrawerRoot = drawerRoot,
                Header = header,
                Cards = cards,
                CardLabels = labels,
            };
        }

        static void CreateGoldHairlines(RectTransform parent, float thickness)
        {
            CreateHairlineEdge("Gold Border Top", parent, top: true, thickness);
            CreateHairlineEdge("Gold Border Bottom", parent, top: false, thickness);
        }

        static void CreateHairlineEdge(string name, RectTransform parent, bool top, float thickness)
        {
            var line = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            line.rectTransform.SetParent(parent, false);
            line.rectTransform.anchorMin = new Vector2(0f, top ? 1f : 0f);
            line.rectTransform.anchorMax = new Vector2(1f, top ? 1f : 0f);
            line.rectTransform.pivot = new Vector2(0.5f, top ? 1f : 0f);
            line.rectTransform.anchoredPosition = Vector2.zero;
            line.rectTransform.sizeDelta = new Vector2(0f, thickness);
            line.color = GoldHairlineColor;
            line.raycastTarget = false;
        }

        static Image CreateAccentStripe(RectTransform parent, Color color)
        {
            var stripe = new GameObject("Accent", typeof(RectTransform)).AddComponent<Image>();
            stripe.rectTransform.SetParent(parent, false);
            stripe.rectTransform.anchorMin = new Vector2(0f, 0f);
            stripe.rectTransform.anchorMax = new Vector2(0f, 1f);
            stripe.rectTransform.pivot = new Vector2(0f, 0.5f);
            stripe.rectTransform.anchoredPosition = Vector2.zero;
            stripe.rectTransform.sizeDelta = new Vector2(4f, 0f);
            stripe.color = color;
            stripe.raycastTarget = false;
            return stripe;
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
            public RectTransform BadgeRoot;
            public Image BadgeBg;
            public Image BadgeAccent;
            public Text BadgeLabel;
            public RectTransform DrawerRoot;
            public Text Header;
            public RectTransform[] Cards;
            public Text[] CardLabels;
        }
    }
}
