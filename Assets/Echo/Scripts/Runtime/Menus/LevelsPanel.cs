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
        public const string ClearLabel = "Clear stars and progress";
        const float Width = 960f;
        const float Dark = 0.34f;

        public static readonly IReadOnlyList<LevelEntry> Stages = new[]
        {
            new LevelEntry("Awakening", "The start, up to the Mill Hare", SceneNames.Awakening),
            new LevelEntry("War Front and Saltcoast", "The road to the Guard-lord", SceneNames.WarFront),
            new LevelEntry("The Salt Pans", "Three seals and the Mirror Ray", SceneNames.SaltPans),
            new LevelEntry("Greenwood", "The cedar valley and the Belfry Stag", SceneNames.Greenwood),
            new LevelEntry("Highmarch's Road", "Up the mountain to the shut gate", SceneNames.Highmarch),
            new LevelEntry("The Buried Pass", "The gale and the Clockhorn Ram", SceneNames.BuriedPass),
            new LevelEntry("Ashforge", "The cold works and the Kiln Pangolin", SceneNames.Ashforge),
            new LevelEntry("Fenlight", "A dark town and the Lantern Heron", SceneNames.Fenlight),
            new LevelEntry("The Lost Valley", "Three homes and the two Hounds", SceneNames.LostValley),
            new LevelEntry("The Old Capital", "Three roots, the night and the Lantern Keeper", SceneNames.OldCapital),
        };

        public static readonly IReadOnlyList<LevelEntry> Practice = new[]
        {
            new LevelEntry("Combat Arena", "Waves of enemies", SceneNames.Arena),
            new LevelEntry("Training Ground", "Dummies, and enemies you place", SceneNames.Training),
            new LevelEntry("Twin Bells (test)", "The planted echo as a puzzle", SceneNames.TideLock),
            new LevelEntry("The Last Span (test)", "A gorge and the Cablewright", SceneNames.LastSpan),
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
        /// <param name="clear">Asked to delete everything, stars and all, for somebody new; null while there is nothing to delete.</param>
        public static MenuPanel Open(Transform canvas, Color background, MenuStack stack, Action<LevelEntry> go, Action clear = null)
        {
            var panel = new MenuPanel(canvas, Name, Name, background, itemHeight: 52f, spacing: 4f, titleHeight: 86f, titleFontSize: 54);
            ((RectTransform)panel.Column).sizeDelta = new Vector2(Width, 0f);

            // The paintings are bright in the middle: a dark band behind the words, soft at its sides.
            Color night = InkUi.Night;
            for (int i = 0; i < 3; i++)
            {
                night.a = 0.34f;
                Image band = InkUi.Picture("Band", panel.Root.transform, null, night, 0f, 0f, Width + 90f + i * 90f, 1400f);
                band.enabled = true;
                band.transform.SetSiblingIndex(panel.Column.GetSiblingIndex());
            }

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
            if (clear != null)
            {
                MenuUi.TuckToBottomRight(panel.AddButton(ClearLabel, () => clear()), panel.Root.transform, 330f);
            }

            panel.Root.AddComponent<GoneWhenClosed>();
            stack.Push(panel);
            return panel;
        }

        static void Add(MenuPanel panel, LevelEntry level, Action<LevelEntry> go)
        {
            bool open = IsOpen(level);
            Button button = panel.AddButton(level.Title, () =>
            {
                if (open)
                {
                    go(level);
                }
            });
            button.interactable = open;
            Text title = button.GetComponentInChildren<Text>();
            title.alignment = TextAnchor.MiddleLeft;
            MenuUi.Stretch(title.rectTransform, 24f);
            title.rectTransform.offsetMin = new Vector2(66f, title.rectTransform.offsetMin.y);
            if (!open)
            {
                // Its name to look forward to, and nothing of what waits there.
                button.gameObject.AddComponent<CanvasGroup>().alpha = Dark;
                return;
            }

            Echo.World.StageStars.Show(button.transform, level.Scene, 34f, 40f);
            PenText about = PenText.Create("About", button.transform, level.About, 23, TextAnchor.MiddleRight, new Color(1f, 1f, 1f, 0.7f));
            MenuUi.Stretch(about.rectTransform, 24f);
        }
    }
}
