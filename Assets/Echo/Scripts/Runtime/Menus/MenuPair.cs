using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>A line of a menu that shows who is on it.</summary>
    public interface IMenuMark
    {
        /// <param name="who">One bit for each player who is here; <see cref="MenuPair.Everybody"/> while there is one mark for all.</param>
        /// <param name="last">Who did something last.</param>
        void Mark(int who, int last);
    }

    /// <summary>
    /// Two players in one menu: each goes from line to line with their own devices and has a flower of their own there. The page
    /// is one for both: whoever takes something or goes back first decides where it leads, and both begin anew on what comes. The
    /// game's own selection follows whoever moved last, so that the page moves with them and shows their picture. A third player
    /// goes along with the first one and a fourth with the second (<see cref="Share"/>).
    /// </summary>
    public sealed class MenuPair
    {
        public const int Everybody = -1;
        public const int Players = 2;

        /// <summary>A press of the other one so soon after the page has changed was meant for the page before (s).</summary>
        public const float Settle = 0.3f;

        const float LetGo = 0.35f;

        readonly Selectable[] _at = new Selectable[Players];
        readonly StickSteps[] _steps = { new StickSteps(), new StickSteps() };
        readonly bool[] _holds = new bool[Players];
        GameObject _shown;
        int _last;
        int? _acting;
        int _pointer;
        int _turnedBy;
        float _turnedAt = -10f;

        /// <summary>The devices of all who play on two places: a menu line has room for two flowers only.</summary>
        public static IReadOnlyList<IReadOnlyList<InputDevice>> Share(IReadOnlyList<IReadOnlyList<InputDevice>> seats)
        {
            if (seats == null || seats.Count <= Players)
            {
                return seats;
            }

            var shared = new List<InputDevice>[Players];
            for (int i = 0; i < seats.Count; i++)
            {
                shared[i % Players] ??= new List<InputDevice>();
                shared[i % Players].AddRange(seats[i]);
            }

            return shared;
        }

        /// <summary>Whether two are in the menu now.</summary>
        public bool IsOn { get; private set; }

        /// <summary>The line this player is on.</summary>
        public Selectable At(int player) => _at[player];

        /// <summary>Whose doing it is that something happens now; whatever no device of theirs did is the mouse's.</summary>
        public int Acting => _acting ?? _pointer;

        /// <summary>Another page has come.</summary>
        public void Turn()
        {
            Array.Clear(_at, 0, Players);
            // Whoever is still running, or going down the page before, lets go first.
            Array.Fill(_holds, true);
            _shown = null;
            _last = _turnedBy = Acting;
            _turnedAt = Time.unscaledTime;
        }

        /// <summary>From one mark for everybody to one for each, or back.</summary>
        /// <param name="seats">The devices of each who is there; null or fewer than two: one mark.</param>
        public void Set(IReadOnlyList<IReadOnlyList<InputDevice>> seats)
        {
            bool on = seats != null && seats.Count >= Players;
            _pointer = on ? WhoPoints(seats) : 0;
            if (on)
            {
                // Each frame: whoever chose a button may have given the menu back to all devices.
                Listen(false);
            }
            else if (IsOn)
            {
                Listen(true);
                Array.Clear(_at, 0, Players);
                _last = _pointer;
            }

            IsOn = on;
        }

        /// <summary>Who has the mouse: whoever has the keys.</summary>
        static int WhoPoints(IReadOnlyList<IReadOnlyList<InputDevice>> seats)
        {
            for (int i = 0; i < Players; i++)
            {
                foreach (InputDevice device in seats[i])
                {
                    if (device is Mouse)
                    {
                        return i;
                    }
                }
            }

            return 0;
        }

        static void Listen(bool all)
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.sendNavigationEvents = all;
            }
        }

        /// <summary>What both do in this frame, until one of them has changed the page.</summary>
        /// <param name="isSame">Whether the page is still the one it was.</param>
        /// <param name="isBusy">Whether what that player presses now means something else.</param>
        public void Tick(MenuPanel page, IReadOnlyList<IReadOnlyList<InputDevice>> seats, Action back, Func<bool> isSame, Func<int, bool> isBusy)
        {
            if (EventSystem.current == null)
            {
                return;
            }

            Follow(page);
            for (int i = 0; i < Players; i++)
            {
                Vector2 push = MenuPress.Way(seats[i]);
                bool busy = isBusy(i);
                _holds[i] = busy || _holds[i] && push.magnitude > LetGo;
                Vector2Int way = _steps[i].Tick(_holds[i] ? Vector2.zero : push, Time.unscaledDeltaTime);
                if (busy || _at[i] == null)
                {
                    continue;
                }

                if (way != Vector2Int.zero)
                {
                    Do(i, () => Move(i, way));
                }

                if (i != _turnedBy && Time.unscaledTime - _turnedAt < Settle)
                {
                    continue;
                }

                if (MenuPress.Back(seats[i]))
                {
                    Do(i, back);
                    return;
                }

                if (MenuPress.On(seats[i]))
                {
                    Lead(i);
                    Do(i, () => ExecuteEvents.Execute(_at[i].gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler));
                    if (!isSame())
                    {
                        return;
                    }
                }
            }
        }

        void Do(int player, Action what)
        {
            _acting = player;
            try
            {
                what();
            }
            finally
            {
                _acting = null;
            }
        }

        void Move(int player, Vector2Int way)
        {
            Lead(player);
            var data = new AxisEventData(EventSystem.current)
            {
                moveVector = way,
                moveDir = way.x < 0 ? MoveDirection.Left : way.x > 0 ? MoveDirection.Right : way.y > 0 ? MoveDirection.Up : MoveDirection.Down,
            };
            ExecuteEvents.Execute(_at[player].gameObject, data, ExecuteEvents.moveHandler);
            GameObject now = EventSystem.current.currentSelectedGameObject;
            if (now != null && now != _shown && now.TryGetComponent(out Selectable next))
            {
                _shown = now;
                _at[player] = next;
                // The other one may be there already: then the line itself has nothing new to say.
                MenuUi.PlaySelectSfx();
            }
        }

        /// <summary>The menu's own selection goes to where this player is.</summary>
        void Lead(int player)
        {
            _last = player;
            _shown = _at[player].gameObject;
            EventSystem.current.SetSelectedGameObject(_shown);
            _at[player].GetComponent<IMenuMark>()?.Mark(WhoIsAt(_at[player]), player);
        }

        /// <summary>The mouse, or the page itself, has chosen something else; and nobody is nowhere.</summary>
        void Follow(MenuPanel page)
        {
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            Selectable item = selected != null && selected.activeInHierarchy ? selected.GetComponent<Selectable>() : null;
            if (item != null && selected != _shown)
            {
                _at[_pointer] = item;
                _last = _shown == null ? _last : _pointer;
                _shown = selected;
            }

            for (int i = 0; i < Players; i++)
            {
                if (_at[i] == null || !_at[i].IsActive())
                {
                    _at[i] = item != null ? item : page.First;
                }
            }
        }

        int WhoIsAt(Selectable item)
        {
            int who = 0;
            for (int i = 0; i < Players; i++)
            {
                who |= _at[i] == item ? 1 << i : 0;
            }

            return who;
        }

        /// <summary>Every line of the page is told who is on it.</summary>
        public void Show(MenuPanel page)
        {
            if (IsOn)
            {
                Follow(page);
            }

            foreach (Selectable item in page.Items)
            {
                if (item != null && item.TryGetComponent(out IMenuMark mark))
                {
                    mark.Mark(IsOn ? WhoIsAt(item) : Everybody, _last);
                }
            }
        }
    }
}
