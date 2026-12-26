using Echo.UI;
using UnityEngine;

namespace Echo.Menus
{
    /// <summary>What every button does, to look up; nothing explains how to use it, shared by the title and pause menus.</summary>
    public static class ControlsPanel
    {
        public const string Name = "Controls";

        static readonly string[,] Rows =
        {
            { "Move", "WASD / arrow keys", "Left stick / D-pad" },
            { "Jump", "Space", "A" },
            { "Dodge roll", "Left Shift", "LT" },
            { "Parry", "L", "B" },
            { "Attack", "J / left mouse", "X" },
            { "Heavy attack", "K / right mouse", "Y" },
            { "Echo", "E", "RB" },
            { "Echo Flask", "Q", "LB" },
            { "Upgrades", "Tab, then 1 / 2 / 3", "D-pad down, then left / up / right" },
            { "Stage stats", "I", "Hold left stick pressed" },
            { "Pause", "Esc", "Start" },
            { "Second player joins", "Enter", "Hold Start" },
            { "Second player leaves", "Hold Backspace", "Hold Back" },
        };

        public static MenuPanel Create(Transform canvas, Color background, System.Action back)
        {
            var panel = new MenuPanel(canvas, Name, "Controls", background);
            ((RectTransform)panel.Column).sizeDelta = new Vector2(1060f, 0f);
            for (int i = 0; i < Rows.GetLength(0); i++)
            {
                AddRow(panel, Rows[i, 0], Rows[i, 1], Rows[i, 2]);
            }

            panel.AddButton("Back", () => back());
            return panel;
        }

        static void AddRow(MenuPanel panel, string action, string keyboard, string controller)
        {
            var row = new GameObject("Row", typeof(RectTransform));
            row.transform.SetParent(panel.Column, false);
            row.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 46f;
            Cell(row.transform, action, InkUi.Gold, 0f, 0.33f);
            Cell(row.transform, keyboard, InkUi.Cream, 0.35f, 0.62f);
            Cell(row.transform, controller, InkUi.Cream, 0.64f, 1f);
        }

        static void Cell(Transform row, string content, Color color, float from, float to)
        {
            PenText text = PenText.Create("Cell", row, content, 28, TextAnchor.MiddleLeft, color);
            text.StaysOnOneLine = true;
            text.rectTransform.anchorMin = new Vector2(from, 0f);
            text.rectTransform.anchorMax = new Vector2(to, 1f);
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        }
    }
}
