using System.Collections.Generic;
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
    /// The page on which the players choose their own keys and buttons: what it is for in the middle, and on either side of it what
    /// one presses (<see cref="ButtonSides"/>). One alone has both sides, of two each has their own and can't touch the other's.
    /// What they choose stands in a <see cref="Draft"/>, marked as new, and counts only once it is saved; leaving the page forgets
    /// it. While something stands twice on a side both are red and it can't be saved. While it listens to somebody, what they
    /// press means nothing else anywhere.
    /// </summary>
    public sealed class ButtonsPage : MonoBehaviour
    {
        const float RowHeight = 45f;
        const float HeadHeight = 50f;
        const float FixedHeight = 35f;

        /// <summary>These belong to the machine.</summary>
        static readonly HashSet<Key> NotOurs = new HashSet<Key>
        {
            Key.LeftMeta, Key.RightMeta, Key.ContextMenu, Key.PrintScreen, Key.OEM1, Key.OEM2, Key.OEM3, Key.OEM4, Key.OEM5,
        };

        static readonly (GameButton button, string label)[] Labels =
        {
            (GameButton.Up, "Move up"),
            (GameButton.Left, "Move left"),
            (GameButton.Down, "Move down"),
            (GameButton.Right, "Move right"),
            (GameButton.Jump, "Jump"),
            (GameButton.Dodge, "Dodge roll"),
            (GameButton.Parry, "Parry"),
            (GameButton.Attack, "Attack"),
            (GameButton.HeavyAttack, "Heavy attack"),
            (GameButton.Echo, "Echo"),
            (GameButton.Heal, "Echo Flask"),
            (GameButton.Stats, "Stage stats"),
        };

        /// <summary>How the fixed ones are written here, in the order of <see cref="FixedButton.All"/>.</summary>
        static readonly (string keys, string pad, string playStation)[] FixedWords =
        {
            ("Arrow keys", "Left stick", "Left stick"),
            ("Tab, then 1 / 2 / 3", "D-pad down, then left / up / right", "D-pad down, then left / up / right"),
            ("Esc", "Start", "Options"),
            ("Enter", "Hold Start", "Hold Options"),
            ("Hold Backspace", "Hold Back", "Hold Create / Share"),
        };

        /// <summary>What stands on one side besides the rows.</summary>
        sealed class Side
        {
            public Image Panel;
            public Image Mask;
            public Text Device;
            public Text[] Fixed;
            public Image New;
            public Image[] Twice;
        }

        /// <summary>What a player is just choosing.</summary>
        sealed class Choice
        {
            /// <summary>The row that waits for a press, and for which column; null: none does.</summary>
            public ButtonRow Row;
            public int Column;
            public int Since;

            /// <summary>What was chosen or called it off, until they let go of it.</summary>
            public ButtonControl Held;
            public int BusyUntil = -1;
        }

        readonly List<ButtonRow> _rows = new List<ButtonRow>();
        readonly Side[] _side = { new Side(), new Side() };
        readonly Choice[] _choices = { new Choice(), new Choice() };
        readonly ButtonSides _sides = new ButtonSides();
        readonly PadMake[] _makes = new PadMake[ButtonSides.Count];
        MenuPair _pair;
        IReadOnlyList<IReadOnlyList<InputDevice>> _seats;
        RectTransform _first;
        RectTransform _last;
        Button _save;
        CanvasGroup _saveGroup;
        bool _quiet;
        bool _before = true;

        /// <summary>What stands on the page, for everybody.</summary>
        public ButtonPlan Draft { get; private set; } = new ButtonPlan();

        /// <summary>Whether two have the page between them.</summary>
        public bool AreTwo => _sides.AreTwo;

        /// <summary>On which side this player is.</summary>
        public int SideOf(int player) => _sides.SideOf(player);

        /// <summary>Which column of the plan stands on that side.</summary>
        public int ColumnAt(int side) => _sides.ColumnAt(side);

        /// <summary>What the pad looks like whose buttons stand on that side: that player's own, or the one that was used last.</summary>
        public PadMake MakeAt(int side) => _makes[side];

        /// <summary>Whose doing it is that something happens now.</summary>
        internal int Acting => _sides.AreTwo && _pair != null ? _pair.Acting : 0;

        public bool IsListening => IsListeningTo(0) || IsListeningTo(1);

        public bool IsListeningTo(int player) => _choices[player].Row != null;

        /// <summary>Whether what that player presses now means only what they are choosing.</summary>
        internal bool IsBusy(int player) => Time.frameCount <= _choices[player].BusyUntil;

        /// <summary>Whether that player has something new of their own, and none of it stands twice.</summary>
        public bool CanSave(int player) => TwiceOf(player) == null && HasNew(player);

        bool HasNew(int player)
        {
            for (int column = 0; column < ButtonPlan.Columns; column++)
            {
                if (_sides.Owns(player, column) && !Draft.SameAs(OwnButtons.Current, column))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The first path that stands twice in what is that player's, or null.</summary>
        string TwiceOf(int player)
        {
            string twice = null;
            for (int column = 0; column < ButtonPlan.Columns && twice == null; column++)
            {
                twice = _sides.Owns(player, column) ? Draft.FirstClash(column) : null;
            }

            return twice;
        }

        public ButtonRow Row(GameButton button) => _rows.Find(row => row.Button == button);

        public static ButtonsPage Fill(MenuPanel panel)
        {
            ButtonsPage page = panel.Root.AddComponent<ButtonsPage>();
            page.Build(panel);
            return page;
        }

        void Build(MenuPanel panel)
        {
            EchoGlyphs glyphs = EchoGlyphs.Load();
            for (int i = 0; i < ButtonSides.Count; i++)
            {
                // A pull of the brush from top to bottom behind each side: nobody reads across from one to the other.
                _side[i].Panel = InkUi.Picture("Side", panel.Column, glyphs.Board, InkUi.Night, 0f, 0f, 0f, 0f);
                _side[i].Panel.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                _side[i].Panel.transform.localRotation = Quaternion.Euler(0f, 0f, i == ButtonSides.Left ? 90f : -90f);
                _side[i].Panel.transform.SetAsFirstSibling();
                _side[i].Fixed = new Text[FixedButton.All.Count];
            }

            _first = Line(panel, HeadHeight);
            for (int i = 0; i < ButtonSides.Count; i++)
            {
                RectTransform head = InkUi.Child<RectTransform>("Head", _first);
                InkUi.Stretch(head);
                head.anchorMin = new Vector2(ButtonRow.From[i], 0f);
                head.anchorMax = new Vector2(ButtonRow.To[i], 1f);
                _side[i].Mask = InkUi.Picture("Player", head, glyphs.Guard, InkUi.Cream, ButtonRow.Outwards(i) * 126f, 0f, 58f, 58f);
                _side[i].Device = InkMenu.Write(head, "Device", string.Empty, 34, TextAnchor.MiddleCenter, 0f, 1f);
            }

            foreach ((GameButton button, string label) in Labels)
            {
                _rows.Add(ButtonRow.Create(panel, this, button, label, RowHeight));
            }

            for (int i = 0; i < FixedButton.All.Count; i++)
            {
                _last = Line(panel, FixedHeight);
                InkMenu.Write(_last, "Label", FixedButton.All[i].Name, 25, TextAnchor.MiddleCenter, ButtonRow.MiddleFrom, ButtonRow.MiddleTo);
                for (int side = 0; side < ButtonSides.Count; side++)
                {
                    PenText words = InkMenu.Write(_last, "Words", string.Empty, 25, ButtonRow.Towards(side), ButtonRow.From[side], ButtonRow.To[side]);
                    ButtonRow.KeepFree(words, side, ButtonRow.Margin);
                    _side[side].Fixed[i] = words;
                }
            }

            _save = panel.AddButton(ControlsPanel.SaveLabel, Save);
            _saveGroup = _save.gameObject.AddComponent<CanvasGroup>();
            for (int i = 0; i < ButtonSides.Count; i++)
            {
                // Whose there is something new, and why it can't be saved: the one that stands there twice.
                _side[i].New = BesideSave(glyphs.Diamond, i, 150f, 20f, 20f);
                _side[i].Twice = new[] { BesideSave(null, i, 156f, 52f, 42f), BesideSave(null, i, 212f, 52f, 42f) };
            }

            panel.AddButton(ControlsPanel.UsualLabel, () => TakeOwn(Acting, new ButtonPlan(), Draft));
        }

        Image BesideSave(Sprite sprite, int side, float away, float width, float height)
        {
            Image image = InkUi.Picture("Beside", _save.transform, sprite, InkUi.Gold, ButtonRow.Outwards(side) * away, 0f, width, height);
            image.preserveAspect = true;
            image.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true;
            return image;
        }

        static RectTransform Line(MenuPanel panel, float height)
        {
            RectTransform line = InkUi.Child<RectTransform>("Line", panel.Column);
            line.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            return line;
        }

        /// <summary>What was not saved when the page was left is gone.</summary>
        void OnEnable()
        {
            Draft = OwnButtons.Current.Clone();
            _sides.Begin(LastInput.UsedPad(InputSystem.devices) ? ButtonSides.Right : ButtonSides.Left);
            LookAtThePads();
        }

        void LookAtThePads()
        {
            for (int i = 0; i < _makes.Length; i++)
            {
                _makes[i] = PadInHand.MakeOf(LastInput.PadOf(_sides.AreTwo ? _seats[i] : InputSystem.devices));
            }
        }

        void OnDisable()
        {
            foreach (Choice choice in _choices)
            {
                choice.Row = null;
                choice.Held = null;
            }

            Quiet(false);
        }

        /// <summary>Told all the time by the menu this page is in (<see cref="MenuStack"/>).</summary>
        /// <param name="seats">The devices of each who is there; null or fewer than two: one alone.</param>
        internal void Sit(IReadOnlyList<IReadOnlyList<InputDevice>> seats, MenuPair pair)
        {
            _pair = pair;
            _seats = seats;
            if (_sides.Sit(seats))
            {
                // Somebody has come or gone: the sides are others' now.
                foreach (Choice choice in _choices)
                {
                    choice.Row = null;
                }
            }
        }

        /// <summary>To the other side; of two nobody leaves their own.</summary>
        public void GoTo(int side)
        {
            if (!IsListening && _sides.Go(side))
            {
                MenuUi.PlaySelectSfx();
            }
        }

        internal bool ListensFor(ButtonRow row, int side)
        {
            for (int i = 0; i < _choices.Length; i++)
            {
                if (_choices[i].Row == row && _sides.SideOf(i) == side)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Waits for what this player presses next; not on a side that isn't theirs.</summary>
        internal void Listen(int player, ButtonRow row, int side)
        {
            int column = _sides.ColumnAt(side);
            if (IsBusy(player) || !_sides.May(player, side) || !ButtonPlan.CanChoose(column, row.Button))
            {
                return;
            }

            Choice choice = _choices[player];
            choice.Row = row;
            choice.Column = column;
            choice.Since = Time.frameCount;
            StayBusy(choice);
            Quiet(true);
            MenuUi.PlayConfirmSfx();
        }

        static void StayBusy(Choice choice)
        {
            choice.BusyUntil = Time.frameCount + 1;
            MenuKeys.KeepChoosing();
        }

        /// <summary>Only what is theirs who saves; what the other one has chosen stays as new as it was.</summary>
        void Save()
        {
            int player = Acting;
            if (!CanSave(player))
            {
                return;
            }

            GameSettings settings = SettingsService.Current.Clone();
            ButtonPlan plan = settings.Buttons;
            TakeOwn(player, Draft, plan);
            settings.Buttons = plan;
            SettingsService.Set(settings);
        }

        /// <summary>All that is that player's becomes in <paramref name="to"/> as it is in <paramref name="from"/>.</summary>
        void TakeOwn(int player, ButtonPlan from, ButtonPlan to)
        {
            for (int column = 0; column < ButtonPlan.Columns; column++)
            {
                if (_sides.Owns(player, column))
                {
                    to.Take(from, column);
                }
            }
        }

        void Update()
        {
            for (int i = 0; i < _choices.Length; i++)
            {
                Choice choice = _choices[i];
                // The press that chose the place isn't the one it waits for.
                if (choice.Row != null && Time.frameCount > choice.Since)
                {
                    Hear(choice, _sides.AreTwo ? _seats[i] : InputSystem.devices);
                }

                if (choice.Held != null && (!choice.Held.device.added || !choice.Held.isPressed))
                {
                    choice.Held = null;
                }

                if (choice.Row != null || choice.Held != null)
                {
                    StayBusy(choice);
                }
            }

            Quiet(MenuKeys.Choosing);
            LookAtThePads();
            Show();
        }

        /// <summary>The first new press on their own devices, of the kind it waits for. Esc, Start, the mouse or their other kind of device call it off.</summary>
        void Hear(Choice choice, IReadOnlyList<InputDevice> devices)
        {
            bool there = false;
            for (int i = 0; i < devices.Count && choice.Row != null; i++)
            {
                switch (devices[i])
                {
                    case Keyboard keys:
                        there |= !ButtonPlan.IsPad(choice.Column);
                        foreach (KeyControl key in keys.allKeys)
                        {
                            if (key != null && key.wasPressedThisFrame && !NotOurs.Contains(key.keyCode))
                            {
                                Heard(choice, key, isPad: false, $"<Keyboard>/{key.name}", key.keyCode == Key.Escape);
                                break;
                            }
                        }

                        break;
                    case Gamepad pad:
                        there |= ButtonPlan.IsPad(choice.Column);
                        foreach ((ButtonControl button, string name) in Of(pad))
                        {
                            if (button.wasPressedThisFrame)
                            {
                                Heard(choice, button, isPad: true, $"<Gamepad>/{name}", button == pad.startButton);
                                break;
                            }
                        }

                        break;
                    case Mouse mouse when mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame:
                        choice.Row = null;
                        break;
                }
            }

            if (_sides.AreTwo && !there)
            {
                // Their pad has just been pulled out, and nobody else can call it off for them.
                choice.Row = null;
            }
        }

        void Heard(Choice choice, ButtonControl control, bool isPad, string path, bool callsOff)
        {
            if (isPad == ButtonPlan.IsPad(choice.Column) && !callsOff)
            {
                Draft.Set(choice.Column, choice.Row.Button, path);
            }

            choice.Row = null;
            choice.Held = control;
            MenuUi.PlaySelectSfx();
        }

        static IEnumerable<(ButtonControl, string)> Of(Gamepad pad)
        {
            yield return (pad.buttonSouth, "buttonSouth");
            yield return (pad.buttonEast, "buttonEast");
            yield return (pad.buttonWest, "buttonWest");
            yield return (pad.buttonNorth, "buttonNorth");
            yield return (pad.leftShoulder, "leftShoulder");
            yield return (pad.rightShoulder, "rightShoulder");
            yield return (pad.leftTrigger, "leftTrigger");
            yield return (pad.rightTrigger, "rightTrigger");
            yield return (pad.leftStickButton, "leftStickPress");
            yield return (pad.rightStickButton, "rightStickPress");
            yield return (pad.dpad.up, "dpad/up");
            yield return (pad.dpad.down, "dpad/down");
            yield return (pad.dpad.left, "dpad/left");
            yield return (pad.dpad.right, "dpad/right");
            yield return (pad.startButton, "start");
            yield return (pad.selectButton, "select");
        }

        /// <summary>Enter, arrows and A must not walk about in the menu while they are chosen for something.</summary>
        void Quiet(bool quiet)
        {
            if (_quiet != quiet && EventSystem.current != null)
            {
                _quiet = quiet;
                // With two players the menu doesn't listen to these events anyway, and must not begin to.
                _before = quiet ? EventSystem.current.sendNavigationEvents : _before;
                EventSystem.current.sendNavigationEvents = !quiet && _before;
            }
        }

        void Show()
        {
            bool any = false;
            for (int i = 0; i < _side.Length; i++)
            {
                Side side = _side[i];
                int column = _sides.ColumnAt(i);
                bool two = _sides.AreTwo;
                Color own = two ? MenuFlowers.ColourOf(i) : InkUi.Gold;
                side.Mask.enabled = two && side.Mask.sprite != null;
                side.Mask.color = own;
                side.Device.color = own;
                Say(side.Device, ButtonPlan.IsPad(column) ? "Controller" : "Keyboard");
                Color ground = two ? Color.Lerp(InkUi.Night, own, 0.12f) : InkUi.Night;
                ground.a = 0.62f;
                side.Panel.color = ground;
                Lay(side.Panel, i);
                for (int k = 0; k < side.Fixed.Length; k++)
                {
                    Say(side.Fixed[k], !ButtonPlan.IsPad(column) ? FixedWords[k].keys : MakeAt(i) == PadMake.PlayStation ? FixedWords[k].playStation : FixedWords[k].pad);
                    Tint(side.Fixed[k], Draft.Clashes(column, FixedButton.All[k]));
                }

                // One alone saves both sides at once.
                string twice = two ? TwiceOf(i) : Draft.FirstClash(column);
                bool isNew = two ? HasNew(i) : !Draft.SameAs(OwnButtons.Current, column);
                any |= CanSave(two ? i : 0);
                side.New.enabled = isNew && twice == null && side.New.sprite != null;
                side.New.color = own;
                Sprite picture = twice != null ? EchoGlyphs.Load().PictureOf(twice, MakeAt(i)) : null;
                foreach (Image one in side.Twice)
                {
                    one.sprite = picture;
                    one.enabled = picture != null;
                    one.color = ButtonRow.Wrong;
                }
            }

            _save.interactable = any;
            _saveGroup.alpha = any ? 1f : 0.35f;
        }

        /// <summary>From above the head to below the last line, wherever the menu has put them.</summary>
        void Lay(Image panel, int side)
        {
            float wide = ((RectTransform)_first.parent).rect.width;
            float top = _first.localPosition.y + HeadHeight * 0.5f, bottom = _last.localPosition.y - FixedHeight * 0.5f;
            // It lies on its side: its length is the height.
            panel.rectTransform.sizeDelta = new Vector2(top - bottom + 110f, wide * (ButtonRow.To[side] - ButtonRow.From[side]) + 70f);
            panel.rectTransform.anchoredPosition = new Vector2(wide * ((ButtonRow.To[side] + ButtonRow.From[side]) * 0.5f - 0.5f), (top + bottom) * 0.5f);
        }

        internal static void Say(Text text, string words)
        {
            if (text.text != words)
            {
                text.text = words;
            }
        }

        static void Tint(Text text, bool wrong)
        {
            Color color = wrong ? ButtonRow.Wrong : InkUi.Cream;
            color.a = wrong ? 1f : 0.6f;
            text.color = color;
        }
    }
}
