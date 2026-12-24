using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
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

    /// <summary>The title screen's level selector: every stage in the order of the journey, then the places to practise.</summary>
    public static class LevelsPanel
    {
        public const string Name = "Levels";
        const float Width = 960f;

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
            new LevelEntry("The Lost Valley", "Unfinished homes and the Two Hounds", SceneNames.LostValley),
            new LevelEntry("The Old Capital", "The sunken crown and the Lantern Keeper", SceneNames.OldCapital),
        };

        public static readonly IReadOnlyList<LevelEntry> Practice = new[]
        {
            new LevelEntry("Combat Arena", "Waves of enemies", SceneNames.Arena),
            new LevelEntry("Training Ground", "Dummies, and enemies you place", SceneNames.Training),
            new LevelEntry("Twin Bells (test)", "The planted echo as a puzzle", SceneNames.TideLock),
        };

        public static MenuPanel Create(Transform canvas, Color background, System.Action back)
        {
            var panel = new MenuPanel(canvas, Name, Name, background);
            ((RectTransform)panel.Column).sizeDelta = new Vector2(Width, 0f);
            foreach (LevelEntry stage in Stages)
            {
                Add(panel, stage);
            }

            panel.AddText("Practice", 28, TextAnchor.LowerCenter, 56f);
            foreach (LevelEntry place in Practice)
            {
                Add(panel, place);
            }

            panel.AddText("", 1, TextAnchor.MiddleCenter, 12f);
            panel.AddButton("Back", () => back());
            return panel;
        }

        static void Add(MenuPanel panel, LevelEntry level)
        {
            Button button = panel.AddButton(level.Title, () => SceneManager.LoadScene(level.Scene));
            Text title = button.GetComponentInChildren<Text>();
            title.alignment = TextAnchor.MiddleLeft;
            MenuUi.Stretch(title.rectTransform, 24f);
            Text about = MenuUi.CreateText(button.transform, "About", level.About, 24, TextAnchor.MiddleRight, 0f);
            about.color = new Color(1f, 1f, 1f, 0.75f);
            MenuUi.Stretch(about.rectTransform, 24f);
        }
    }
}
