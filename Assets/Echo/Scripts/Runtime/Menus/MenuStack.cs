using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// Which panel of a menu is showing. Opening a sub-panel pushes it; Back (or the UI cancel button: Esc, B) pops it.
    /// Keeps something selected so a controller can always navigate.
    /// </summary>
    public sealed class MenuStack
    {
        readonly List<MenuPanel> _stack = new List<MenuPanel>();
        readonly System.Action _cancelAtRoot;

        public MenuStack(System.Action cancelAtRoot)
        {
            _cancelAtRoot = cancelAtRoot;
        }

        public MenuPanel Current => _stack.Count > 0 ? _stack[_stack.Count - 1] : null;
        public int Depth => _stack.Count;

        public void Push(MenuPanel panel)
        {
            Current?.SetVisible(false);
            _stack.Add(panel);
            panel.SetVisible(true);
            MenuUi.SuppressSelectSfx();
            Select(panel.First);
        }

        public void Back()
        {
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
        }

        /// <summary>Hides every panel.</summary>
        public void Clear()
        {
            foreach (MenuPanel panel in _stack)
            {
                panel.Close();
            }

            _stack.Clear();
        }

        /// <summary>Call every frame while the menu is open.</summary>
        public void Tick()
        {
            if (Current == null)
            {
                return;
            }

            if (MenuUi.CancelPressedThisFrame())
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

            // Attack (J, X) and the button that goes on everywhere else (Space) choose here too, beside Enter and A.
            if (selected != null && selected.activeInHierarchy && FreshSubmitPress())
            {
                ExecuteEvents.Execute(selected, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
            }
        }

        static bool FreshSubmitPress()
        {
            for (int i = 0; i < InputSystem.devices.Count; i++)
            {
                InputDevice device = InputSystem.devices[i];
                if (device is Keyboard keyboard && (keyboard.jKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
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
