using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Menus
{
    /// <summary>
    /// In-game pause menu. Any joined player's Pause (Esc / Start) opens it and pauses everyone; Pause again,
    /// Resume, or cancel at the top closes it. Restart reloads the scene; Quit goes back to the title screen.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        static readonly Color Background = new Color(0f, 0f, 0f, 0.75f);

        [SerializeField] PlayerJoinManager _joinManager;

        Canvas _canvas;
        MenuStack _stack;
        MenuPanel _root;

        public bool IsOpen => GamePause.IsPaused;
        public MenuStack Stack => _stack;

        void Awake()
        {
            MenuUi.EnsureEventSystem();
            _canvas = MenuUi.CreateCanvas("Pause Menu", 10);
            _canvas.transform.SetParent(transform, false);

            _stack = new MenuStack(cancelAtRoot: Close);
            MenuPanel levels = LevelsPanel.Create(_canvas.transform, Background, _stack.Back);
            MenuPanel testing = TestingPanel.Create(_canvas.transform, Background, () => _stack.Push(levels), _stack.Back, _joinManager);
            MenuPanel settings = SettingsPanel.Create(_canvas.transform, Background, _stack.Back);
            MenuPanel controls = ControlsPanel.Create(_canvas.transform, Background, _stack.Back);
            levels.SetVisible(false);
            testing.SetVisible(false);
            settings.SetVisible(false);
            controls.SetVisible(false);

            _root = new MenuPanel(_canvas.transform, "Paused", "Paused", Background);
            _root.AddButton("Resume", Close);
            _root.AddButton("Restart", () => LoadScene(SceneManager.GetActiveScene().name));
            _root.AddButton(SettingsPanel.Name, () => _stack.Push(settings));
            _root.AddButton(ControlsPanel.Name, () => _stack.Push(controls));
            _root.AddButton(TestingPanel.Name, () => _stack.Push(testing));
            _root.AddButton("Quit to title", () => LoadScene(SceneNames.MainMenu));
            _root.SetVisible(false);
        }

        void Update()
        {
            if (StageTravel.IsTravelling)
            {
                return;
            }

            bool pausePressed = AnyPlayerPressedPause();
            if (!GamePause.IsPaused)
            {
                if (pausePressed)
                {
                    Open();
                }

                return;
            }

            // Esc is both Pause and the UI cancel: let cancel go back one screen. Start (not a cancel) closes the menu.
            if (pausePressed && !MenuUi.CancelPressedThisFrame())
            {
                Close();
                return;
            }

            _stack.Tick();
        }

        void OnDestroy()
        {
            GamePause.Resume();
        }

        public void Open()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            GamePause.Pause();
            _stack.Push(_root);
        }

        public void Close()
        {
            _stack.Clear();
            GamePause.Resume();
        }

        bool AnyPlayerPressedPause()
        {
            if (_joinManager == null)
            {
                return false;
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && player.InputSource != null && player.InputSource.PausePressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        static void LoadScene(string sceneName)
        {
            GamePause.Resume();
            SceneManager.LoadScene(sceneName);
        }
    }
}
