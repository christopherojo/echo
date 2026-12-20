using Echo.Session;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Menus
{
    /// <summary>The title screen: start the level or the arena, settings, controls, quit.</summary>
    public sealed class TitleMenu : MonoBehaviour
    {
        static readonly Color Background = new Color(0.06f, 0.07f, 0.09f, 1f);

        MenuStack _stack;
        MenuPanel _root;

        public MenuStack Stack => _stack;

        void Awake()
        {
            GamePause.Resume();
            MenuUi.EnsureEventSystem();
            Canvas canvas = MenuUi.CreateCanvas("Title Menu", 0);
            canvas.transform.SetParent(transform, false);

            _stack = new MenuStack(cancelAtRoot: null);
            MenuPanel settings = SettingsPanel.Create(canvas.transform, Background, _stack.Back);
            MenuPanel controls = ControlsPanel.Create(canvas.transform, Background, _stack.Back);
            settings.SetVisible(false);
            controls.SetVisible(false);

            _root = new MenuPanel(canvas.transform, "Title", "ECHO", Background);
            _root.TitleText.fontSize = 120;
            _root.AddText("1–2 players. Player 2 joins in game: Enter, or hold Start on a controller.", 24, TextAnchor.MiddleCenter, 60f);
            _root.AddButton("Play Level 01", () => SceneManager.LoadScene(SceneNames.Level01));
            _root.AddButton("Combat Arena", () => SceneManager.LoadScene(SceneNames.Arena));
            _root.AddButton("Training Ground", () => SceneManager.LoadScene(SceneNames.Training));
            _root.AddButton(SettingsPanel.Name, () => _stack.Push(settings));
            _root.AddButton(ControlsPanel.Name, () => _stack.Push(controls));
            _root.AddButton("Quit", Quit);
            _stack.Push(_root);
        }

        void Update()
        {
            _stack.Tick();
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
