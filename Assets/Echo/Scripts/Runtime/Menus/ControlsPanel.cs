using UnityEngine;

namespace Echo.Menus
{
    /// <summary>
    /// What every button does, shared by the title and pause menus: its name in the middle, the keys on one side and a pad on the
    /// other, or each player's own. Most of it the players can change to what they like
    /// (<see cref="ButtonsPage"/>); below that stands what always stays the same.
    /// </summary>
    public static class ControlsPanel
    {
        public const string Name = "Controls";
        public const string SaveLabel = "Save";
        public const string UsualLabel = "The usual ones";

        public static MenuPanel Create(Transform canvas, Color background, System.Action back)
        {
            var panel = new MenuPanel(canvas, Name, "Controls", background, itemHeight: 50f, spacing: 1f, titleHeight: 74f, titleFontSize: 52);
            ((RectTransform)panel.Column).sizeDelta = new Vector2(1400f, 0f);
            panel.LetScroll();
            ButtonsPage.Fill(panel);
            panel.AddButton("Back", () => back());
            return panel;
        }
    }
}
