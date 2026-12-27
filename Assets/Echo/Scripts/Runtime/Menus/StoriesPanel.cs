using System;
using System.Collections.Generic;
using Echo.Story;
using UnityEngine;

namespace Echo.Menus
{
    /// <summary>The comics the party has seen so far, by the names of their stages, to look at them again (<see cref="StoryViewer"/>).</summary>
    public static class StoriesPanel
    {
        public const string Name = "Story";

        /// <param name="pages">As in <see cref="ToldStories"/>.</param>
        /// <param name="show">Shows the chosen one.</param>
        public static MenuPanel Open(Transform canvas, Color background, MenuStack stack, IReadOnlyList<string> pages, Action<string> show)
        {
            MenuPanel panel = LevelsPanel.List(canvas, Name, background);
            foreach (string page in pages)
            {
                LevelsPanel.Row(panel, ToldStories.TitleOf(page), 24f, () => show(page));
            }

            panel.AddText("", 1, TextAnchor.MiddleCenter, 12f);
            panel.AddButton("Back", stack.Back);
            panel.LetScroll();
            panel.Root.AddComponent<GoneWhenClosed>();
            stack.Push(panel);
            return panel;
        }
    }
}
