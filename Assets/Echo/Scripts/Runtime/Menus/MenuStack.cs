using System.Collections.Generic;
using Echo.Session;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// Which panel of a menu is showing. Opening a sub-panel pushes it; Back (or the UI cancel button: Esc, B, K) pops it.
    /// Keeps something selected so a controller can always navigate. With two players each has a mark of their own (<see cref="MenuPair"/>).
    /// </summary>
    public sealed class MenuStack
    {
        readonly List<MenuPanel> _stack = new List<MenuPanel>();
        readonly System.Action _cancelAtRoot;
        readonly System.Func<IReadOnlyList<IReadOnlyList<InputDevice>>> _seats;
        readonly System.Func<bool> _enter;
        readonly MenuPair _pair = new MenuPair();

        /// <param name="seats">The devices of each who plays; null where the menu is one player's.</param>
        /// <param name="enter">Whether Enter takes now what one is on, where it has a second meaning (<see cref="MenuUi.TakeEnterAway"/>); null where it always does.</param>
        public MenuStack(System.Action cancelAtRoot, System.Func<IReadOnlyList<IReadOnlyList<InputDevice>>> seats = null, System.Func<bool> enter = null)
        {
            _cancelAtRoot = cancelAtRoot;
            _seats = seats == null ? seats : () => MenuPair.Share(seats());
            _enter = enter;
        }

        /// <summary>The line this player is on; while there is one mark for everybody, that one.</summary>
        public Selectable At(int player) => _pair.IsOn ? _pair.At(player)
            : EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null ? EventSystem.current.currentSelectedGameObject.GetComponent<Selectable>() : null;

        public MenuPanel Current => _stack.Count > 0 ? _stack[_stack.Count - 1] : null;
        public int Depth => _stack.Count;

        public void Push(MenuPanel panel)
        {
            Current?.SetVisible(false);
            _stack.Add(panel);
            panel.SetVisible(true);
            MenuUi.SuppressSelectSfx();
            Select(panel.First);
            Turned();
        }

        public void Back()
        {
            if (MenuKeys.Choosing)
            {
                // Nobody takes the page from somebody who is just choosing a button on it.
                return;
            }

            if (_stack.Count <= 1)
            {
                if (_cancelAtRoot != null)
                {
                    MenuUi.PlayBackSfx();
                    _cancelAtRoot.Invoke();
                }

                return;
            }

            MenuUi.PlayBackSfx();
            MenuPanel closing = Current;
            closing.Close();
            _stack.RemoveAt(_stack.Count - 1);
            Current.SetVisible(true);

            // Return to the button that opened the closed panel.
            Selectable opener = Current.Find(closing.Name);
            MenuUi.SuppressSelectSfx();
            Select(opener != null ? opener : Current.First);
            Turned();
        }

        void Turned()
        {
            IReadOnlyList<IReadOnlyList<InputDevice>> seats = _seats?.Invoke();
            _pair.Turn();
            _pair.Set(seats);
            PageOfSides(seats);
            _pair.Show(Current);
        }

        /// <summary>The page on which each has a side of their own, if it is the one that shows: it hears whose devices are whose.</summary>
        ButtonsPage PageOfSides(IReadOnlyList<IReadOnlyList<InputDevice>> seats)
        {
            if (!Current.Root.TryGetComponent(out ButtonsPage page))
            {
                return null;
            }

            page.Sit(seats, _pair);
            return page;
        }

        /// <summary>Hides every panel.</summary>
        public void Clear()
        {
            foreach (MenuPanel panel in _stack)
            {
                panel.Close();
            }

            _stack.Clear();
            _pair.Set(null);
        }

        /// <summary>Call every frame while the menu is open.</summary>
        public void Tick()
        {
            if (Current == null)
            {
                return;
            }

            IReadOnlyList<IReadOnlyList<InputDevice>> seats = _seats?.Invoke();
            bool two = seats != null && seats.Count >= MenuPair.Players;
            ButtonsPage sides = PageOfSides(seats);
            if (MenuKeys.Choosing && !two)
            {
                return;
            }

            _pair.Set(seats);
            if (!two && MenuUi.CancelPressedThisFrame())
            {
                Back();
                return;
            }

            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected == null || !selected.activeInHierarchy)
            {
                Select(Current.First);
                selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            }

            if (two)
            {
                MenuPanel page = Current;
                _pair.Tick(page, seats, Back, () => Current == page, player => sides != null && sides.IsBusy(player));
                if (Current != null)
                {
                    _pair.Show(Current);
                }

                return;
            }

            _pair.Show(Current);

            // J (MenuKeys), a pad's X and the button that goes on everywhere else (Space) choose here too, beside Enter and A.
            if (selected != null && selected.activeInHierarchy && FreshSubmitPress())
            {
                ExecuteEvents.Execute(selected, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
            }
        }

        bool FreshSubmitPress()
        {
            if (MenuKeys.OnPressedThisFrame || _enter != null && _enter())
            {
                return true;
            }

            for (int i = 0; i < InputSystem.devices.Count; i++)
            {
                InputDevice device = InputSystem.devices[i];
                if (device is Keyboard keyboard && keyboard.spaceKey.wasPressedThisFrame)
                {
                    return true;
                }

                if (device is Gamepad pad && pad.buttonWest.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        static void Select(Selectable item)
        {
            if (item != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(item.gameObject);
            }
        }
    }
}
