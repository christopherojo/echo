using Echo.Audio;
using Echo.Progression;
using Echo.Session;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// The title screen: full-screen painted art (docs/gameplay/menus/01-title.png) gently breathing in the background,
    /// calm centered title and choices in the deep navy center (Play, Settings, Controls, Quit), and a compact Testing
    /// button tucked cleanly in the bottom-right corner holding the level selector and live testing cheats.
    /// </summary>
    public sealed class TitleMenu : MonoBehaviour
    {
        public const string PlayLabel = "Play";

        MenuStack _stack;
        MenuPanel _root;

        public MenuStack Stack => _stack;

        void Awake()
        {
            GamePause.Resume();
            PartyHandoff.Clear();
            JourneyProgression.Clear();
            JourneyFlasks.Clear();
            Echo.Tutorial.AbilityGuideState.ResetSession();
            SoundPlayer.Attach(gameObject);
            MenuUi.EnsureEventSystem();
            Canvas canvas = MenuUi.CreateCanvas("Title Menu", 0);
            canvas.transform.SetParent(transform, false);

            _stack = new MenuStack(cancelAtRoot: null);
            MenuPanel levels = LevelsPanel.Create(canvas.transform, MenuUi.DeepNight, _stack.Back);
            MenuPanel testing = TestingPanel.Create(canvas.transform, MenuUi.DeepNight, () => _stack.Push(levels), _stack.Back);
            MenuPanel settings = SettingsPanel.Create(canvas.transform, MenuUi.DeepNight, _stack.Back);
            MenuPanel controls = ControlsPanel.Create(canvas.transform, MenuUi.DeepNight, _stack.Back);
            levels.SetVisible(false);
            testing.SetVisible(false);
            settings.SetVisible(false);
            controls.SetVisible(false);

            _root = new MenuPanel(canvas.transform, "Title", "E  C  H  O", MenuUi.DeepNight);
            _root.TitleText.fontSize = 86;
            _root.TitleText.color = MenuUi.IvoryText;
            var colRect = (RectTransform)_root.Column;
            colRect.sizeDelta = new Vector2(540f, 0f);

            _root.AddButton(PlayLabel, () => SceneManager.LoadScene(SceneNames.Awakening));
            _root.AddButton(SettingsPanel.Name, () => _stack.Push(settings));
            _root.AddButton(ControlsPanel.Name, () => _stack.Push(controls));
            _root.AddButton("Quit", Quit);

            // Tuck Testing (level selector + cheats) cleanly into the bottom-right corner.
            Button testingButton = _root.AddButton(TestingPanel.Name, () => _stack.Push(testing));
            TuckToBottomRight(testingButton, _root.Root.transform);

            _stack.Push(_root);
        }

        void Update()
        {
            _stack.Tick();
        }

        static void TuckToBottomRight(Button button, Transform panelRoot)
        {
            button.transform.SetParent(panelRoot, false);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-34f, 28f);
            rect.sizeDelta = new Vector2(170f, 42f);
            Text label = button.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.fontSize = 19;
            }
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
