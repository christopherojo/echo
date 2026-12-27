using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// What each player has chosen so far, to look up whenever they like: a picture for every upgrade, and below it a petal for
    /// each time it can be chosen, in the player's colour where it was. What was never chosen stays in the shade. Everyone has a ring
    /// of their own that goes from one to the next with their own stick or keys, or with the mouse; below stands what that one does.
    /// Whoever has a choice due sees their three lit in gold and takes one with the button that chooses everywhere; nobody else is
    /// offered anything. Tab, which opens the three while one plays, puts this page away as well, whatever is left to choose.
    /// </summary>
    public sealed class UpgradesPanel : MonoBehaviour
    {
        public const string Name = "Upgrades";
        const int Columns = 3;
        const float ColumnStep = 270f;
        const float RowStep = 222f;

        /// <summary>One player's half of the page.</summary>
        sealed class Side
        {
            public int Player;
            public int At;
            public RectTransform Root;
            public Color Color;
            public RectTransform[] Cells;
            public readonly List<Image> Offered = new List<Image>();
            public Image Ring;
            public Image Button;
            public UpgradeNote Note;
            public readonly StickSteps Stick = new StickSteps();
        }

        readonly List<Side> _sides = new List<Side>();
        PlayerJoinManager _party;
        MenuStack _stack;
        bool _choosing;
        int _chosenAt = -1;

        /// <summary>Opens it on top of <paramref name="stack"/>; it is gone again when one goes back.</summary>
        /// <param name="choosing">Whether a choice that is due can be made here; not where it would be taken back at once, as after a lost fight.</param>
        public static MenuPanel Open(Transform canvas, Color background, MenuStack stack, bool choosing = true)
        {
            background.a = Mathf.Max(background.a, 0.94f);
            var panel = new MenuPanel(canvas, Name, string.Empty, background);
            panel.TitleText.gameObject.SetActive(false);
            var column = (RectTransform)panel.Column;
            column.anchoredPosition = new Vector2(0f, -462f);
            column.sizeDelta = new Vector2(340f, 0f);
            UpgradesPanel page = panel.Root.AddComponent<UpgradesPanel>();
            page._choosing = choosing;
            page._stack = stack;
            page.Draw(panel.Root.transform);
            panel.AddButton("Back", () =>
            {
                // The same button takes what is offered; it goes back for whoever has nothing to choose.
                if (!page.TakePressed())
                {
                    stack.Back();
                }
            });
            stack.Push(panel);
            return panel;
        }

        void OnDisable()
        {
            Destroy(gameObject);
        }

        /// <summary>Which upgrade that player's ring is on.</summary>
        public UpgradeKind Highlighted(int player) => PlayerUpgrades.All[_sides[player].At];

        /// <summary>The three this player may choose from here, or null.</summary>
        IReadOnlyList<UpgradeKind> OfferOf(Side side) => _choosing ? JourneyProgression.Current.CurrentOfferFor(side.Player) : null;

        /// <summary>Everybody with a choice due who pressed this frame takes what their ring is on. True if anybody did press.</summary>
        bool TakePressed()
        {
            if (_chosenAt == Time.frameCount)
            {
                return true;
            }

            bool any = false;
            foreach (Side side in _sides)
            {
                if (OfferOf(side) != null && InputOf(side) is { } input && MenuPress.On(input.Devices))
                {
                    any = true;
                    Take(side, side.At);
                }
            }

            _chosenAt = any ? Time.frameCount : -1;
            return any;
        }

        static bool HasMouse(PlayerInputSource input)
        {
            for (int i = 0; input != null && i < input.Devices.Count; i++)
            {
                if (input.Devices[i] is Mouse)
                {
                    return true;
                }
            }

            return false;
        }

        static bool TabPressed(PlayerInputSource input)
        {
            for (int i = 0; input != null && i < input.Devices.Count; i++)
            {
                if (input.Devices[i] is Keyboard keys && keys.tabKey.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Chooses that upgrade if it is one of this player's three. False: it isn't, and nothing happens.</summary>
        bool Take(Side side, int at)
        {
            IReadOnlyList<UpgradeKind> offer = OfferOf(side);
            int option = -1;
            for (int i = 0; offer != null && i < offer.Count; i++)
            {
                option = offer[i] == PlayerUpgrades.All[at] ? i : option;
            }

            SharedProgression progress = JourneyProgression.Current;
            if (option < 0 || !progress.TryPick(side.Player, option, out UpgradeKind _))
            {
                return false;
            }

            if (_party != null && side.Player < _party.Players.Count && _party.Players[side.Player] != null)
            {
                _party.Players[side.Player].ApplyUpgrades(progress.UpgradesFor(side.Player), grantNew: true);
            }

            SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.75f, pitchJitter: 0.04f, cooldown: 0.05f);
            Fill(side);
            Highlight(side, at, heard: false);
            return true;
        }

        void Update()
        {
            foreach (Side side in _sides)
            {
                if (TabPressed(InputOf(side)))
                {
                    _stack.Back();
                    return;
                }
            }

            foreach (Side side in _sides)
            {
                foreach (Image light in side.Offered)
                {
                    InkUi.Fade(light, 0.5f + 0.3f * Mathf.Sin(Time.unscaledTime * 3.2f));
                }

                ShowButton(side);
                Vector2Int way = WayOf(side);
                if (way != Vector2Int.zero)
                {
                    Highlight(side, GridWalk.Step(side.At, way, Columns, side.Cells.Length));
                }

                InkUi.Fade(side.Ring, 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 4f));
            }
        }

        PlayerInputSource InputOf(Side side) =>
            _party != null && side.Player < _party.Players.Count && _party.Players[side.Player] != null ? _party.Players[side.Player].InputSource : null;

        /// <summary>The button that takes it, at the ring, as long as the ring is on one of the three.</summary>
        void ShowButton(Side side)
        {
            bool offered = false;
            IReadOnlyList<UpgradeKind> offer = OfferOf(side);
            for (int i = 0; offer != null && i < offer.Count; i++)
            {
                offered |= offer[i] == PlayerUpgrades.All[side.At];
            }

            bool pad = HudCorner.OnPad(InputOf(side));
            EchoGlyphs glyphs = EchoGlyphs.Load();
            side.Button.sprite = pad ? glyphs.PadSouth : glyphs.KeySpace;
            side.Button.enabled = offered && side.Button.sprite != null;
            side.Button.rectTransform.sizeDelta = pad ? new Vector2(56f, 56f) : new Vector2(84f, 42f);
            side.Button.rectTransform.anchoredPosition = side.Cells[side.At].anchoredPosition + new Vector2(78f, -26f);
        }

        /// <summary>Only from the devices of that player, so that two can look at once.</summary>
        Vector2Int WayOf(Side side)
        {
            PlayerInputSource input = InputOf(side);
            if (input == null)
            {
                return Vector2Int.zero;
            }

            Vector2Int way = Vector2Int.zero;
            foreach (InputDevice device in input.Devices)
            {
                if (device is Keyboard keys)
                {
                    way += Way(keys.aKey, keys.dKey, keys.sKey, keys.wKey) + Way(keys.leftArrowKey, keys.rightArrowKey, keys.downArrowKey, keys.upArrowKey);
                }
                else if (device is Gamepad pad)
                {
                    way += Way(pad.dpad.left, pad.dpad.right, pad.dpad.down, pad.dpad.up) + side.Stick.Tick(pad.leftStick.ReadValue(), Time.unscaledDeltaTime);
                }
            }

            return way;
        }

        static Vector2Int Way(ButtonControl left, ButtonControl right, ButtonControl down, ButtonControl up) => new Vector2Int(
            (right.wasPressedThisFrame ? 1 : 0) - (left.wasPressedThisFrame ? 1 : 0),
            (up.wasPressedThisFrame ? 1 : 0) - (down.wasPressedThisFrame ? 1 : 0));

        void Highlight(Side side, int at, bool heard = true)
        {
            heard &= side.At != at;
            side.Cells[side.At].localScale = Vector3.one;
            side.At = at;
            side.Cells[at].localScale = Vector3.one * 1.08f;
            side.Ring.rectTransform.anchoredPosition = side.Cells[at].anchoredPosition + new Vector2(0f, 26f);
            UpgradeKind kind = PlayerUpgrades.All[at];
            SharedProgression progress = JourneyProgression.Current;
            side.Note.Show(kind, progress.UpgradesFor(side.Player).CountOf(kind), progress.Config, onlyNow: OfferOf(side) == null);
            if (heard)
            {
                MenuUi.PlaySelectSfx();
            }
        }

        void Draw(Transform page)
        {
            SharedProgression progress = JourneyProgression.Current;
            EchoGlyphs glyphs = EchoGlyphs.Load();
            PlayerJoinManager party = _party = FindAnyObjectByType<PlayerJoinManager>();
            int players = party != null ? Mathf.Max(1, party.Players.Count) : 1;

            for (int i = 0; i < 2; i++)
            {
                float hand = i == 0 ? -1f : 1f;
                Image twig = InkUi.Picture("Twig", page, glyphs.Twig, InkUi.Gold, hand * 250f, 456f, 360f, 90f);
                twig.transform.localScale = new Vector3(hand, 1f, 1f);
            }

            InkUi.Picture("Level Ring", page, glyphs.Ring, InkUi.Gold, 0f, 456f, 118f, 118f);
            NumeralGraphic level = InkUi.Child<NumeralGraphic>("Level", page);
            InkUi.Place(level, 0f, 456f, 10f, 64f);
            level.Init(glyphs.Numerals, 0.5f);
            level.color = InkUi.Cream;
            level.Value = progress.Level;

            for (int i = 0; i < players; i++)
            {
                Color color = party != null && party.PartyConfig != null ? party.PartyConfig.ColorFor(i) : InkUi.Gold;
                float x = players == 1 ? 0f : i % 2 == 0 ? -470f : 470f;
                RectTransform side = InkUi.Child<RectTransform>($"Player {i + 1}", page);
                InkUi.Place(side, x, 0f, 0f, 0f);
                if (players > 2)
                {
                    // Half as large, two above and two below.
                    side.anchoredPosition = new Vector2(x, i < 2 ? 200f : -225f);
                    side.localScale = Vector3.one * 0.52f;
                }

                Color light = color;
                light.a = 0.16f;
                InkUi.Picture("Light", side, glyphs.Glow, light, 0f, 0f, 1000f, 960f);
                InkUi.Picture("Guard", side, glyphs.Guard, color, 0f, 352f, 104f, 104f);
                var half = new Side { Player = i, Root = side, Color = color, Cells = new RectTransform[PlayerUpgrades.All.Length] };
                half.Ring = InkUi.Picture("Ring", side, glyphs.Ring, Color.Lerp(color, InkUi.Cream, 0.35f), 0f, 0f, 172f, 172f);
                half.Note = UpgradeNote.Create(side, 0f, -394f, 34, stacked: false);
                half.Button = InkUi.Picture("Take", side, null, InkUi.Cream, 0f, 0f, 56f, 56f);
                _sides.Add(half);
                Fill(half);
                IReadOnlyList<UpgradeKind> offer = OfferOf(half);
                Highlight(half, offer != null && offer.Count > 0 ? Array.IndexOf(PlayerUpgrades.All, offer[0]) : 0, heard: false);
                ShowButton(half);
            }
        }

        /// <summary>Draws this player's upgrades as they are now, and their three in gold if a choice is due.</summary>
        void Fill(Side side)
        {
            SharedProgression progress = JourneyProgression.Current;
            EchoGlyphs glyphs = EchoGlyphs.Load();
            IReadOnlyList<UpgradeKind> offer = OfferOf(side);
            side.Offered.Clear();
            for (int k = 0; k < side.Cells.Length; k++)
            {
                if (side.Cells[k] != null)
                {
                    Destroy(side.Cells[k].gameObject);
                }

                float x = (k % Columns - (Columns - 1) * 0.5f) * ColumnStep;
                RectTransform cell = DrawUpgrade(side.Root, glyphs, PlayerUpgrades.All[k], progress.UpgradesFor(side.Player), progress.Config, side.Color, x, 210f - k / Columns * RowStep);
                side.Cells[k] = cell;
                int index = k;
                UpgradeHover hover = cell.GetComponentInChildren<UpgradeHover>();
                hover.Entered = () => Highlight(side, index);
                hover.Clicked = () =>
                {
                    // Whoever has the mouse chooses for themself, not for the other one.
                    if (HasMouse(InputOf(side)))
                    {
                        Take(side, index);
                    }
                };
                for (int i = 0; offer != null && i < offer.Count; i++)
                {
                    if (offer[i] == PlayerUpgrades.All[k])
                    {
                        Image light = InkUi.Picture("Offered", cell, glyphs.Glow, InkUi.Gold, 0f, 24f, 270f, 270f);
                        light.transform.SetAsFirstSibling();
                        side.Offered.Add(light);
                    }
                }
            }

            side.Ring.transform.SetAsLastSibling();
            side.Button.transform.SetAsLastSibling();
        }

        static RectTransform DrawUpgrade(Transform side, EchoGlyphs glyphs, UpgradeKind kind, PlayerUpgrades upgrades, ProgressionConfig config, Color color, float x, float y)
        {
            int chosen = upgrades.CountOf(kind);
            RectTransform cell = InkUi.Child<RectTransform>($"{kind}", side);
            InkUi.Place(cell, x, y, 0f, 0f);
            Color blot = chosen > 0 ? Color.Lerp(InkUi.Night, color, 0.3f) : InkUi.Night;
            blot.a = chosen > 0 ? 0.95f : 0.8f;
            Image ground = InkUi.Picture("Blot", cell, glyphs.Blot, blot, 0f, 24f, 142f, 142f);
            ground.raycastTarget = true;
            ground.gameObject.AddComponent<UpgradeHover>();
            Color ink = InkUi.Cream;
            ink.a = chosen > 0 ? 1f : 0.62f;
            Image picture = InkUi.Picture("Picture", cell, Picture(kind, glyphs), ink, 0f, 24f, 98f, 98f);
            picture.preserveAspect = true;

            if (SymbolNames.Shown)
            {
                Color pen = InkUi.Cream;
                pen.a = chosen > 0 ? 1f : 0.8f;
                SymbolNames.Write(cell, UpgradeWords.What(kind), pen, 0f, -66f, ColumnStep - 20f, 28);
            }

            int most = config.MostOf(kind);
            for (int i = 0; i < most; i++)
            {
                Color petal = i < chosen ? color : new Color(InkUi.Cream.r, InkUi.Cream.g, InkUi.Cream.b, 0.34f);
                InkUi.Picture(i < chosen ? "Chosen" : "Open", cell, glyphs.Diamond, petal, (i - (most - 1) * 0.5f) * 30f, -100f, 30f, 38f).preserveAspect = true;
            }

            return cell;
        }

        /// <summary>The same picture as in the game's own corner; one of the older signs until that is drawn.</summary>
        static Sprite Picture(UpgradeKind kind, EchoGlyphs glyphs)
        {
            Sprite gain = glyphs.GainOf(kind);
            return gain != null ? gain : Sign(kind, glyphs);
        }

        static Sprite Sign(UpgradeKind kind, EchoGlyphs glyphs) => kind switch
        {
            UpgradeKind.SwordDamage => glyphs.Deal,
            UpgradeKind.MaxHealth => glyphs.Seal,
            UpgradeKind.AttackSpeed => Move(glyphs, 1),
            UpgradeKind.EchoLength => Move(glyphs, 5),
            UpgradeKind.EchoCharge => glyphs.Shard,
            UpgradeKind.RunSpeed => glyphs.Arrow,
            UpgradeKind.RollReach => Move(glyphs, 2),
            UpgradeKind.ParryWindow => Move(glyphs, 0),
            UpgradeKind.Lifeblood => glyphs.Petal,
            _ => glyphs.Diamond,
        };

        static Sprite Move(EchoGlyphs glyphs, int index) => index < glyphs.Moves.Length ? glyphs.Moves[index] : glyphs.Deal;
    }

    /// <summary>Tells when the mouse comes over an upgrade or clicks it.</summary>
    public sealed class UpgradeHover : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        public Action Entered { get; set; }
        public Action Clicked { get; set; }

        public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke();

        public void OnPointerEnter(PointerEventData eventData) => Entered?.Invoke();
    }
}
