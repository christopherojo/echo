using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// In-game pause menu with full keyboard/gamepad navigation (including Attack confirm <c>J</c> / Gamepad <c>X</c>),
    /// an on-demand <c>Stage Stats</c> screen inside the pause menu, and an optional live <c>Tab</c> stats overlay
    /// toggle so players can inspect live stage stats anytime mid-run.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        public const string StageStatsLabel = "Stage Stats";
        static readonly Color Background = new Color(0f, 0f, 0f, 0.75f);

        [SerializeField] PlayerJoinManager _joinManager;

        Canvas _canvas;
        MenuStack _stack;
        MenuPanel _root;
        MenuPanel _statsPanel;
        RectTransform _statsCardHolder;
        GameObject _quickStatsOverlay;

        public bool IsOpen => GamePause.IsPaused;
        public bool IsStatsOverlayOpen => _quickStatsOverlay != null && _quickStatsOverlay.activeSelf;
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
            _statsPanel = BuildStageStatsPanel(_canvas.transform);
            levels.SetVisible(false);
            testing.SetVisible(false);
            settings.SetVisible(false);
            controls.SetVisible(false);
            _statsPanel.SetVisible(false);

            _root = new MenuPanel(_canvas.transform, "Paused", "Paused", Background);
            _root.AddButton("Resume", Close);
            _root.AddButton(StageStatsLabel, OpenStageStats);
            _root.AddButton("Restart", () => LoadScene(SceneManager.GetActiveScene().name));
            _root.AddButton(SettingsPanel.Name, () => _stack.Push(settings));
            _root.AddButton(ControlsPanel.Name, () => _stack.Push(controls));
            _root.AddButton(TestingPanel.Name, () => _stack.Push(testing));
            _root.AddButton("Quit to title", () => LoadScene(SceneNames.MainMenu));
            _root.SetVisible(false);
        }

        void Update()
        {
            if (StageTravel.IsTravelling || StoryPanelOverlay.IsShowing)
            {
                HideQuickStatsOverlay();
                return;
            }

            bool pausePressed = AnyPlayerPressedPause();
            if (!GamePause.IsPaused)
            {
                if (FreshTabPress())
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

            // Support Attack (J / Gamepad X) as zero-mouse menu confirm alongside Enter / Space / Gamepad A.
            if (FreshAttackConfirmPress())
            {
                InvokeSelectedButton();
            }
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

        /// <summary>Opens the live Stage Stats screen inside the pause menu.</summary>
        public void OpenStageStats()
        {
            RefreshStageStatsPanel();
            _stack.Push(_statsPanel);
        }

        /// <summary>Toggles the non-blocking live mid-stage Stats HUD overlay (Tab shortcut).</summary>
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
            StageStatsSnapshot snapshot = CaptureLiveSnapshot();
            if (snapshot == null)
            {
                return;
            }

            _quickStatsOverlay = new GameObject("Live Stage Stats Overlay", typeof(RectTransform));
            _quickStatsOverlay.transform.SetParent(_canvas.transform, false);
            var rootRect = (RectTransform)_quickStatsOverlay.transform;
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            StageSummaryPanel.Build(_quickStatsOverlay.transform, snapshot, SceneManager.GetActiveScene().name, GoldenHareTracker.TotalInStage);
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
            var panel = new MenuPanel(canvasTransform, StageStatsLabel, "Stage Stats", Background);
            ((RectTransform)panel.Column).sizeDelta = new Vector2(720f, 0f);

            var holder = new GameObject("Stats Card Holder", typeof(RectTransform), typeof(LayoutElement));
            holder.transform.SetParent(panel.Column, false);
            holder.GetComponent<LayoutElement>().preferredHeight = 412f;
            _statsCardHolder = (RectTransform)holder.transform;

            panel.AddButton("Back", _stack.Back);
            return panel;
        }

        void RefreshStageStatsPanel()
        {
            if (_statsCardHolder == null)
            {
                return;
            }

            for (int i = _statsCardHolder.childCount - 1; i >= 0; i--)
            {
                Destroy(_statsCardHolder.GetChild(i).gameObject);
            }

            StageStatsSnapshot snapshot = CaptureLiveSnapshot();
            if (snapshot == null)
            {
                return;
            }

            RectTransform card = StageSummaryPanel.Build(_statsCardHolder, snapshot, SceneManager.GetActiveScene().name, GoldenHareTracker.TotalInStage);
            if (card != null)
            {
                card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
                card.anchoredPosition = Vector2.zero;
            }
        }

        StageStatsSnapshot CaptureLiveSnapshot()
        {
            PlayerJoinManager manager = _joinManager != null ? _joinManager : FindAnyObjectByType<PlayerJoinManager>();
            StageStats stats = manager != null && manager.Stats != null ? manager.Stats : StageStats.Current;
            if (stats == null)
            {
                return null;
            }

            return stats.Snapshot(manager != null ? manager.PartyConfig : null, SceneManager.GetActiveScene().name, GoldenHareTracker.TotalInStage);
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

        static bool FreshTabPress()
        {
            foreach (InputDevice device in InputSystem.devices)
            {
                if (device is Keyboard keyboard && keyboard.tabKey.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        static bool FreshAttackConfirmPress()
        {
            foreach (InputDevice device in InputSystem.devices)
            {
                if (device is Keyboard keyboard && keyboard.jKey.wasPressedThisFrame)
                {
                    return true;
                }

                if (device is Gamepad pad && pad.buttonWest.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        static void InvokeSelectedButton()
        {
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected == null || !selected.activeInHierarchy)
            {
                return;
            }

            if (selected.TryGetComponent(out Button button) && button.interactable)
            {
                button.onClick.Invoke();
            }
        }

        static void LoadScene(string sceneName)
        {
            GamePause.Resume();
            SceneManager.LoadScene(sceneName);
        }
    }
}
