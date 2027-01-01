using System;
using System.Collections.Generic;
using Echo.Progression;
using Echo.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>Something to play, as the level selector shows it.</summary>
    public sealed class LevelEntry
    {
        public LevelEntry(string title, string about, string scene)
        {
            Title = title;
            About = about;
            Scene = scene;
        }

        public string Title { get; }

        /// <summary>What is in it, in a few words.</summary>
        public string About { get; }

        public string Scene { get; }
    }

    /// <summary>
    /// The level selector: every stage in the order of the journey, then the places to practise. Stages nobody has reached yet lie
    /// in the dark and can't be chosen, unless the testing page opens them all.
    /// </summary>
    public static class LevelsPanel
    {
        public const string Name = "Levels";
        const float Width = 960f;
        const float Dark = 0.34f;

        public static readonly IReadOnlyList<LevelEntry> Stages = new[]
        {
            new LevelEntry("Awakening", "The start, up to the Mill Hare", SceneNames.Awakening),
            new LevelEntry("War Front and Saltcoast", "The road to the Guard-lord", SceneNames.WarFront),
            new LevelEntry("The Salt Pans", "Three seals and the Mirror Ray", SceneNames.SaltPans),
            new LevelEntry("Greenwood", "The cedar valley and the Belfry Stag", SceneNames.Greenwood),
            new LevelEntry("Highmarch's Road", "Up the mountain to the shut gate", SceneNames.Highmarch),
            new LevelEntry("The Muster Ground", "The snow field and the Drum Captain", SceneNames.MusterGround),
            new LevelEntry("The Buried Pass", "The gale and the Clockhorn Ram", SceneNames.BuriedPass),
            new LevelEntry("The Tangled Mile", "The couriers' road that remembers itself", SceneNames.TangledMile),
            new LevelEntry("Ashforge", "The cold works and the Kiln Pangolin", SceneNames.Ashforge),
            new LevelEntry("The Last Span", "A gorge and the Cablewright", SceneNames.LastSpan),
            new LevelEntry("Fenlight", "A dark town and the Lantern Heron", SceneNames.Fenlight),
            new LevelEntry("The Fen Ferry", "The crossing and the Ferry Warden", SceneNames.FenFerry),
            new LevelEntry("The Lost Valley", "Three homes and the two Hounds", SceneNames.LostValley),
            new LevelEntry("The Old Capital", "Three roots, the night and the Lantern Keeper", SceneNames.OldCapital),
        };

        public static readonly IReadOnlyList<LevelEntry> Practice = new[]
        {
            new LevelEntry("Combat Arena", "Waves without an end, and bosses among them", SceneNames.CombatArena),
            new LevelEntry("Training Ground", "Every move, a course, and any foe you call", SceneNames.TrainingGround),
        };

        public static string TitleOf(string scene)
        {
            foreach (LevelEntry stage in Stages)
            {
                if (stage.Scene == scene)
                {
                    return stage.Title;
                }
            }

            return scene;
        }

        /// <summary>Whether it may be started from here.</summary>
        public static bool IsOpen(LevelEntry level) => TestingCheats.AllStages || JourneySave.Current.HasReached(level.Scene);

        /// <summary>Built anew each time, for what is open and which stars there are changes.</summary>
        /// <param name="go">Starts the chosen one.</param>
        public static MenuPanel Open(Transform canvas, Color background, MenuStack stack, Action<LevelEntry> go)
        {
            MenuPanel panel = List(canvas, Name, background);
            foreach (LevelEntry stage in Stages)
            {
                Add(panel, stage, go);
            }

            panel.AddText("Practice", 28, TextAnchor.LowerCenter, 48f);
            foreach (LevelEntry place in Practice)
            {
                Add(panel, place, go);
            }

            panel.AddText("", 1, TextAnchor.MiddleCenter, 12f);
            panel.AddButton("Back", stack.Back);
            panel.LetScroll();
            panel.Root.AddComponent<GoneWhenClosed>();
            stack.Push(panel);
            return panel;
        }

        /// <summary>An empty page for a list of places, wide enough for a name and a few words about it.</summary>
        internal static MenuPanel List(Transform canvas, string name, Color background)
        {
            var panel = new MenuPanel(canvas, name, name, background, itemHeight: 52f, spacing: 4f, titleHeight: 86f, titleFontSize: 54);
            ((RectTransform)panel.Column).sizeDelta = new Vector2(Width, 0f);
            Darken(panel, Width);
            return panel;
        }

        /// <summary>The paintings are bright in the middle: a dark band behind the words, soft at its sides.</summary>
        internal static void Darken(MenuPanel panel, float width)
        {
            Color night = InkUi.Night;
            night.a = 0.78f;
            SoftBand band = SoftBand.Create(panel.Root.transform, night, width, 1400f, 260f);
            band.transform.SetSiblingIndex(panel.Column.GetSiblingIndex());
        }

        /// <summary>A line of the list, its name at the left.</summary>
        /// <param name="left">Where the name begins, from the line's edge.</param>
        internal static Button Row(MenuPanel panel, string name, float left, UnityEngine.Events.UnityAction go)
        {
            Button button = panel.AddButton(name, go);
            Text title = button.GetComponentInChildren<Text>();
            title.alignment = TextAnchor.MiddleLeft;
            MenuUi.Stretch(title.rectTransform, 24f);
            title.rectTransform.offsetMin = new Vector2(left, title.rectTransform.offsetMin.y);
            return button;
        }

        /// <summary>The few words at the right.</summary>
        internal static void Tell(Button row, string words)
        {
            PenText about = PenText.Create("About", row.transform, words, 23, TextAnchor.MiddleRight, new Color(1f, 1f, 1f, 0.7f));
            MenuUi.Stretch(about.rectTransform, 24f);
        }

        static void Add(MenuPanel panel, LevelEntry level, Action<LevelEntry> go)
        {
            bool open = IsOpen(level);
            Button button = Row(panel, level.Title, 66f, () =>
            {
                if (open)
                {
                    go(level);
                }
            });
            button.interactable = open;
            if (!open)
            {
                // Its name to look forward to, and nothing of what waits there.
                button.gameObject.AddComponent<CanvasGroup>().alpha = Dark;
                return;
            }

            Echo.World.StageStars.Show(button.transform, level.Scene, 34f, 40f);
            Tell(button, level.About);
        }
    }
}
