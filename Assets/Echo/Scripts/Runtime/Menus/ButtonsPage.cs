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
    /// The page on which the players choose their own keys and buttons. What they choose stands in a <see cref="Draft"/>, marked as
    /// new, and counts only once it is saved; leaving the page forgets it. While something stands twice in a column both are red
    /// and it can't be saved. While it listens for a press, that press means nothing else anywhere.
    /// </summary>
    public sealed class ButtonsPage : MonoBehaviour
    {
        const float RowHeight = 45f;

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
        };

        /// <summary>How the fixed ones are written here, in the order of <see cref="FixedButton.All"/>.</summary>
        static readonly (string keys, string pad)[] FixedWords =
        {
            ("Arrow keys", "Left stick, D-pad"),
            ("Tab, then 1 / 2 / 3", "D-pad down, then left / up / right"),
            ("I", "Hold left stick pressed"),
            ("Esc", "Start"),
            ("Enter", "Hold Start"),
            ("Hold Backspace", "Hold Back"),
        };

        readonly List<ButtonRow> _rows = new List<ButtonRow>();
        readonly List<(FixedButton button, Text keys, Text pad)> _fixed = new List<(FixedButton, Text, Text)>();
        Button _save;
        CanvasGroup _saveGroup;
        Image[] _twice;
        ButtonRow _listening;
        int _since;
        ButtonControl _held;
        bool _quiet;
        bool _before = true;

        /// <summary>What stands on the page.</summary>
        public ButtonPlan Draft { get; private set; } = new ButtonPlan();

        readonly int[] _columns = new int[MenuPair.Players];
        int _by;

        /// <summary>In which column whoever did something last is; the rows share it.</summary>
        public int Column => _columns[_by];

        public int ColumnOf(int player) => _columns[player];

        public bool IsListening => _listening != null;

        public bool CanSave => Draft.CanSave && !Draft.SameAs(OwnButtons.Current);

        public ButtonRow Row(GameButton button) => _rows.Find(row => row.Button == button);

        public static ButtonsPage Fill(MenuPanel panel)
        {
            ButtonsPage page = panel.Root.AddComponent<ButtonsPage>();
            page.Build(panel);
            return page;
        }

        void Build(MenuPanel panel)
        {
            Transform head = Line(panel, 40f);
            Write(head, "Keyboard", InkUi.Gold, ButtonPlan.Keys, 28);
            Write(head, "Controller", InkUi.Gold, ButtonPlan.Pad, 28);
            foreach ((GameButton button, string label) in Labels)
            {
                _rows.Add(ButtonRow.Create(panel, this, button, label, RowHeight));
            }

            for (int i = 0; i < FixedButton.All.Count; i++)
            {
                Transform line = Line(panel, 36f);
                InkMenu.Write(line, "Label", FixedButton.All[i].Name, 25, TextAnchor.MiddleLeft, 0.02f, 0.34f);
                _fixed.Add((FixedButton.All[i], Write(line, FixedWords[i].keys, InkUi.Cream, ButtonPlan.Keys, 25), Write(line, FixedWords[i].pad, InkUi.Cream, ButtonPlan.Pad, 25)));
            }

            _save = panel.AddButton(ControlsPanel.SaveLabel, Save);
            _saveGroup = _save.gameObject.AddComponent<CanvasGroup>();
            _twice = new Image[2];
            for (int i = 0; i < _twice.Length; i++)
            {
                // Why it can't be saved: the one that stands there twice.
                _twice[i] = InkUi.Picture("Twice", _save.transform, null, ButtonRow.Wrong, 110f + i * 56f, 0f, 52f, 42f);
                _twice[i].preserveAspect = true;
                _twice[i].gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true;
            }

            panel.AddButton(ControlsPanel.UsualLabel, () => Draft = new ButtonPlan());
        }

        static Transform Line(MenuPanel panel, float height)
        {
            RectTransform line = InkUi.Child<RectTransform>("Line", panel.Column);
            line.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            return line;
        }

        static Text Write(Transform line, string words, Color color, int column, int size)
        {
            PenText text = InkMenu.Write(line, "Words", words, size, TextAnchor.MiddleLeft, ButtonRow.From[column], ButtonRow.To[column]);
            text.color = color;
            return text;
        }

        /// <summary>What was not saved when the page was left is gone.</summary>
        void OnEnable()
        {
            Draft = OwnButtons.Current.Clone();
            _by = 0;
            _columns[0] = LastInput.OnPad(InputSystem.devices) ? ButtonPlan.Pad : ButtonPlan.Keys;
            // Only a pad can join as the second.
            _columns[1] = ButtonPlan.Pad;
        }

        void OnDisable()
        {
            _listening = null;
            _held = null;
            Quiet(false);
        }

        public void GoTo(int column)
        {
            if (_listening == null && Column != column)
            {
                _columns[_by] = column;
                MenuUi.PlaySelectSfx();
            }
        }

        /// <summary>What comes next is this player's doing. While it listens it stays with whoever chose the place.</summary>
        internal void By(int player)
        {
            if (_listening == null)
            {
                _by = player;
            }
        }

        internal bool ListensFor(ButtonRow row, int column) => _listening == row && Column == column;

        internal void Listen(ButtonRow row, int column)
        {
            if (_listening != null || MenuKeys.Choosing || !ButtonPlan.CanChoose(column, row.Button))
            {
                return;
            }

            _listening = row;
            _since = Time.frameCount;
            MenuKeys.KeepChoosing();
            Quiet(true);
            MenuUi.PlayConfirmSfx();
        }

        void Save()
        {
            if (!CanSave)
            {
                return;
            }

            GameSettings settings = SettingsService.Current.Clone();
            settings.Buttons = Draft;
            SettingsService.Set(settings);
        }

        void Update()
        {
            // The press that chose the place isn't the one it waits for.
            if (_listening != null && Time.frameCount > _since)
            {
                Hear();
            }

            if (_held != null && (!_held.device.added || !_held.isPressed))
            {
                _held = null;
            }

            if (_listening != null || _held != null)
            {
                MenuKeys.KeepChoosing();
            }

            Quiet(MenuKeys.Choosing);
            Show();
        }

        /// <summary>The first new press in the column that listens. Esc, Start, the mouse or the other kind of device call it off.</summary>
        void Hear()
        {
            for (int i = 0; i < InputSystem.devices.Count && _listening != null; i++)
            {
                switch (InputSystem.devices[i])
                {
                    case Keyboard keys:
                        foreach (KeyControl key in keys.allKeys)
                        {
                            if (key != null && key.wasPressedThisFrame && !NotOurs.Contains(key.keyCode))
                            {
                                Heard(key, ButtonPlan.Keys, $"<Keyboard>/{key.name}", key.keyCode == Key.Escape);
                                break;
                            }
                        }

                        break;
                    case Gamepad pad:
                        foreach ((ButtonControl button, string name) in Of(pad))
                        {
                            if (button.wasPressedThisFrame)
                            {
                                Heard(button, ButtonPlan.Pad, $"<Gamepad>/{name}", button == pad.startButton);
                                break;
                            }
                        }

                        break;
                    case Mouse mouse when mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame:
                        _listening = null;
                        break;
                }
            }
        }

        void Heard(ButtonControl control, int column, string path, bool callsOff)
        {
            if (column == Column && !callsOff)
            {
                Draft.Set(column, _listening.Button, path);
            }

            _listening = null;
            _held = control;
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
            string twice = Draft.FirstClash();
            _save.interactable = CanSave;
            _saveGroup.alpha = CanSave ? 1f : 0.35f;
            Sprite picture = twice != null ? EchoGlyphs.Load().PictureOf(twice) : null;
            foreach (Image one in _twice)
            {
                one.sprite = picture;
                one.enabled = picture != null;
            }

            foreach ((FixedButton button, Text keys, Text pad) in _fixed)
            {
                Tint(keys, Draft.Clashes(ButtonPlan.Keys, button));
                Tint(pad, Draft.Clashes(ButtonPlan.Pad, button));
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
