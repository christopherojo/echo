using System.Collections.Generic;
using Echo.Audio;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// How far the party has come, and what each of them may choose (D63), all in pictures. At the top in the middle their level
    /// in a ring that fills; when it is full a blossom opens behind it. Below it hang the buds of the way: a boss that lets the
    /// party grow further opens the next one, and a ring that is full before that breathes and waits. Then a blossom waits under the mask of everyone who has
    /// something to choose. Their own button (Tab, D-pad down) opens three pictures below it and nobody else's, and puts them away
    /// again whenever they like: the blossom with the button on it moves beside the three meanwhile. Choosing never stops the
    /// game, and what was chosen flies to the mask.
    /// While something waits, a quiet gold ring grows from that player's feet and fades, and the level breathes a little (N324). The first choice of all is a
    /// lesson: its buttons flash until it is made, and after a while what is to be chosen glows (N323).
    /// </summary>
    public sealed class ProgressionHud : MonoBehaviour
    {
        const float LevelDown = 72f;
        const float ChosenTime = 0.75f;

        // The buds under the ring: how far from its middle, and how far apart (degrees).
        const float BudReach = 66f, BudStep = 27f;

        readonly Offer[] _offers = new Offer[PlayerDeviceRoster.MaxPlayers];
        readonly bool[] _drawerOpen = new bool[PlayerDeviceRoster.MaxPlayers];
        readonly float[] _firstWaits = new float[PlayerDeviceRoster.MaxPlayers];
        readonly WaitingGlow[] _glows = new WaitingGlow[PlayerDeviceRoster.MaxPlayers];
        float _waiting;

        PlayerJoinManager _joinManager;
        EchoGlyphs _glyphs;
        RectTransform _level;
        Image _levelRing;
        Image _levelLight;
        NumeralGraphic _levelNumber;
        OpeningBlossom _levelBlossom;
        Image[] _buds = new Image[0];
        SharedProgression _shownProgress;
        int _shownCap;
        float _sinceCap = 100f;
        int _shownLevel = -1;
        float _shownShare;
        float _sinceLevel = 100f;

        public void Initialize(PlayerJoinManager joinManager)
        {
            _joinManager = joinManager;
        }

        void Awake()
        {
            _glyphs = EchoGlyphs.Load();
            BuildLevel();
            for (int i = 0; i < _offers.Length; i++)
            {
                _offers[i] = new Offer(transform, i, _glyphs);
            }
        }

        void OnDisable()
        {
            foreach (WaitingGlow glow in _glows)
            {
                if (glow != null)
                {
                    glow.Hide();
                }
            }
        }

        /// <summary>Somebody who has never chosen has let it wait for so long that it glows.</summary>
        public bool IsGlowing(int playerIndex) => _firstWaits[playerIndex] >= JourneyProgression.Current.Config.GlowAfter;

        /// <summary>The ring of light round that player; null until something has waited for them.</summary>
        public WaitingGlow GlowOf(int playerIndex) => _glows[playerIndex];

        void Update()
        {
            if (_joinManager == null || GamePause.IsPaused)
            {
                return;
            }

            SharedProgression prog = JourneyProgression.Current;
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            for (int i = 0; i < players.Count && i < _offers.Length; i++)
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
            IReadOnlyList<PlayerController> players = _joinManager != null ? _joinManager.Players : null;
            bool anyone = players != null && players.Count > 0;
            _level.gameObject.SetActive(anyone);
            if (!anyone)
            {
                return;
            }

            SharedProgression progress = JourneyProgression.Current;
            bool anyWaits = false;
            for (int i = 0; i < _offers.Length; i++)
            {
                PlayerController player = i < players.Count ? players[i] : null;
                IReadOnlyList<UpgradeKind> offer = player != null ? progress.CurrentOfferFor(i) : null;
                bool any = offer != null && offer.Count > 0;
                _drawerOpen[i] &= any;
                bool first = any && progress.IsFirstChoiceDue(i);
                _firstWaits[i] = first ? _firstWaits[i] + Time.deltaTime : 0f;
                anyWaits |= any;
                _offers[i].Show(player, offer, progress, i, _drawerOpen[i], first, first && IsGlowing(i), Time.deltaTime);
                ShowGlow(i, any && !player.IsDead ? player : null, first && IsGlowing(i));
            }

            _waiting = Mathf.MoveTowards(_waiting, anyWaits ? 1f : 0f, Time.deltaTime * 1.5f);
            ShowLevel(progress);
        }

        void ShowGlow(int index, PlayerController player, bool strong)
        {
            if (player == null)
            {
                if (_glows[index] != null)
                {
                    _glows[index].Hide();
                }

                return;
            }

            if (_glows[index] == null)
            {
                _glows[index] = WaitingGlow.Create($"Waiting Glow {index + 1}");
            }

            _glows[index].Show(player.transform.position, strong);
        }

        void ShowLevel(SharedProgression progress)
        {
            if (_shownLevel != progress.Level)
            {
                // The first time it is simply there.
                _sinceLevel = progress.Level > _shownLevel && _shownLevel >= 0 ? 0f : 100f;
                _shownShare = _shownLevel < 0 ? progress.ProgressFraction : 0f;
                _shownLevel = progress.Level;
                _levelNumber.Value = progress.Level;
            }

            ShowCap(progress);
            _sinceLevel += Time.deltaTime;
            _shownShare = Mathf.MoveTowards(_shownShare, progress.ProgressFraction, Time.deltaTime * 0.9f);
            _levelRing.fillAmount = _shownShare;
            float flare = 1f - InkUi.Out(_sinceLevel / 1.1f);
            _levelNumber.transform.localScale = Vector3.one * (1f + 0.45f * flare);
            float further = 1f - InkUi.Out(_sinceCap / 2.4f);
            float open = InkUi.Part(_sinceLevel, 0f, 0.8f) * (1f - InkUi.Part(_sinceLevel, 1.7f, 0.5f));
            _levelBlossom.Open(Mathf.Max(open, InkUi.Part(_sinceCap, 0f, 0.8f) * (1f - InkUi.Part(_sinceCap, 2.6f, 0.6f))));
            // Full, and nothing more fits in until the way goes on.
            bool waits = progress.IsHeld && _shownShare >= 1f;
            float breath = waits ? 0.5f + 0.5f * Mathf.Sin(Time.time * 2.6f) : 0f;
            _levelRing.color = Color.Lerp(InkUi.Gold, InkUi.Cream, 0.7f * breath);
            float light = progress.IsMaxLevel && !progress.IsHeld ? 0.3f : 0.14f + 0.2f * breath;
            light += _waiting * (0.12f + 0.12f * Mathf.Sin(Time.time * 2.2f));
            InkUi.Fade(_levelLight, Mathf.Clamp01(light + 0.6f * flare + 0.7f * further));
        }

        /// <summary>One bud for every part of the way; those the party has reached are open and gold.</summary>
        void ShowCap(SharedProgression progress)
        {
            if (_shownProgress != progress)
            {
                // Another journey, or the first look at this one: it is simply there.
                _shownProgress = progress;
                _shownCap = progress.Cap;
                BuildBuds(progress.Config.Caps.Length > 0 ? progress.Config.Caps.Length + 1 : 0);
            }

            _sinceCap = progress.Cap > _shownCap ? 0f : _sinceCap + Time.deltaTime;
            _shownCap = progress.Cap;
            for (int i = 0; i < _buds.Length; i++)
            {
                bool reached = CapOf(progress.Config, i) <= progress.Cap;
                bool last = reached && (i == _buds.Length - 1 || CapOf(progress.Config, i + 1) > progress.Cap);
                float flare = last ? 1f - InkUi.Out(_sinceCap / 1.8f) : 0f;
                _buds[i].color = reached
                    ? Color.Lerp(InkUi.Gold, InkUi.Cream, flare)
                    : Alpha(Color.Lerp(InkUi.Night, InkUi.Cream, 0.4f), 0.85f);
                _buds[i].transform.localScale = Vector3.one * (reached ? 1f + 1.8f * flare : 0.72f);
            }
        }

        static int CapOf(ProgressionConfig config, int bud) => bud == 0 ? config.FirstCap : config.Caps[bud - 1].Level;

        void BuildBuds(int count)
        {
            foreach (Image bud in _buds)
            {
                Destroy(bud.gameObject);
            }

            _buds = new Image[count];
            for (int i = 0; i < count; i++)
            {
                float turn = ((i - (count - 1) * 0.5f) * BudStep - 90f) * Mathf.Deg2Rad;
                _buds[i] = InkUi.Picture("Bud", _level, _glyphs.Diamond, InkUi.Gold, Mathf.Cos(turn) * BudReach, Mathf.Sin(turn) * BudReach, 26f, 26f);
            }
        }

        /// <summary>Opens or closes <paramref name="playerIndex"/>'s three choices.</summary>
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

            if (prog.PendingCountFor(playerIndex) == 0)
            {
                _drawerOpen[playerIndex] = false;
            }

            _offers[playerIndex].Chosen(_glyphs.GainOf(chosen), optionIndex);
            if (_joinManager != null && playerIndex < _joinManager.Players.Count)
            {
                PlayerController player = _joinManager.Players[playerIndex];
                if (player != null)
                {
                    player.ApplyUpgrades(prog.UpgradesFor(playerIndex), grantNew: true);
                    SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.75f, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: player.transform.position);
                }
            }

            return true;
        }

        /// <summary>True if <paramref name="playerIndex"/> has something to choose, whether the three are open or not.</summary>
        public bool IsShowingOfferFor(int playerIndex) => playerIndex >= 0 && playerIndex < _offers.Length && _offers[playerIndex].IsShown;

        /// <summary>True while <paramref name="playerIndex"/>'s three choices are open.</summary>
        public bool IsDrawerOpenFor(int playerIndex) => playerIndex >= 0 && playerIndex < _drawerOpen.Length && _drawerOpen[playerIndex];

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

        void BuildLevel()
        {
            _level = InkUi.Child<RectTransform>("Party Level", transform);
            _level.anchorMin = _level.anchorMax = new Vector2(0.5f, 1f);
            _level.anchoredPosition = new Vector2(0f, -LevelDown);
            _level.sizeDelta = Vector2.zero;
            InkUi.Picture("Blot", _level, _glyphs.Blot, Alpha(InkUi.Night, 0.9f), 0f, 0f, 136f, 136f);
            for (int side = -1; side <= 1; side += 2)
            {
                Image twig = InkUi.Picture("Twig", _level, _glyphs.Twig, Alpha(Color.Lerp(InkUi.Gold, InkUi.Cream, 0.3f), 0.75f), side * 134f, -2f, 184f, 46f);
                twig.transform.localScale = new Vector3(side, 1f, 1f);
            }

            _levelLight = InkUi.Picture("Light", _level, _glyphs.Glow, InkUi.Gold, 0f, 0f, 220f, 220f);
            _levelBlossom = OpeningBlossom.Create(_level, _glyphs, 0f, 0f, 176f);
            InkUi.Picture("Ring Empty", _level, _glyphs.Ring, Color.Lerp(InkUi.Night, InkUi.Cream, 0.25f), 0f, 0f, 108f, 108f);
            _levelRing = InkUi.Picture("Ring", _level, _glyphs.Ring, InkUi.Gold, 0f, 0f, 108f, 108f);
            _levelRing.type = Image.Type.Filled;
            _levelRing.fillMethod = Image.FillMethod.Radial360;
            _levelRing.fillOrigin = (int)Image.Origin360.Top;
            _levelNumber = InkUi.Child<NumeralGraphic>("Number", _level);
            InkUi.Place(_levelNumber, 0f, 0f, 10f, 60f);
            _levelNumber.Init(_glyphs.Numerals, 0.5f);
            _levelNumber.color = InkUi.Gold;
        }

        static Color Alpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        /// <summary>What one player may choose, in their corner below the mask.</summary>
        sealed class Offer
        {
            const float BadgeDown = 198f;
            const float ChoicesDown = 266f;
            const float Step = 206f;

            /// <summary>How often a button flashes that somebody still has to find (1/s).</summary>
            const float Flashes = 1.4f;

            /// <summary>In a corner at the bottom the words under the three would lie on the health below them.</summary>
            const float ChoicesUp = 346f;

            /// <summary>How far the blossom moves to stand beside the three, inwards and down.</summary>
            const float BesideIn = 542f, BesideDown = 68f;

            readonly EchoGlyphs _glyphs;
            readonly HudCorner _corner;
            readonly RectTransform _badge;
            readonly RectTransform _drawer;
            readonly Image _light;
            readonly OpeningBlossom _blossom;
            readonly Image _spot;
            readonly Image _button;
            readonly NumeralGraphic _count;
            readonly PenText _close;
            readonly Choice[] _choices = new Choice[SharedProgression.ChoicesPerOffer];
            readonly Image _chosen;

            float _time;
            float _here;
            float _open;
            float _glow;
            float _sinceChosen = 100f;
            Vector2 _chosenFrom;

            public Offer(Transform hud, int player, EchoGlyphs glyphs)
            {
                _glyphs = glyphs;
                _corner = new HudCorner(hud, player, $"Choices P{player + 1}");
                _badge = InkUi.Child<RectTransform>("Waiting", _corner.Root);
                InkUi.Place(_badge, 0f, 0f, 0f, 0f);
                _drawer = InkUi.Child<RectTransform>("Three", _corner.Root);
                InkUi.Place(_drawer, 0f, 0f, 0f, 0f);

                Vector2 at = _corner.At(92f, BadgeDown);
                InkUi.Picture("Blot", _badge, glyphs.Blot, Alpha(InkUi.Night, 0.88f), at.x, at.y, 92f, 92f);
                _light = InkUi.Picture("Light", _badge, glyphs.Glow, InkUi.Gold, at.x, at.y, 150f, 150f);
                _blossom = OpeningBlossom.Create(_badge, glyphs, at.x, at.y, 68f);
                Vector2 beside = _corner.At(154f, BadgeDown + 2f);
                _spot = InkUi.Picture("Spot", _badge, glyphs.Blot, Alpha(InkUi.Night, 0f), beside.x, beside.y, 86f, 86f);
                _button = InkUi.Picture("Button", _badge, null, InkUi.Cream, beside.x, beside.y, 44f, 44f);
                Vector2 above = _corner.At(126f, BadgeDown - 28f);
                _count = InkUi.Child<NumeralGraphic>("How Many", _badge);
                InkUi.Place(_count, above.x, above.y, 10f, 34f);
                _count.Init(glyphs.Numerals, 0.5f);
                _count.color = InkUi.Cream;
                _close = SymbolNames.Write(_badge, "Close", InkUi.Cream, beside.x, beside.y - 36f, 90f, 22);

                for (int i = 0; i < _choices.Length; i++)
                {
                    // One, two, three from left to right for both, as the buttons are.
                    int place = player % 2 == 0 ? i : _choices.Length - 1 - i;
                    _choices[i] = new Choice(_drawer, glyphs, _corner.At(108f + place * Step, HudCorner.IsBelow(player) ? ChoicesUp : ChoicesDown));
                }

                _chosen = InkUi.Picture("Chosen", _corner.Root, null, InkUi.Gold, 0f, 0f, 96f, 96f);
                _badge.gameObject.SetActive(false);
                _drawer.gameObject.SetActive(false);
            }

            public bool IsShown { get; private set; }

            public void Chosen(Sprite picture, int option)
            {
                _chosen.sprite = picture;
                _chosenFrom = option >= 0 && option < _choices.Length ? _choices[option].At : _corner.At(92f, BadgeDown);
                _sinceChosen = 0f;
            }

            public void Show(PlayerController player, IReadOnlyList<UpgradeKind> offer, SharedProgression progress, int index, bool open, bool first, bool glows, float deltaTime)
            {
                bool any = offer != null && offer.Count > 0;
                IsShown = any;
                _time += deltaTime;
                _here = any ? Mathf.MoveTowards(_here, 1f, deltaTime * 1.6f) : 0f;
                _open = open ? Mathf.MoveTowards(_open, 1f, deltaTime * 4.5f) : 0f;
                _badge.gameObject.SetActive(any);
                _badge.anchoredPosition = open ? _corner.At(BesideIn, BesideDown) : Vector2.zero;
                _close.enabled = open && SymbolNames.Shown;
                _drawer.gameObject.SetActive(open);
                Fly(deltaTime);
                if (!any)
                {
                    return;
                }

                PadInHand pad = HudCorner.InHand(player.InputSource);
                int waiting = progress.PendingCountFor(index);
                float breath = 0.5f + 0.5f * Mathf.Sin(_time * 3.4f);
                _blossom.Open(_here);
                _glow = Mathf.MoveTowards(_glow, glows ? 1f : 0f, deltaTime);
                InkUi.Fade(_light, _here * Mathf.Lerp(0.3f + 0.35f * breath, 0.7f + 0.3f * breath, _glow));
                _light.transform.localScale = Vector3.one * (1f + _glow * (1.4f + 0.4f * breath));
                float flash = first ? Mathf.Pow(0.5f + 0.5f * Mathf.Cos(_time * Flashes * Mathf.PI * 2f), 2f) : 0f;
                Put(_button, pad ? _glyphs.PictureOf("<Gamepad>/dpad/down", pad.Make) : _glyphs.KeyTab, _here * (0.75f + 0.25f * breath));
                Flash(_button, open ? 0f : flash);
                InkUi.Fade(_spot, first && !open ? _here * 0.85f : 0f);
                _count.enabled = waiting > 1;
                _count.Value = waiting;
                if (!open)
                {
                    return;
                }

                for (int i = 0; i < _choices.Length; i++)
                {
                    bool there = i < offer.Count;
                    Sprite button = pad
                        ? _glyphs.PictureOf(i == 0 ? "<Gamepad>/dpad/left" : i == 1 ? "<Gamepad>/dpad/up" : "<Gamepad>/dpad/right", pad.Make)
                        : i < _glyphs.KeyNumbers.Length ? _glyphs.KeyNumbers[i] : null;
                    _choices[i].Show(there, there ? offer[i] : default, there ? _glyphs.GainOf(offer[i]) : null, button, there ? progress.UpgradesFor(index).CountOf(offer[i]) : 0,
                        player.Color, InkUi.Part(_open, i * 0.16f, 0.6f), first, flash, _glow * (0.65f + 0.35f * breath));
                }
            }

            /// <summary>What was chosen goes to the mask it now belongs to.</summary>
            void Fly(float deltaTime)
            {
                _sinceChosen += deltaTime;
                bool flies = _sinceChosen < ChosenTime && _chosen.sprite != null;
                _chosen.enabled = flies;
                if (flies)
                {
                    float t = InkUi.InOut(InkUi.Part(_sinceChosen, 0.14f, ChosenTime - 0.14f));
                    _chosen.rectTransform.anchoredPosition = Vector2.Lerp(_chosenFrom, _corner.At(92f, 84f), t);
                    _chosen.transform.localScale = Vector3.one * (Mathf.Lerp(1.35f, 0.55f, t) - 0.35f * (1f - InkUi.Out(_sinceChosen / 0.14f)));
                    InkUi.Fade(_chosen, 1f - InkUi.Part(_sinceChosen, ChosenTime - 0.15f, 0.15f));
                }
            }

            /// <summary>A button to find: larger and gold for a moment, over and over.</summary>
            public static void Flash(Image button, float flash)
            {
                Color colour = Color.Lerp(InkUi.Cream, InkUi.Gold, flash);
                colour.a = Mathf.Max(button.color.a, flash);
                button.color = colour;
                button.transform.localScale = Vector3.one * (1f + 0.3f * flash);
            }

            static void Put(Image image, Sprite sprite, float alpha)
            {
                image.sprite = sprite;
                image.enabled = sprite != null;
                InkUi.Fade(image, alpha);
            }
        }

        /// <summary>One of the three: its picture in a ring of ink, the button for it below, a petal above for each time it was chosen before.</summary>
        sealed class Choice
        {
            const int MostPetals = 6;

            readonly RectTransform _root;
            readonly Image _shine;
            readonly Image _ring;
            readonly Image _picture;
            readonly Image _spot;
            readonly Image _button;
            readonly Image[] _petals = new Image[MostPetals];
            readonly UpgradeNote _note;

            public Choice(Transform drawer, EchoGlyphs glyphs, Vector2 at)
            {
                At = at;
                _root = InkUi.Child<RectTransform>("Choice", drawer);
                InkUi.Place(_root, at.x, at.y, 0f, 0f);
                // Behind all three, or its light would lie on the one before it.
                _shine = InkUi.Picture("Shine", drawer, glyphs.Glow, Alpha(InkUi.Gold, 0f), at.x, at.y, 540f, 540f);
                _shine.transform.SetAsFirstSibling();
                InkUi.Picture("Blot", _root, glyphs.Blot, Alpha(InkUi.Night, 0.94f), 0f, 0f, 184f, 184f);
                _ring = InkUi.Picture("Ring", _root, glyphs.Ring, Alpha(InkUi.Gold, 0.6f), 0f, 0f, 146f, 146f);
                _picture = InkUi.Picture("Picture", _root, null, InkUi.Cream, 0f, 0f, 100f, 100f);
                for (int i = 0; i < _petals.Length; i++)
                {
                    _petals[i] = InkUi.Picture("Before", _root, glyphs.Diamond, InkUi.Gold, 0f, 64f, 24f, 24f);
                }

                _spot = InkUi.Picture("Spot", _root, glyphs.Blot, Alpha(InkUi.Night, 0f), 0f, -96f, 96f, 96f);
                _button = InkUi.Picture("Button", _root, null, InkUi.Cream, 0f, -96f, 54f, 54f);
                _note = UpgradeNote.Create(_root, 0f, -144f, 26, stacked: true);
            }

            public Vector2 At { get; }

            public void Show(bool any, UpgradeKind kind, Sprite picture, Sprite button, int before, Color color, float open, bool first, float flash, float shine)
            {
                _root.gameObject.SetActive(any);
                _shine.enabled = any && shine > 0f;
                if (!any)
                {
                    return;
                }

                _note.gameObject.SetActive(SymbolNames.Shown);
                _note.Show(kind, before, JourneyProgression.Current.Config);
                _root.localScale = Vector3.one * InkUi.OutBack(open);
                _picture.sprite = picture;
                _picture.enabled = picture != null;
                _picture.color = Color.Lerp(Color.Lerp(color, InkUi.Cream, 0.6f), InkUi.Gold, shine);
                InkUi.Fade(_ring, Mathf.Lerp(0.6f, 1f, shine));
                _button.sprite = button;
                _button.enabled = button != null;
                Offer.Flash(_button, flash);
                InkUi.Fade(_spot, first ? 0.85f : 0f);
                InkUi.Fade(_shine, shine * Mathf.Clamp01(open));
                int shown = Mathf.Min(before, MostPetals);
                for (int i = 0; i < _petals.Length; i++)
                {
                    _petals[i].enabled = i < shown && _petals[i].sprite != null;
                    _petals[i].rectTransform.anchoredPosition = new Vector2((i - (shown - 1) * 0.5f) * 20f, 64f);
                }
            }
        }
    }
}
