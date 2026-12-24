using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// In-game pause menu with full keyboard/gamepad navigation (including Attack confirm <c>J</c> / Gamepad <c>X</c>
    /// via <see cref="MenuStack"/>), an on-demand <c>Stage Stats</c> screen inside the pause menu, and a non-blocking
    /// centered live Stage Stats HUD toggle bound to <c>I</c> (Keyboard) / <c>L3</c> (Gamepad left-stick click) so it
    /// never collides with <see cref="ProgressionHud"/>'s <c>Tab</c> / <c>D-pad Down</c> upgrade drawer.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        public const string StageStatsLabel = "Stage Stats";
        const float QuickStatsRefreshInterval = 0.25f;
        static readonly Color Background = new Color(0f, 0f, 0f, 0.75f);

        [SerializeField] PlayerJoinManager _joinManager;

        Canvas _canvas;
        MenuStack _stack;
        MenuPanel _root;
        MenuPanel _statsPanel;
        RectTransform _statsCardHolder;
        GameObject _quickStatsOverlay;
        float _quickStatsRefreshTimer;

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
                if (FreshQuickStatsTogglePress())
                {
                    ToggleStatsOverlay();
                }

                if (IsStatsOverlayOpen)
                {
                    _quickStatsRefreshTimer += Time.unscaledDeltaTime;
                    if (_quickStatsRefreshTimer >= QuickStatsRefreshInterval)
                    {
                        _quickStatsRefreshTimer = 0f;
                        RebuildQuickStatsCard();
                    }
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

        /// <summary>Opens the live Stage Stats screen inside the pause menu.</summary>
        public void OpenStageStats()
        {
            RefreshStageStatsPanel();
            _stack.Push(_statsPanel);
        }

        /// <summary>Toggles the non-blocking centered live mid-stage Stats HUD overlay (<c>I</c> / <c>L3</c>).</summary>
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

            _quickStatsRefreshTimer = 0f;
            RebuildQuickStatsCard();
        }

        public void HideQuickStatsOverlay()
        {
            if (_quickStatsOverlay != null)
            {
                Destroy(_quickStatsOverlay);
                _quickStatsOverlay = null;
            }

            _quickStatsRefreshTimer = 0f;
        }

        void RebuildQuickStatsCard()
        {
            if (_quickStatsOverlay == null)
            {
                return;
            }

            for (int i = _quickStatsOverlay.transform.childCount - 1; i >= 0; i--)
            {
                Destroy(_quickStatsOverlay.transform.GetChild(i).gameObject);
            }

            StageStatsSnapshot snapshot = CaptureLiveSnapshot();
            if (snapshot == null)
            {
                return;
            }

            // Center cleanly so it never overlaps P1/P2 health/flask bars or ProgressionHud drawers.
            RectTransform card = StageSummaryPanel.Build(
                _quickStatsOverlay.transform,
                snapshot,
                SceneManager.GetActiveScene().name,
                GoldenHareTracker.TotalInStage);
            if (card != null)
            {
                card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
                card.anchoredPosition = new Vector2(0f, -12f);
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

        static void LoadScene(string sceneName)
        {
            GamePause.Resume();
            SceneManager.LoadScene(sceneName);
        }
    }
}
