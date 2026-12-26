using System;
using UnityEngine;

namespace Echo.Menus
{
    /// <summary>
    /// Asks once more before something is lost, and says in plain words what. The answer that changes nothing comes first and is
    /// the one that is chosen; going back is the same as that answer.
    /// </summary>
    public static class QuestionPanel
    {
        /// <param name="name">The button that asked, so that going back ends on it.</param>
        /// <param name="picture">The painting behind it, one of <c>Resources/Menus</c>.</param>
        /// <param name="lost">What going on costs, and what stays.</param>
        public static MenuPanel Open(Transform canvas, Color background, MenuStack stack, string name, string picture, string question,
            string lost, string keep, string goOn, Action onGoOn)
        {
            var panel = new MenuPanel(canvas, name, question, background);
            ((RectTransform)panel.Column).sizeDelta = new Vector2(980f, 0f);
            if (MenuBackdrop.Attach(panel.Root.transform, picture, $"{name} Backdrop") != null)
            {
                panel.Root.GetComponent<UnityEngine.UI.Image>().color = MenuUi.DeepNight;
            }

            panel.AddText(lost, 34, TextAnchor.UpperCenter, 150f);
            panel.AddButton(keep, stack.Back);
            panel.AddButton(goOn, () => onGoOn());
            panel.Root.AddComponent<GoneWhenClosed>();
            stack.Push(panel);
            return panel;
        }
    }
}
