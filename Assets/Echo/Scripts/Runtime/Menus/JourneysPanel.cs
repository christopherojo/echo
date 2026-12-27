using System;
using System.Collections.Generic;
using Echo.Progression;
using Echo.UI;
using Echo.World;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// The journeys that are kept beside each other (N280), one in each row: where it stands, how far the party has grown and how
    /// many stars it has. The one that was played last, with which "Continue" goes on, says so. An empty row begins one. To the right of a journey is the way to delete it, which asks first.
    /// </summary>
    public static class JourneysPanel
    {
        public const string Name = "Journeys";
        public const string EmptyLabel = "New journey";
        public const string FinishedLabel = "Finished";
        public const string DeleteLabel = "Delete";
        public const string LastLabel = "Last played";

        /// <summary>The width of a journey and of the whole line; what is right of the journey belongs to "Delete" and the flowers round it.</summary>
        const float RowWidth = 760f, Width = 1010f;
        const float RowHeight = 104f;
        const float DeleteWidth = 170f;

        /// <summary>How its row is called on the page.</summary>
        public static string RowOf(int slot) => $"Journey {slot + 1}";

        public static string DeleteOf(int slot) => $"{DeleteLabel} {slot + 1}";

        /// <summary>Built anew each time, for what is in them changes.</summary>
        /// <param name="go">This journey was chosen, whatever is in it.</param>
        /// <param name="delete">This one is to be deleted; nobody has been asked yet.</param>
        public static MenuPanel Open(Transform canvas, Color background, MenuStack stack, Action<int> go, Action<int> delete)
        {
            var panel = new MenuPanel(canvas, Name, Name, background, spacing: 16f, titleHeight: 110f);
            ((RectTransform)panel.Column).sizeDelta = new Vector2(Width, 0f);
            LevelsPanel.Darken(panel, Width);

            var rows = new List<Selectable>();
            var deletes = new Selectable[JourneySave.Slots];
            for (int i = 0; i < JourneySave.Slots; i++)
            {
                int slot = i;
                JourneySaveData save = JourneySave.Peek(slot);
                RectTransform line = InkUi.Child<RectTransform>($"Line {slot + 1}", panel.Column);
                line.gameObject.AddComponent<LayoutElement>().preferredHeight = RowHeight;
                rows.Add(AddJourney(panel, line, slot, save, () => go(slot)));
                if (save.IsUsed)
                {
                    Button button = AddButton(panel, line, DeleteOf(slot), DeleteLabel, () => delete(slot), Width - DeleteWidth, Width);
                    button.GetComponentInChildren<Text>().fontSize = 27;
                    deletes[slot] = button;
                }
            }

            panel.AddText("", 1, TextAnchor.MiddleCenter, 6f);
            rows.Add(panel.AddButton("Back", stack.Back));
            Link(rows, deletes);
            panel.Root.AddComponent<GoneWhenClosed>();
            stack.Push(panel);
            return panel;
        }

        static Button AddJourney(MenuPanel panel, RectTransform line, int slot, JourneySaveData save, UnityEngine.Events.UnityAction go)
        {
            const float name = 118f, level = 566f, stars = 662f;
            string words = !save.IsUsed ? EmptyLabel : save.Finished ? FinishedLabel : LevelsPanel.TitleOf(save.CurrentStageScene);
            Button button = AddButton(panel, line, RowOf(slot), words, go, 0f, RowWidth);
            Text title = button.GetComponentInChildren<Text>();
            title.alignment = TextAnchor.MiddleLeft;
            title.rectTransform.offsetMin = new Vector2(name, 0f);
            title.rectTransform.offsetMax = new Vector2(level - 56f - RowWidth, 0f);

            EchoGlyphs glyphs = EchoGlyphs.Load();
            RectTransform number = At(button.transform, "Which", 58f);
            if (save.Finished)
            {
                InkUi.Picture("Wreath", number, ThingsToFindConfig.Load().Wreath, InkUi.Gold, 0f, 0f, 104f, 104f);
            }

            Count(number, glyphs, slot + 1, save.IsUsed ? InkUi.Cream : new Color(1f, 1f, 1f, 0.4f), 0f, 0.5f, 56f);
            if (!save.IsUsed)
            {
                return button;
            }

            if (slot == JourneySave.Slot)
            {
                PenText last = PenText.Create(LastLabel, button.transform, LastLabel, 22, TextAnchor.MiddleLeft, InkUi.Gold);
                last.StaysOnOneLine = true;
                last.rectTransform.anchorMin = last.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                last.rectTransform.sizeDelta = new Vector2(300f, 26f);
                last.rectTransform.anchoredPosition = new Vector2(name + 150f, -36f);
            }

            RectTransform grown = At(button.transform, "Level", level);
            InkUi.Picture("Ring", grown, glyphs.Ring, InkUi.Gold, 0f, 0f, 78f, 78f);
            Count(grown, glyphs, save.SharedLevel, InkUi.Cream, 0f, 0.5f, 38f);
            RectTransform found = At(button.transform, "Stars", stars);
            InkUi.Picture("Star", found, ThingsToFindConfig.Load().StarFull, InkUi.Gold, 0f, 0f, 56f, 56f);
            Count(found, glyphs, StageStars.Count(save.CaughtHareIds), InkUi.Cream, 36f, 0f, 38f);
            if (SymbolNames.Shown)
            {
                SymbolNames.Write(grown, "Level", InkUi.Cream, 0f, -48f, 90f, 18);
                SymbolNames.Write(found, "Stars", InkUi.Cream, 14f, -48f, 90f, 18);
            }

            return button;
        }

        /// <summary>A place in a row, from its left edge.</summary>
        static RectTransform At(Transform row, string name, float x)
        {
            RectTransform place = InkUi.Place(InkUi.Child<RectTransform>(name, row), 0f, 0f, 0f, 0f);
            place.anchorMin = place.anchorMax = new Vector2(0f, 0.5f);
            place.anchoredPosition = new Vector2(x, 0f);
            return place;
        }

        static void Count(Transform at, EchoGlyphs glyphs, int value, Color color, float x, float pivot, float height)
        {
            NumeralGraphic number = InkUi.Child<NumeralGraphic>("Number", at);
            InkUi.Place(number, x, 0f, 10f, height);
            number.Init(glyphs.Numerals, pivot);
            number.color = color;
            number.Value = value;
        }

        static Button AddButton(MenuPanel panel, RectTransform line, string name, string words, UnityEngine.Events.UnityAction go, float from, float to)
        {
            Button button = InkMenu.CreateButton(line, words, go, RowHeight);
            button.name = name;
            var rect = (RectTransform)button.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(0f, 1f);
            rect.offsetMin = new Vector2(from, 0f);
            rect.offsetMax = new Vector2(to, 0f);
            panel.Add(button);
            return button;
        }

        /// <summary>Up and down from journey to journey, to the right the way to delete it, and there up and down as well.</summary>
        static void Link(IReadOnlyList<Selectable> rows, IReadOnlyList<Selectable> deletes)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                int above = (i + rows.Count - 1) % rows.Count, below = (i + 1) % rows.Count;
                Selectable delete = i < deletes.Count ? deletes[i] : null;
                rows[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit, selectOnUp = rows[above], selectOnDown = rows[below], selectOnRight = delete,
                };
                if (delete != null)
                {
                    delete.navigation = new Navigation
                    {
                        mode = Navigation.Mode.Explicit, selectOnUp = Beside(above), selectOnDown = Beside(below), selectOnLeft = rows[i],
                    };
                }
            }

            Selectable Beside(int row) => row < deletes.Count && deletes[row] != null ? deletes[row] : rows[row];
        }
    }
}
