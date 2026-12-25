using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>One screen of a menu: a title and a vertical list of items navigated up/down.</summary>
    public sealed class MenuPanel
    {
        readonly List<Selectable> _items = new List<Selectable>();
        readonly float _itemHeight;

        public MenuPanel(Transform canvas, string name, string title, Color background, float itemHeight = MenuUi.ItemHeight, float spacing = 10f, float titleHeight = 104f, int titleFontSize = 64)
        {
            _itemHeight = itemHeight;
            var root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(canvas, false);
            var image = root.AddComponent<Image>();
            image.color = background;
            MenuUi.Stretch((RectTransform)root.transform, 0f);
            Root = root;

            string artKey = ResolveBackdropKey(name);
            if (!string.IsNullOrEmpty(artKey))
            {
                MenuBackdrop.Attach(root.transform, artKey, name == "Title" ? "Title Splash Art" : $"{name} Backdrop");
                image.color = MenuUi.DeepNight;
            }

            var column = new GameObject("Column", typeof(RectTransform));
            column.transform.SetParent(root.transform, false);
            var rect = (RectTransform)column.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(name == LevelsPanel.Name ? 780f : MenuUi.ColumnWidth, 0f);
            var layout = column.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            column.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Column = column.transform;

            Name = name;
            TitleText = MenuUi.CreateText(Column, "Title", title, titleFontSize, TextAnchor.MiddleCenter, titleHeight);
            TitleText.fontStyle = FontStyle.Normal;
            TitleText.color = MenuUi.IvoryText;
        }

        static string ResolveBackdropKey(string panelName)
        {
            switch (panelName)
            {
                case "Title":
                case "Levels":
                case "Paused":
                case "Settings":
                case "Controls":
                    return panelName;
                case "Testing":
                    return "Settings";
                default:
                    return null;
            }
        }

        public string Name { get; }
        public GameObject Root { get; }
        public Transform Column { get; }
        public Text TitleText { get; }
        public IReadOnlyList<Selectable> Items => _items;
        public Selectable First => _items.Count > 0 ? _items[0] : null;

        public Button AddButton(string label, UnityEngine.Events.UnityAction onClick)
        {
            Button button = MenuUi.CreateButton(Column, label, onClick, selectOnHover: true, height: _itemHeight);
            Add(button);
            return button;
        }

        public CycleRow AddCycleRow(string label, System.Func<string> value, System.Action<int> step)
        {
            CycleRow row = MenuUi.CreateCycleRow(Column, label, value, step, height: _itemHeight);
            Add(row);
            return row;
        }

        /// <summary>Updates displayed values on all cycle rows (e.g. after Reset Cheats).</summary>
        public void RefreshCycleRows()
        {
            foreach (Selectable item in _items)
            {
                if (item is CycleRow row)
                {
                    row.Refresh();
                }
            }
        }

        public Text AddText(string content, int fontSize, TextAnchor alignment, float height)
        {
            return MenuUi.CreateText(Column, "Text", content, fontSize, alignment, height);
        }

        /// <summary>The button or row whose label is <paramref name="label"/>; null if none.</summary>
        public Selectable Find(string label)
        {
            return _items.Find(item => item.name == label);
        }

        public void SetVisible(bool visible)
        {
            Root.SetActive(visible);
            if (visible)
            {
                foreach (Selectable item in _items)
                {
                    if (item is CycleRow row)
                    {
                        row.Refresh();
                    }
                }
            }
        }

        void Add(Selectable item)
        {
            // Explicit up/down wrap-around; left/right is left to option rows.
            if (_items.Count > 0)
            {
                Selectable previous = _items[_items.Count - 1];
                SetVertical(previous, previous.navigation.selectOnUp, item);
                SetVertical(item, previous, _items[0]);
                SetVertical(_items[0], item, _items.Count > 1 ? _items[0].navigation.selectOnDown : item);
            }
            else
            {
                SetVertical(item, item, item);
            }

            _items.Add(item);
        }

        static void SetVertical(Selectable item, Selectable up, Selectable down)
        {
            item.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = up,
                selectOnDown = down,
            };
        }
    }
}
