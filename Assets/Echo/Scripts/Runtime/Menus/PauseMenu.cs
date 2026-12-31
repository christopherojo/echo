using System.Collections.Generic;
using System.Linq;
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
    /// stage (<see cref="StageStatsPage"/>), the comics seen so far (<see cref="StoriesPanel"/>), settings and the way out. The numbers can also be looked at while playing, with
    /// <c>I</c> or a click of the left stick, or whatever they have chosen for it; <c>Tab</c> and <c>D-pad Down</c> belong to <see cref="ProgressionHud"/>.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        public const string StageStatsLabel = "Stage Stats";
        public const string RestartLabel = "Restart";
        public const string QuitLabel = "Quit to title";
        public const string StayLabel = "Stay";
        public const string BeginAgainLabel = "Begin again";
        public const string LeaveLabel = "Leave";

        /// <summary>Above every sign that hangs in the stage (up to 46), below the page of a lost try (60).</summary>
        const int Order = 58;

        static readonly Color Background = new Color(0f, 0f, 0f, 0.75f);

        [SerializeField] PlayerJoinManager _joinManager;

        Canvas _canvas;
        MenuStack _stack;
        MenuPanel _root;
        MenuPanel _statsPanel;
        StageStatsPage _statsPage;
        readonly StickClick[] _statsClicks = Enumerable.Range(0, PlayerDeviceRoster.MaxPlayers).Select(_ => new StickClick()).ToArray();
        GameObject _quickStatsOverlay;
        StoryViewer _story;

        public bool IsOpen => GamePause.IsPaused;
        public bool IsStatsOverlayOpen => _quickStatsOverlay != null && _quickStatsOverlay.activeSelf;
        public MenuStack Stack => _stack;

        /// <summary>The comic that is being looked at over the menu; null if none is.</summary>
        public StoryViewer Story => _story;

        void Awake()
        {
            MenuUi.EnsureEventSystem();
            _canvas = MenuUi.CreateCanvas("Pause Menu", Order);
            _canvas.transform.SetParent(transform, false);

            _stack = new MenuStack(cancelAtRoot: Close, Seats);
            MenuPanel testing = TestingPanel.Create(_canvas.transform, Background,
                () => LevelsPanel.Open(_canvas.transform, Background, _stack, PlayStage),
                () => BossesPanel.Open(_canvas.transform, Background, _stack, PlayBoss), _stack.Back, _joinManager);
            MenuPanel settings = SettingsPanel.Create(_canvas.transform, Background, _stack.Back, () => _joinManager.Players.Count);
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
            if (JourneySaveData.StageIndexFor(gameObject.scene.name) >= 0)
            {
                // The places to practise have no story, nor any part in one.
                _root.AddButton(StoriesPanel.Name, OpenStories);
            }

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
                // Esc and Start only end the choosing of a button (ButtonsPage); the other player may go on in the menu meanwhile.
                _stack.Tick();
                return;
            }

            bool pausePressed = AnyPlayerPressedPause();
            if (_story != null)
            {
                ReadStory(pausePressed);
                return;
            }

            if (!GamePause.IsPaused)
            {
                if (AnyoneAsksForStats())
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
            if (_story != null)
            {
                // The menu first gets its input back, to put it in order as it closes.
                _story.GiveInputBack();
                CloseStory();
            }

            _stack.Clear();
            GamePause.Resume();
        }

        /// <summary>Opens the numbers of this stage inside the pause menu.</summary>
        public void OpenStageStats()
        {
            RefreshStageStatsPanel();
            _stack.Push(_statsPanel);
        }

        /// <summary>The comics of the journey so far. Asked anew each time, for whose journey it is may only be settled by now.</summary>
        void OpenStories()
        {
            bool onJourney = JourneySave.IsOnJourney;
            StoriesPanel.Open(_canvas.transform, Background, _stack, ToldStories.Of(JourneySave.Current, gameObject.scene.name, onJourney), page =>
            {
                if (_story == null)
                {
                    _story = StoryViewer.Open(transform, page, ToldStories.AloneIn(page, JourneySave.Current), Seats);
                }
            });
        }

        /// <summary>Esc is both Pause and the way back to the list. Start closes the menu from here as well, and the comic with it.</summary>
        void ReadStory(bool pausePressed)
        {
            if (pausePressed && !_story.BackPressed)
            {
                Close();
            }
            else if (!_story.Tick())
            {
                CloseStory();
            }
        }

        void CloseStory()
        {
            _story.Close();
            _story = null;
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
            foreach (StickClick click in _statsClicks)
            {
                click.Forget();
            }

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

        /// <summary>
        /// Each with the button they have chosen. What puts the numbers away counts at once; to bring them, a stick somebody runs
        /// with has to be clicked for itself.
        /// </summary>
        bool AnyoneAsksForStats()
        {
            bool asked = false;
            for (int i = 0; _joinManager != null && i < _joinManager.Players.Count && i < _statsClicks.Length; i++)
            {
                PlayerInputSource input = _joinManager.Players[i] != null ? _joinManager.Players[i].InputSource : null;
                if (input != null)
                {
                    asked |= IsStatsOverlayOpen ? input.StatsPressedThisFrame
                        : _statsClicks[i].Tick(input.StatsPressedThisFrame, input.StatsHeld, input.StatsOnWalkingStick, input.Move.magnitude);
                }
            }

            return asked;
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

        void PlayBoss(BossStart boss)
        {
            // What they have grown to here is still theirs; nothing after it is.
            JourneySave.OnGrown(gameObject.scene.name, JourneyProgression.Current);
            JourneySave.PlayBoss(boss, null);
            PartyHandoff.SetOut(boss.Scene, Seats());
            StageTravel.Enter(boss.Scene);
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
