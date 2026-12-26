using System;
using System.Collections.Generic;
using Echo.Capital;
using Echo.Session;
using Echo.Story;
using Echo.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Echo.Menus
{
    /// <summary>
    /// A comic looked at again, over the menu that asked for it, while the game stays paused: whoever presses brings the next
    /// panel, and at its end closes it. Going back closes it at once. The menu below hears nothing until it is gone; it asks each
    /// frame whether the comic is still there (<see cref="Tick"/>).
    /// </summary>
    public sealed class StoryViewer : MonoBehaviour
    {
        const float LongestStep = 0.1f, ComesIn = 0.35f, Goes = 0.2f;

        /// <summary>The last panel is there for so long before a press closes the page (s): that press may still have been for the panel.</summary>
        const float Rest = 0.7f;

        // As the pages in the middle of a stage: over every menu.
        const int Order = 90;

        ResourceRequest _asked;
        StoryPagePlayer _story;
        ReadyMark[] _marks;
        Func<IReadOnlyList<IReadOnlyList<InputDevice>>> _seats;
        GameObject _menuInput;
        GameObject _on;
        int _alone;
        float _openedAt;
        float _shown;
        float _alpha;
        float _leaves = -1f;

        /// <summary>Null until its pictures are there.</summary>
        public StoryPagePlayer Story => _story;

        /// <summary>Somebody has read it to the end or gone back: it fades, and hears nothing any more.</summary>
        public bool IsLeaving => _leaves >= 0f;

        /// <summary>It has all been read: the next press closes it.</summary>
        public bool AtEnd => _story != null && _story.Clock.AtEnd && _story.Clock.SinceLast >= Rest;

        /// <summary>Somebody goes back in this frame.</summary>
        public bool BackPressed => Any(Seats(), MenuPress.Back);

        /// <param name="page">Name of the pages in <c>Resources/Story</c>.</param>
        /// <param name="alone">Who is in the pictures: 0 everybody, 1 or 2 only that player.</param>
        /// <param name="seats">The devices of each who plays; with fewer than two, every device counts.</param>
        public static StoryViewer Open(Transform parent, string page, int alone, Func<IReadOnlyList<IReadOnlyList<InputDevice>>> seats)
        {
            var viewer = new GameObject("Story Viewer").AddComponent<StoryViewer>();
            viewer.transform.SetParent(parent, false);
            InkUi.Screen(viewer.gameObject, Order);
            viewer._alone = alone;
            viewer._seats = seats;
            viewer._openedAt = Time.unscaledTime;
            viewer._asked = StoryPageLink.LoadAsync(page);
            return viewer;
        }

        /// <summary>False when it is over, or if there is no such page: then it wants to be closed.</summary>
        public bool Tick()
        {
            float step = Mathf.Min(Time.unscaledDeltaTime, LongestStep);
            if (IsLeaving)
            {
                return Leave(step);
            }

            TakeInput();
            IReadOnlyList<IReadOnlyList<InputDevice>> seats = Seats();
            // A press as it opens was meant for the list.
            bool listens = Time.unscaledTime - _openedAt >= MenuPair.Settle;
            if (listens && Any(seats, MenuPress.Back))
            {
                MenuUi.PlayBackSfx();
                return Leave(0f);
            }

            if (_story == null)
            {
                return !_asked.isDone || Build(_asked.asset as StoryPageLink, seats);
            }

            if (listens && Any(seats, GoesOn))
            {
                if (AtEnd)
                {
                    return Leave(0f);
                }

                _story.Clock.Next();
            }

            _shown += step;
            _alpha = InkUi.InOut(InkUi.Part(_shown, 0f, ComesIn));
            _story.Tick(step, _alpha, _shown >= ComesIn);
            for (int i = 0; i < _marks.Length; i++)
            {
                IReadOnlyList<InputDevice> devices = i < seats.Count ? seats[i] : Array.Empty<InputDevice>();
                float size = Mathf.MoveTowards(_marks[i].transform.localScale.x, AtEnd ? 1f : 0.7f, step * 2f);
                _marks[i].transform.localScale = Vector3.one * size;
                _marks[i].Show(step, InkUi.Part(_shown, 0.4f, 0.4f) * Mathf.Lerp(0.6f, 1f, (size - 0.7f) / 0.3f), false, devices.Count > 0, LastInput.OnPad(devices), 0f);
            }

            return true;
        }

        /// <summary>Goes, and keeps the menu deaf a moment longer than it is seen: a press of the other one, or one too many, was still for the comic.</summary>
        bool Leave(float step)
        {
            _leaves = Mathf.Max(0f, _leaves) + step;
            if (_story != null)
            {
                _marks[0].transform.parent.gameObject.SetActive(false);
                _story.Tick(step, _alpha * (1f - InkUi.Part(_leaves, 0f, Goes)), false);
            }

            return _leaves < MenuPair.Settle;
        }

        /// <summary>Takes it off the screen at once, sounds and all. The menu hears again from the next frame on.</summary>
        public void Close()
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        /// <summary>The menu's own input works again, on the line it was on.</summary>
        public void GiveInputBack()
        {
            if (_menuInput == null)
            {
                return;
            }

            _menuInput.SetActive(true);
            _menuInput = null;
            if (EventSystem.current != null && _on != null && _on.activeInHierarchy && EventSystem.current.currentSelectedGameObject != _on)
            {
                MenuUi.SuppressSelectSfx();
                EventSystem.current.SetSelectedGameObject(_on);
            }
        }

        void OnDestroy()
        {
            GiveInputBack();
            // Its pictures are large, and nobody else needs them.
            Resources.UnloadUnusedAssets();
        }

        /// <summary>Not yet as it opens: the menu is still in the middle of its frame then.</summary>
        void TakeInput()
        {
            if (_menuInput == null && EventSystem.current != null)
            {
                _on = EventSystem.current.currentSelectedGameObject;
                _menuInput = EventSystem.current.gameObject;
                _menuInput.SetActive(false);
            }
        }

        bool Build(StoryPageLink link, IReadOnlyList<IReadOnlyList<InputDevice>> seats)
        {
            if (link == null || link.Config == null || link.Config.Pages.Length == 0)
            {
                return false;
            }

            // The page asks who is left as it is put together.
            int left = WhoIsLeft.Only;
            WhoIsLeft.Only = _alone;
            _story = StoryPagePlayer.Create(transform, link.Config);
            WhoIsLeft.Only = left;

            RectTransform corner = InkUi.Place(InkUi.Child<RectTransform>("Buttons", transform), 0f, 0f, 1920f, 1080f);
            _marks = new ReadyMark[seats.Count];
            for (int i = 0; i < _marks.Length; i++)
            {
                _marks[i] = ReadyMark.Create(corner, seats.Count > 1 ? CloakColours.For(i) : InkUi.Gold, 804f - (_marks.Length - 1 - i) * 106f, -485f, 84f);
                _marks[i].transform.localScale = Vector3.one * 0.7f;
            }

            return true;
        }

        IReadOnlyList<IReadOnlyList<InputDevice>> Seats()
        {
            IReadOnlyList<IReadOnlyList<InputDevice>> seats = _seats?.Invoke();
            return seats != null && seats.Count >= MenuPair.Players ? seats : new IReadOnlyList<InputDevice>[] { InputSystem.devices };
        }

        static bool Any(IReadOnlyList<IReadOnlyList<InputDevice>> seats, Func<IReadOnlyList<InputDevice>, bool> does)
        {
            for (int i = 0; i < seats.Count; i++)
            {
                if (does(seats[i]))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>As everywhere in the menus, and a click, for there is nothing here to point at.</summary>
        static bool GoesOn(IReadOnlyList<InputDevice> devices)
        {
            for (int i = 0; i < devices.Count; i++)
            {
                if (devices[i] is Mouse mouse && mouse.leftButton.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return MenuPress.On(devices);
        }
    }
}
