using Echo.Session;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Menus
{
    /// <summary>
    /// The title screen: begin the campaign, go straight to the War Front (for playtests), the arena, the training
    /// ground or the twin bells, settings, controls, quit.
    /// </summary>
    public sealed class TitleMenu : MonoBehaviour
    {
        static readonly Color Background = new Color(0.06f, 0.07f, 0.09f, 1f);

        MenuStack _stack;
        MenuPanel _root;

        public const string BeginLabel = "Begin";

        public MenuStack Stack => _stack;

        void Awake()
        {
            GamePause.Resume();
            PartyHandoff.Clear();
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
            _root.AddButton(BeginLabel, () => SceneManager.LoadScene(SceneNames.Awakening));
            _root.AddButton("War Front", () => SceneManager.LoadScene(SceneNames.WarFront));
            _root.AddButton("Combat Arena", () => SceneManager.LoadScene(SceneNames.Arena));
            _root.AddButton("Training Ground", () => SceneManager.LoadScene(SceneNames.Training));
            _root.AddButton("Twin Bells (test)", () => SceneManager.LoadScene(SceneNames.TideLock));
            _root.AddButton("Greenwood (test)", () => SceneManager.LoadScene(SceneNames.Greenwood));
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
