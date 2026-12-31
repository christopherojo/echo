using System.Collections.Generic;
using Echo.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>One screen of a menu: a title and a vertical list of items navigated up/down.</summary>
    public sealed class MenuPanel
    {
        readonly List<Selectable> _items = new List<Selectable>();
        readonly Dictionary<Selectable, System.Func<bool>> _onlyWhile = new Dictionary<Selectable, System.Func<bool>>();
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
            rect.sizeDelta = new Vector2(WidthOf(name), 0f);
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
            TitleText = PenText.Create("Title", Column, title, titleFontSize, TextAnchor.UpperCenter, InkUi.Cream);
            TitleText.gameObject.AddComponent<LayoutElement>().preferredHeight = titleHeight;
            // A pull of the brush under it.
            Image line = InkUi.Picture("Line", TitleText.transform, EchoGlyphs.Load().Rule, InkUi.Gold, 0f, 0f, 430f, 24f);
            line.rectTransform.anchorMin = line.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            line.rectTransform.anchoredPosition = new Vector2(0f, titleHeight * 0.2f);
        }

        /// <summary>Rows with something on both sides need more room than a list of buttons.</summary>
        static float WidthOf(string name)
        {
            switch (name)
            {
                case SettingsPanel.Name:
                case TestingPanel.Name:
                case LevelsPanel.Name:
                    return 800f;
                default:
                    return MenuUi.ColumnWidth;
            }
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
                case TestingPanel.Name:
                case BossesPanel.Name:
                    return "Settings";
                case StoriesPanel.Name:
                case JourneysPanel.Name:
                    return LevelsPanel.Name;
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
            Button button = InkMenu.CreateButton(Column, label, onClick, _itemHeight);
            Add(button);
            return button;
        }

        public CycleRow AddCycleRow(string label, System.Func<string> value, System.Action<int> step)
        {
            CycleRow row = InkMenu.CreateCycleRow(Column, label, value, step, _itemHeight);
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

        /// <summary>For a page with many rows: it moves with the row one is on when the screen is too low for all of it.</summary>
        public void LetScroll() => MenuScroll.Attach((RectTransform)Root.transform, (RectTransform)Column);

        /// <summary>A word over the rows that belong together.</summary>
        public void AddHeading(string words) => AddText(words, 34, TextAnchor.LowerCenter, 62f).color = InkUi.Gold;

        public Text AddText(string content, int fontSize, TextAnchor alignment, float height)
        {
            PenText text = PenText.Create("Text", Column, content, fontSize, alignment, InkUi.Cream);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            return text;
        }

        /// <summary>The button or row whose label is <paramref name="label"/>; null if none.</summary>
        public Selectable Find(string label)
        {
            return _items.Find(item => item.name == label);
        }

        /// <summary>Hides it for good, not only until the page over it is closed.</summary>
        public void Close()
        {
            SetVisible(false);
            if (Root.TryGetComponent(out GoneWhenClosed _))
            {
                Object.Destroy(Root);
            }
        }

        public void SetVisible(bool visible)
        {
            Root.SetActive(visible);
            if (visible)
            {
                Sift();
                foreach (Selectable item in _items)
                {
                    if (item is CycleRow row)
                    {
                        row.Refresh();
                    }
                }
            }
        }

        /// <summary>This one only stands there while something holds. It is asked whenever the page opens.</summary>
        public void OnlyWhile(Selectable item, System.Func<bool> holds) => _onlyWhile[item] = holds;

        /// <summary>Takes away what isn't wanted now, and lets the way up and down pass over it.</summary>
        public void Sift()
        {
            if (_onlyWhile.Count == 0)
            {
                return;
            }

            foreach (KeyValuePair<Selectable, System.Func<bool>> one in _onlyWhile)
            {
                one.Key.gameObject.SetActive(one.Value());
            }

            List<Selectable> there = _items.FindAll(item => item.gameObject.activeSelf);
            for (int i = 0; i < there.Count; i++)
            {
                SetVertical(there[i], there[(i + there.Count - 1) % there.Count], there[(i + 1) % there.Count]);
            }
        }

        /// <summary>Puts something of another kind, already in the <see cref="Column"/>, into the way up and down.</summary>
        public void Add(Selectable item)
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
