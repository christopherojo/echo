using System.Collections.Generic;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.Story;
using Echo.UI;
using Echo.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// The pause menu, for keyboard and pads: what each player has chosen (<see cref="UpgradesPanel"/>), the numbers of this
    /// stage (<see cref="StageStatsPage"/>), settings and the way out. The numbers can also be looked at while playing, with
    /// <c>I</c> or a click of the left stick; <c>Tab</c> and <c>D-pad Down</c> belong to <see cref="ProgressionHud"/>.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        public const string StageStatsLabel = "Stage Stats";
        public const string RestartLabel = "Restart";
        public const string QuitLabel = "Quit to title";
        public const string StayLabel = "Stay";
        public const string BeginAgainLabel = "Begin again";
        public const string LeaveLabel = "Leave";
        static readonly Color Background = new Color(0f, 0f, 0f, 0.75f);

        [SerializeField] PlayerJoinManager _joinManager;

        Canvas _canvas;
        MenuStack _stack;
        MenuPanel _root;
        MenuPanel _statsPanel;
        StageStatsPage _statsPage;
        GameObject _quickStatsOverlay;

        public bool IsOpen => GamePause.IsPaused;
        public bool IsStatsOverlayOpen => _quickStatsOverlay != null && _quickStatsOverlay.activeSelf;
        public MenuStack Stack => _stack;

        void Awake()
        {
            MenuUi.EnsureEventSystem();
            _canvas = MenuUi.CreateCanvas("Pause Menu", 10);
            _canvas.transform.SetParent(transform, false);

            _stack = new MenuStack(cancelAtRoot: Close, Seats);
            MenuPanel testing = TestingPanel.Create(_canvas.transform, Background,
                () => LevelsPanel.Open(_canvas.transform, Background, _stack, PlayStage), _stack.Back, _joinManager);
            MenuPanel settings = SettingsPanel.Create(_canvas.transform, Background, _stack.Back);
            MenuPanel controls = ControlsPanel.Create(_canvas.transform, Background, _stack.Back);
            _statsPanel = BuildStageStatsPanel(_canvas.transform);
            testing.SetVisible(false);
            settings.SetVisible(false);
            controls.SetVisible(false);
            _statsPanel.SetVisible(false);

            _root = new MenuPanel(_canvas.transform, "Paused", "Paused", Background);
            _root.AddButton("Resume", Close);
            _root.AddButton(UpgradesPanel.Name, () => UpgradesPanel.Open(_canvas.transform, Background, _stack));
            _root.AddButton(StageStatsLabel, OpenStageStats);
            _root.AddButton(RestartLabel, AskToRestart);
            _root.AddButton(SettingsPanel.Name, () => _stack.Push(settings));
            _root.AddButton(ControlsPanel.Name, () => _stack.Push(controls));
            _root.AddButton(TestingPanel.Name, () => _stack.Push(testing));
            _root.AddButton(QuitLabel, AskToQuit);
            _root.SetVisible(false);
        }

        void Update()
        {
            if (StageTravel.IsTravelling || StoryInterlude.IsShown)
            {
                HideQuickStatsOverlay();
                return;
            }

            if (MenuKeys.Choosing)
            {
                // Esc and Start only end the choosing of a button (ButtonsPage).
                return;
            }

            bool pausePressed = AnyPlayerPressedPause();
            if (!GamePause.IsPaused)
            {
                if (FreshQuickStatsTogglePress())
                {
                    ToggleStatsOverlay();
                }

                if (pausePressed)
                {
                    if (IsStatsOverlayOpen)
                    {
                        HideQuickStatsOverlay();
                    }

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
            HideQuickStatsOverlay();
            GamePause.Resume();
        }

        public void Open()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            HideQuickStatsOverlay();
            GamePause.Pause();
            _stack.Push(_root);
        }

        public void Close()
        {
            _stack.Clear();
            GamePause.Resume();
        }

        /// <summary>Opens the numbers of this stage inside the pause menu.</summary>
        public void OpenStageStats()
        {
            RefreshStageStatsPanel();
            _stack.Push(_statsPanel);
        }

        /// <summary>Shows or hides the numbers of this stage while the game goes on.</summary>
        public void ToggleStatsOverlay()
        {
            if (IsStatsOverlayOpen)
            {
                HideQuickStatsOverlay();
                return;
            }

            ShowQuickStatsOverlay();
        }

        public void ShowQuickStatsOverlay()
        {
            HideQuickStatsOverlay();
            StageStatsPage page = StageStatsPage.Open(_canvas.transform, Party, small: true);
            _quickStatsOverlay = page != null ? page.gameObject : null;
        }

        public void HideQuickStatsOverlay()
        {
            if (_quickStatsOverlay != null)
            {
                Destroy(_quickStatsOverlay);
                _quickStatsOverlay = null;
            }
        }

        MenuPanel BuildStageStatsPanel(Transform canvasTransform)
        {
            var panel = new MenuPanel(canvasTransform, StageStatsLabel, string.Empty, new Color(InkUi.Night.r, InkUi.Night.g, InkUi.Night.b, 0.94f));
            panel.TitleText.gameObject.SetActive(false);
            var column = (RectTransform)panel.Column;
            // From the lower edge: how high the canvas is depends on the screen.
            column.anchorMin = column.anchorMax = new Vector2(0.5f, 0f);
            column.anchoredPosition = new Vector2(0f, 50f);
            column.sizeDelta = new Vector2(340f, 0f);
            panel.AddButton("Back", _stack.Back);
            return panel;
        }

        void RefreshStageStatsPanel()
        {
            if (_statsPage != null)
            {
                Destroy(_statsPage.gameObject);
            }

            _statsPage = StageStatsPage.Open(_statsPanel.Root.transform, Party, small: false);
            if (_statsPage != null)
            {
                _statsPage.transform.SetAsFirstSibling();
            }
        }

        PlayerJoinManager Party => _joinManager != null ? _joinManager : FindAnyObjectByType<PlayerJoinManager>();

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

        static bool FreshQuickStatsTogglePress()
        {
            for (int i = 0; i < InputSystem.devices.Count; i++)
            {
                InputDevice device = InputSystem.devices[i];
                if (device is Keyboard keyboard && keyboard.iKey.wasPressedThisFrame)
                {
                    return true;
                }

                if (device is Gamepad pad && pad.leftStickButton.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        void AskToRestart()
        {
            QuestionPanel.Open(_canvas.transform, Background, _stack, RestartLabel, "Paused", "Begin again?", LostWords.Restart, StayLabel, BeginAgainLabel, () =>
            {
                string scene = SceneManager.GetActiveScene().name;
                if (PartyHandoff.For(scene) == null)
                {
                    PartyHandoff.SetOut(scene, Seats());
                }

                LoadScene(scene);
            });
        }

        void AskToQuit()
        {
            string lost = LostWords.Quit(SceneManager.GetActiveScene().name, JourneySave.IsOnJourney, JourneySave.Current);
            QuestionPanel.Open(_canvas.transform, Background, _stack, QuitLabel, "Paused", "Leave?", lost, StayLabel, LeaveLabel, () => LoadScene(SceneNames.MainMenu));
        }

        /// <summary>Straight to another stage from a stage, everybody together. The party keeps what it has grown to.</summary>
        void PlayStage(LevelEntry level)
        {
            JourneySave.PlayStage(null);
            PartyHandoff.SetOut(level.Scene, Seats());
            StageTravel.Enter(level.Scene);
        }

        /// <summary>The devices of everybody who plays.</summary>
        List<IReadOnlyList<InputDevice>> Seats() => MenuPress.SeatsOf(Party);

        static void LoadScene(string sceneName)
        {
            GamePause.Resume();
            SceneManager.LoadScene(sceneName);
        }
    }
}
