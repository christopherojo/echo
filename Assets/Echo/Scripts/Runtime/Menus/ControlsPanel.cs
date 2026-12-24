using UnityEngine;

namespace Echo.Menus
{
    /// <summary>Read-only controls reference, shared by the title and pause menus.</summary>
    public static class ControlsPanel
    {
        public const string Name = "Controls";

        static readonly string[,] Rows =
        {
            { "Move", "WASD / arrow keys", "Left stick / D-pad" },
            { "Jump (hold for higher)", "Space", "A" },
            { "Dodge roll", "Left Shift", "Left trigger (LT)" },
            { "Parry", "L", "B" },
            { "Attack (light combo)", "J / left mouse", "X" },
            { "Heavy attack", "K / right mouse", "Y" },
            { "Echo (repeats what you do next)", "E", "Right bumper (RB)" },
            { "Echo Flask (heal)", "Q", "Left bumper (LB)" },
            { "Pause", "Esc", "Tap Start (Menu)" },
            { "Join as player 2", "Enter", "Hold Start (Menu)" },
            { "Leave (player 2)", "Backspace", "Back (View)" },
        };

        public static MenuPanel Create(Transform canvas, Color background, System.Action back)
        {
            var panel = new MenuPanel(canvas, Name, "Controls", background);
            AddRow(panel, "<b>Action</b>", "<b>Keyboard and mouse</b>", "<b>Controller</b>");
            for (int i = 0; i < Rows.GetLength(0); i++)
            {
                AddRow(panel, Rows[i, 0], Rows[i, 1], Rows[i, 2]);
            }

            panel.AddText("In the air: Attack slashes, Heavy plunges and smashes. Out of a roll: Attack dash-slashes, Heavy lunges.\n"
                + "Solo: keyboard and controller both control player 1.", 22, TextAnchor.MiddleCenter, 70f);
            panel.AddButton("Back", () => back());
            return panel;
        }

        static void AddRow(MenuPanel panel, string action, string keyboard, string controller)
        {
            var row = new GameObject("Row", typeof(RectTransform));
            row.transform.SetParent(panel.Column, false);
            row.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 36f;
            Cell(row.transform, action, 0f, 0.4f, TextAnchor.MiddleLeft);
            Cell(row.transform, keyboard, 0.4f, 0.72f, TextAnchor.MiddleLeft);
            Cell(row.transform, controller, 0.72f, 1f, TextAnchor.MiddleLeft);
        }

        static void Cell(Transform row, string content, float from, float to, TextAnchor alignment)
        {
            UnityEngine.UI.Text text = MenuUi.CreateText(row, "Cell", content, 24, alignment, 0f);
            text.supportRichText = true;
            text.rectTransform.anchorMin = new Vector2(from, 0f);
            text.rectTransform.anchorMax = new Vector2(to, 1f);
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        }
    }
}
