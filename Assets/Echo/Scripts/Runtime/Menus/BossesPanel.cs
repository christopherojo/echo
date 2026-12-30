using System;
using Echo.Progression;
using UnityEngine;

namespace Echo.Menus
{
    /// <summary>Every boss in the order of the journey: straight to the beginning of the fight. Only on the testing page, so all of them are open.</summary>
    public static class BossesPanel
    {
        public const string Name = "Bosses";

        /// <param name="go">Starts the chosen one.</param>
        public static MenuPanel Open(Transform canvas, Color background, MenuStack stack, Action<BossStart> go)
        {
            MenuPanel panel = LevelsPanel.List(canvas, Name, background);
            foreach (BossStart boss in BossStart.All)
            {
                LevelsPanel.Tell(LevelsPanel.Row(panel, boss.Title, 24f, () => go(boss)), LevelsPanel.TitleOf(boss.Scene));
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
