using System;
using System.Collections;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.World
{
    /// <summary>
    /// Takes the party from one stage to the next: fades out, records the party (<see cref="PartyHandoff"/>), shows the
    /// connecting-road diorama with the party running across it alongside the editorial <see cref="StageSummaryPanel"/>,
    /// and waits cleanly until ready is confirmed before advancing into the next stage (optionally showing the chapter's
    /// illustrated <see cref="StoryPanelOverlay"/>).
    /// Supports full zero-mouse keyboard/gamepad navigation (<c>A/D</c>, Arrows, Stick/D-pad between <c>CHAPTER PAGE</c>
    /// and <c>READY →</c>; <c>J/Enter/Space/A/X/Start</c> confirms), same-frame StoryPanel re-open protection, and
    /// independent per-player 2P Ready confirmation (<c>P1 READY ✓</c> + <c>P2 READY ✓</c>) with disconnect safety.
    /// </summary>
    public sealed class StageTravel : MonoBehaviour
    {
        static readonly Color32 ReadyBgActive = new Color32(0x0B, 0x1A, 0x2D, 0xF0);
        static readonly Color32 ReadyBgFocused = new Color32(0x16, 0x2E, 0x4D, 0xFA);
        static readonly Color32 ReadyBgWaiting = new Color32(0x07, 0x10, 0x1E, 0xCC);
        static readonly Color32 GoldBorderActive = new Color32(0xDE, 0xB7, 0x78, 0xF5);
        static readonly Color32 GoldBorderPulse = new Color32(0xFF, 0xE6, 0x9E, 0xFF);
        static readonly Color32 GoldBorderMuted = new Color32(0x8A, 0x7A, 0x62, 0x80);
        static readonly Color32 IvoryText = new Color32(0xFF, 0xF3, 0xD8, 0xFF);
        static readonly Color32 MutedText = new Color32(0xB8, 0xB0, 0xA4, 0xCC);
        static readonly Color32 OutlineInk = new Color32(0x04, 0x06, 0x0E, 0xE8);

        static readonly Color32 P1GoldColor = new Color32(0xFF, 0xDE, 0x82, 0xFF);
        static readonly Color32 P1GoldBgReady = new Color32(0x36, 0x29, 0x0E, 0xEB);
        static readonly Color32 P1GoldBorderMuted = new Color32(0x9E, 0x84, 0x4C, 0x90);
        static readonly Color32 P2CyanColor = new Color32(0x74, 0xEC, 0xFF, 0xFF);
        static readonly Color32 P2CyanBgReady = new Color32(0x0C, 0x30, 0x40, 0xEB);
        static readonly Color32 P2CyanBorderMuted = new Color32(0x46, 0x8A, 0x9C, 0x90);
        static readonly Color32 PipBgWaiting = new Color32(0x07, 0x11, 0x20, 0xD8);

        static StageTravel _current;

        StageTravelConfig _config;
        string _scene;
        Action _failed;
        CanvasGroup _group;
        CanvasGroup _picture;
        readonly List<RawImage> _runners = new List<RawImage>();
        readonly List<Image> _readyBorders = new List<Image>();
        readonly List<Image> _storyBorders = new List<Image>();

        Button _readyButton;
        Image _readyBg;
        Text _readyLabel;
        Text _readyHint;

        Button _storyButton;
        Image _storyBg;
        Text _storyLabel;

        // 2P per-player ready state, per-player focus, & status pips.
        bool _twoPlayerReadyMode;
        readonly bool[] _playerReady = new bool[2];
        readonly int[] _playerFocus = { 1, 1 }; // 0 = CHAPTER PAGE, 1 = READY -> (default)
        readonly int[] _stickNavLatch = { 0, 0 };
        readonly List<InputDevice>[] _playerDevices = { new List<InputDevice>(), new List<InputDevice>() };
        readonly Image[] _pipBgs = new Image[2];
        readonly Text[] _pipLabels = new Text[2];
        readonly List<Image>[] _pipBorders = { new List<Image>(), new List<Image>() };

        bool _canConfirm;
        bool _reachedDestination;
        bool _waitingForReady;
        bool _readyConfirmed;

        /// <summary>From leaving one stage until control returns in the next: no pausing, joining or hazards.</summary>
        public static bool IsTravelling => _current != null;

        /// <summary>True while the connecting-road card is up.</summary>
        public static bool ShowingCard => _current != null && _current._picture != null && _current._picture.alpha > 0f;

        /// <summary>True once the next scene is ready to activate and the READY button can be confirmed.</summary>
        public static bool IsReadyToContinue => _current != null && _current._canConfirm;

        /// <summary>True once the runners have reached the destination and the screen is holding for Ready confirmation.</summary>
        public static bool IsWaitingForReady => _current != null && _current._waitingForReady;

        /// <summary>True once the runners have completed their sprint across the connecting road.</summary>
        public static bool HasReachedDestination => _current != null && _current._reachedDestination;

        /// <summary>The live READY UI button on the current transition screen, if active.</summary>
        public static Button ReadyButton => _current != null ? _current._readyButton : null;

        /// <summary>The live CHAPTER PAGE UI button on the current transition screen, if present.</summary>
        public static Button StoryButton => _current != null ? _current._storyButton : null;

        /// <summary>True when Player 1 currently has keyboard/gamepad focus on READY.</summary>
        public static bool IsReadyButtonFocused => _current != null && _current._playerFocus[0] == 1;

        /// <summary>True when Player 1 currently has keyboard/gamepad focus on CHAPTER PAGE.</summary>
        public static bool IsChapterPageFocused => _current != null && _current._storyButton != null && _current._playerFocus[0] == 0;

        /// <summary>True when 2 players are travelling together and both must confirm Ready.</summary>
        public static bool IsTwoPlayerReadyMode => _current != null && _current._twoPlayerReadyMode;

        /// <summary>True if player <paramref name="playerIndex"/> (0 or 1) has confirmed Ready on this transition.</summary>
        public static bool IsPlayerReady(int playerIndex)
        {
            return _current != null && playerIndex >= 0 && playerIndex < _current._playerReady.Length && _current._playerReady[playerIndex];
        }

        /// <summary>Current text of player <paramref name="playerIndex"/>'s 2P Ready status pip, or empty in solo.</summary>
        public static string PlayerReadyPipText(int playerIndex)
        {
            if (_current == null || !_current._twoPlayerReadyMode || playerIndex < 0 || playerIndex >= _current._pipLabels.Length)
            {
                return string.Empty;
            }

            return _current._pipLabels[playerIndex] != null ? _current._pipLabels[playerIndex].text : string.Empty;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            _current = null;
        }

        /// <summary>
        /// Confirms Ready for the whole party (used for solo runs and explicit test helpers).
        /// In 2P co-op UI clicks, <see cref="OnReadyButtonClicked"/> routes through <see cref="ConfirmReady(int)"/>
        /// so clicking with a mouse never bypasses Player 2.
        /// </summary>
        public static bool ConfirmReady()
        {
            if (_current == null || !_current._canConfirm || _current._readyConfirmed)
            {
                return false;
            }

            _current._playerReady[0] = true;
            _current._playerReady[1] = true;
            _current._readyConfirmed = true;
            MenuUi.PlayConfirmSfx();
            return true;
        }

        /// <summary>
        /// Confirms Ready for one specific player (<c>0</c> = Player 1, <c>1</c> = Player 2).
        /// In 2P co-op, the transition will not advance until BOTH connected players have confirmed Ready.
        /// </summary>
        public static bool ConfirmReady(int playerIndex)
        {
            if (_current == null || !_current._canConfirm || _current._readyConfirmed)
            {
                return false;
            }

            if (playerIndex < 0 || playerIndex >= _current._playerReady.Length)
            {
                return false;
            }

            if (!_current._twoPlayerReadyMode)
            {
                return ConfirmReady();
            }

            if (_current._playerReady[playerIndex])
            {
                return false;
            }

            _current._playerReady[playerIndex] = true;
            MenuUi.PlayConfirmSfx();
            if (_current.AllPlayersReady())
            {
                _current._readyConfirmed = true;
            }

            return true;
        }

        /// <summary>Sets keyboard/gamepad focus directly to CHAPTER PAGE (when available) or READY for Player 1.</summary>
        public static void SetFocus(bool chapterPage)
        {
            if (_current == null)
            {
                return;
            }

            int target = chapterPage && _current._storyButton != null ? 0 : 1;
            if (_current._playerFocus[0] != target)
            {
                _current._playerFocus[0] = target;
                MenuUi.PlaySelectSfx();
            }
        }

        public static bool Begin(StageTravelConfig config, PlayerJoinManager joinManager, string scene, int shards, Action failed = null)
        {
            if (IsTravelling)
            {
                return false;
            }

            CrownProgressOverlay.DismissImmediate();

            var root = new GameObject("Stage Travel");
            DontDestroyOnLoad(root);
            _current = root.AddComponent<StageTravel>();
            _current._config = config;
            _current._scene = scene;
            _current._failed = failed;

            string departingScene = SceneManager.GetActiveScene().name;
            int liveCollectibles = GoldenHareTracker.TotalInStage;
            StageStatsSnapshot summary = joinManager != null && joinManager.Stats != null
                ? joinManager.Stats.Snapshot(joinManager.PartyConfig, departingScene, liveCollectibles)
                : null;

            _current.CapturePartyDevices(joinManager != null ? joinManager.Players : null);
            MenuUi.EnsureEventSystem();
            _current.BuildCard(joinManager != null ? joinManager.Players : Array.Empty<PlayerController>(), summary, departingScene, liveCollectibles);
            SoundPlayer.PlayCue(lib => lib.Travel, volume: 0.85f, pitchJitter: 0f, cooldown: 0.1f);
            _current.StartCoroutine(_current.Travel(joinManager, shards));
            return true;
        }

        void OnReadyButtonClicked()
        {
            if (_twoPlayerReadyMode)
            {
                ConfirmReady(ResolvePlayerIndexForDevice(Mouse.current));
                return;
            }

            ConfirmReady();
        }

        void CapturePartyDevices(IReadOnlyList<PlayerController> players)
        {
            _playerDevices[0].Clear();
            _playerDevices[1].Clear();
            _playerReady[0] = false;
            _playerReady[1] = false;
            _playerFocus[0] = 1;
            _playerFocus[1] = 1;
            _stickNavLatch[0] = 0;
            _stickNavLatch[1] = 0;
            _twoPlayerReadyMode = players != null && players.Count >= 2;

            if (players == null)
            {
                return;
            }

            for (int i = 0; i < players.Count && i < 2; i++)
            {
                if (players[i] != null && players[i].InputSource != null)
                {
                    _playerDevices[i].AddRange(players[i].InputSource.Devices);
                }
            }
        }

        bool PlayerHasConnectedDevice(int playerIndex)
        {
            if (playerIndex < 0 || playerIndex >= _playerDevices.Length)
            {
                return false;
            }

            List<InputDevice> list = _playerDevices[playerIndex];
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].added)
                {
                    return true;
                }
            }

            return false;
        }

        bool AllPlayersReady()
        {
            if (!_twoPlayerReadyMode)
            {
                return _playerReady[0];
            }

            // Require at least one actual player confirmation, and every connected player must be ready.
            if (!_playerReady[0] && !_playerReady[1])
            {
                return false;
            }

            bool p1Ready = _playerReady[0] || !PlayerHasConnectedDevice(0);
            bool p2Ready = _playerReady[1] || !PlayerHasConnectedDevice(1);
            return p1Ready && p2Ready;
        }

        int ResolvePlayerIndexForDevice(InputDevice device)
        {
            if (!_twoPlayerReadyMode || device == null)
            {
                return 0;
            }

            for (int i = 0; i < 2; i++)
            {
                if (_playerDevices[i].Contains(device))
                {
                    return i;
                }
            }

            if (device is Keyboard || device is Mouse)
            {
                return 0;
            }

            return !_playerReady[1] ? 1 : 0;
        }

        void OnDestroy()
        {
            if (_current == this)
            {
                _current = null;
            }
        }

        IEnumerator Travel(PlayerJoinManager joinManager, int shards)
        {
            Script(joinManager, Vector2.zero);
            yield return Fade(_group, 0f, 1f, _config.FadeTime);

            // Recorded once the screen is dark, so nothing seen is lost.
            PartyState before = PartyHandoff.Current;
            PartyHandoff.Set(PartyHandoff.Capture(_scene, joinManager.Players, shards));
            AsyncOperation load = Application.CanStreamedLevelBeLoaded(_scene) ? SceneManager.LoadSceneAsync(_scene, LoadSceneMode.Single) : null;
            if (load == null)
            {
                PartyHandoff.Set(before);
                yield return Fade(_group, 1f, 0f, _config.FadeTime);
                Script(joinManager, null);
                _failed?.Invoke();
                Destroy(gameObject);
                yield break;
            }

            load.allowSceneActivation = false;
            _group.blocksRaycasts = true;

            float shown = 0f;
            float cardTime = Mathf.Max(0.01f, _config.CardTime);
            _canConfirm = false;
            _reachedDestination = false;
            _waitingForReady = false;
            _readyConfirmed = false;
            _playerFocus[0] = 1;
            _playerFocus[1] = 1;
            _stickNavLatch[0] = 0;
            _stickNavLatch[1] = 0;
            bool wasShowingStory = false;

            // Never auto-advance when CardTime expires: hold at destination until Ready is confirmed (both players in 2P).
            while (!_readyConfirmed || load.progress < 0.9f)
            {
                shown += Time.unscaledDeltaTime;
                _picture.alpha = Mathf.Clamp01(shown / 0.25f);
                bool arrived = shown >= cardTime;
                _reachedDestination = arrived;
                Run(shown, arrived);

                bool canReady = load.progress >= 0.9f && _picture.alpha >= 0.99f;
                _canConfirm = canReady;
                _waitingForReady = canReady && arrived;

                bool showingStory = StoryPanelOverlay.IsShowing;

                // Continuously re-check 2P readiness so unplugging a partner mid-screen never softlocks.
                if (canReady && _twoPlayerReadyMode && !_readyConfirmed && AllPlayersReady())
                {
                    _readyConfirmed = true;
                }

                // Skip polling on the exact frame StoryPanelOverlay closed so pressing J/Enter/Space/A/X to close
                // CHAPTER PAGE never leaks through and re-opens StoryPanelOverlay in an infinite loop!
                bool storyClosedThisFrame = wasShowingStory || StoryPanelOverlay.LastClosedFrame == Time.frameCount;
                if (canReady && !showingStory && !storyClosedThisFrame && !_readyConfirmed)
                {
                    PollNavigationAndConfirm();
                }

                wasShowingStory = showingStory || StoryPanelOverlay.IsShowing;
                UpdateReadyVisuals(canReady, arrived, shown);
                yield return null;
            }

            // Hide road card cleanly onto dark ink before optional comic story page / scene reveal.
            _canConfirm = false;
            _waitingForReady = false;
            if (_readyButton != null)
            {
                _readyButton.interactable = false;
            }

            if (_storyButton != null)
            {
                _storyButton.interactable = false;
            }

            // Show the incoming chapter's illustrated graphic-novel story page once per journey (when auto-trigger is active).
            if (StoryPanelOverlay.TryAutoShowForStage(_scene))
            {
                while (StoryPanelOverlay.IsShowing)
                {
                    yield return null;
                }
            }

            load.allowSceneActivation = true;
            while (!load.isDone)
            {
                yield return null;
            }

            _group.blocksRaycasts = false;

            // One frame for the new stage to wake up behind the picture; then in they come.
            yield return null;
            joinManager = FindAnyObjectByType<PlayerJoinManager>();
            float reveal = 0f;
            while (reveal < Mathf.Max(_config.RevealTime, _config.RunInTime))
            {
                Script(joinManager, reveal < _config.RunInTime ? Vector2.up : (Vector2?)null);
                _group.alpha = 1f - Mathf.Clamp01(reveal / Mathf.Max(0.01f, _config.RevealTime));
                // The clock that moves the players, from the next frame on: a slow first frame must not use up the run in.
                yield return null;
                reveal += Time.deltaTime;
            }

            Script(joinManager, null);
            Destroy(gameObject);
        }

        void PollNavigationAndConfirm()
        {
            if (_storyButton != null)
            {
                int playerCount = _twoPlayerReadyMode ? 2 : 1;
                for (int p = 0; p < playerCount; p++)
                {
                    int dir = ReadHorizontalNavDirectionForPlayer(p);
                    if (dir < 0 && _playerFocus[p] != 0)
                    {
                        _playerFocus[p] = 0;
                        MenuUi.PlaySelectSfx();
                    }
                    else if (dir > 0 && _playerFocus[p] != 1)
                    {
                        _playerFocus[p] = 1;
                        MenuUi.PlaySelectSfx();
                    }
                }
            }
            else
            {
                _playerFocus[0] = 1;
                _playerFocus[1] = 1;
            }

            // Check every connected device independently so P1 and P2 can confirm independently on the same frame
            // and P2 can always ready up even if P1 moved P1's cursor onto CHAPTER PAGE!
            for (int i = 0; i < InputSystem.devices.Count; i++)
            {
                InputDevice device = InputSystem.devices[i];
                if (!IsFreshConfirmOnDevice(device))
                {
                    continue;
                }

                int owner = _twoPlayerReadyMode ? ResolvePlayerIndexForDevice(device) : 0;
                int ownerFocus = _playerFocus[owner];

                if (ownerFocus == 0 && _storyButton != null)
                {
                    MenuUi.PlayConfirmSfx();
                    StoryPanelOverlay.ShowForStage(_scene);
                    return;
                }

                if (_twoPlayerReadyMode)
                {
                    ConfirmReady(owner);
                }
                else
                {
                    ConfirmReady();
                }
            }
        }

        int ReadHorizontalNavDirectionForPlayer(int playerIndex)
        {
            bool leftPressed = false;
            bool rightPressed = false;
            float maxStickX = 0f;

            for (int i = 0; i < InputSystem.devices.Count; i++)
            {
                InputDevice device = InputSystem.devices[i];
                if (_twoPlayerReadyMode && ResolvePlayerIndexForDevice(device) != playerIndex)
                {
                    continue;
                }

                if (device is Keyboard keyboard)
                {
                    if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
                    {
                        leftPressed = true;
                    }

                    if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
                    {
                        rightPressed = true;
                    }
                }
                else if (device is Gamepad pad)
                {
                    if (pad.dpad.left.wasPressedThisFrame)
                    {
                        leftPressed = true;
                    }

                    if (pad.dpad.right.wasPressedThisFrame)
                    {
                        rightPressed = true;
                    }

                    float x = pad.leftStick.x.ReadValue();
                    if (Mathf.Abs(x) > Mathf.Abs(maxStickX))
                    {
                        maxStickX = x;
                    }
                }
            }

            if (maxStickX < -0.55f)
            {
                if (_stickNavLatch[playerIndex] != -1)
                {
                    _stickNavLatch[playerIndex] = -1;
                    leftPressed = true;
                }
            }
            else if (maxStickX > 0.55f)
            {
                if (_stickNavLatch[playerIndex] != 1)
                {
                    _stickNavLatch[playerIndex] = 1;
                    rightPressed = true;
                }
            }
            else if (Mathf.Abs(maxStickX) < 0.35f)
            {
                _stickNavLatch[playerIndex] = 0;
            }

            if (leftPressed && !rightPressed) return -1;
            if (rightPressed && !leftPressed) return 1;
            return 0;
        }

        static bool IsFreshConfirmOnDevice(InputDevice device)
        {
            if (device is Keyboard keyboard)
            {
                return keyboard.jKey.wasPressedThisFrame
                    || keyboard.enterKey.wasPressedThisFrame
                    || keyboard.numpadEnterKey.wasPressedThisFrame
                    || keyboard.spaceKey.wasPressedThisFrame;
            }

            if (device is Gamepad pad)
            {
                return pad.buttonSouth.wasPressedThisFrame
                    || pad.buttonWest.wasPressedThisFrame
                    || pad.startButton.wasPressedThisFrame;
            }

            return false;
        }

        void UpdateReadyVisuals(bool canReady, bool arrived, float shown)
        {
            if (_readyButton == null)
            {
                return;
            }

            bool interactive = canReady && !StoryPanelOverlay.IsShowing;
            _readyButton.interactable = interactive;
            if (_storyButton != null)
            {
                _storyButton.interactable = interactive;
            }

            UpdateTwoPlayerPips();

            if (!canReady)
            {
                _readyBg.color = ReadyBgWaiting;
                _readyLabel.text = "TRAVELLING...";
                _readyLabel.color = MutedText;
                _readyHint.text = "Preparing the road ahead...";
                SetBorderStyle(_readyBorders, GoldBorderMuted, 2f);
                if (_storyBg != null)
                {
                    _storyBg.color = ReadyBgWaiting;
                    _storyLabel.color = MutedText;
                    SetBorderStyle(_storyBorders, GoldBorderMuted, 1.5f);
                }

                return;
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(shown * 4.6f);
            Color focusGold = Color.Lerp(GoldBorderActive, GoldBorderPulse, pulse);
            bool readyFocused = _storyButton == null || _playerFocus[0] == 1 || (_twoPlayerReadyMode && _playerFocus[1] == 1);
            bool storyFocused = _storyButton != null && (_playerFocus[0] == 0 || (_twoPlayerReadyMode && _playerFocus[1] == 0));

            _readyBg.color = readyFocused ? ReadyBgFocused : ReadyBgActive;
            _readyLabel.color = readyFocused ? GoldBorderPulse : IvoryText;
            if (_twoPlayerReadyMode)
            {
                if (_playerReady[0] && !_playerReady[1])
                {
                    _readyLabel.text = "WAITING P2...";
                }
                else if (_playerReady[1] && !_playerReady[0])
                {
                    _readyLabel.text = "WAITING P1...";
                }
                else
                {
                    _readyLabel.text = "READY  →";
                }
            }
            else
            {
                _readyLabel.text = "READY  →";
            }

            SetBorderStyle(_readyBorders, readyFocused ? focusGold : GoldBorderMuted, readyFocused ? 3.5f : 1.5f);

            if (_storyButton != null && _storyBg != null)
            {
                _storyBg.color = storyFocused ? ReadyBgFocused : ReadyBgActive;
                _storyLabel.color = storyFocused ? GoldBorderPulse : IvoryText;
                SetBorderStyle(_storyBorders, storyFocused ? focusGold : GoldBorderMuted, storyFocused ? 3.5f : 1.5f);
            }

            if (_twoPlayerReadyMode)
            {
                _readyHint.text = _storyButton != null
                    ? "A/D or Stick: Select  ·  Both Players Press J / Enter / Space / A / X to Ready"
                    : "Both Players Press J / Enter / Space / A / X to Ready";
            }
            else
            {
                string prefix = arrived ? string.Empty : "Arriving · ";
                _readyHint.text = _storyButton != null
                    ? $"{prefix}A/D or Stick: Select  ·  J / Enter / Space / A / X: Confirm"
                    : $"{prefix}Press J / Enter / Space / A / X to Continue";
            }
        }

        void UpdateTwoPlayerPips()
        {
            if (!_twoPlayerReadyMode)
            {
                return;
            }

            for (int i = 0; i < 2; i++)
            {
                if (_pipLabels[i] == null || _pipBgs[i] == null)
                {
                    continue;
                }

                bool ready = _playerReady[i];
                bool isP1 = i == 0;
                _pipLabels[i].text = ready ? $"P{i + 1} READY  ✓" : $"P{i + 1} READY  ○";
                _pipLabels[i].color = ready
                    ? (isP1 ? (Color)P1GoldColor : (Color)P2CyanColor)
                    : (isP1 ? Color.Lerp(P1GoldColor, MutedText, 0.45f) : Color.Lerp(P2CyanColor, MutedText, 0.45f));
                _pipBgs[i].color = ready
                    ? (isP1 ? (Color)P1GoldBgReady : (Color)P2CyanBgReady)
                    : (Color)PipBgWaiting;

                Color borderColor = ready
                    ? (isP1 ? (Color)P1GoldColor : (Color)P2CyanColor)
                    : (isP1 ? (Color)P1GoldBorderMuted : (Color)P2CyanBorderMuted);
                SetBorderStyle(_pipBorders[i], borderColor, ready ? 2.5f : 1.5f);
            }
        }

        static void SetBorderStyle(List<Image> borders, Color color, float thickness)
        {
            for (int i = 0; i < borders.Count; i++)
            {
                Image img = borders[i];
                if (img == null)
                {
                    continue;
                }

                img.color = color;
                RectTransform rt = img.rectTransform;
                bool horizontal = rt.sizeDelta.x == 0f;
                rt.sizeDelta = horizontal ? new Vector2(0f, thickness) : new Vector2(thickness, 0f);
            }
        }

        /// <summary>Holds every player's stick here and drops their presses; null gives control back.</summary>
        static void Script(PlayerJoinManager joinManager, Vector2? stick)
        {
            if (joinManager == null)
            {
                return;
            }

            foreach (PlayerController player in joinManager.Players)
            {
                if (player != null && player.InputSource != null)
                {
                    player.InputSource.Scripted = stick;
                }
            }
        }

        static IEnumerator Fade(CanvasGroup group, float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }

            group.alpha = to;
        }

        void BuildCard(IReadOnlyList<PlayerController> players, StageStatsSnapshot summary, string departingScene, int liveCollectibles)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            gameObject.AddComponent<GraphicRaycaster>();

            _group = gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            Image dark = Stretch(Child<Image>("Dark", transform)).GetComponent<Image>();
            dark.color = new Color(0.05f, 0.04f, 0.08f);
            dark.raycastTarget = false;

            RectTransform card = Stretch(Child<CanvasGroup>("Picture", transform));
            _picture = card.GetComponent<CanvasGroup>();
            _picture.alpha = 0f;
            if (_config.Picture != null)
            {
                RawImage road = Child<RawImage>("Road", card);
                road.texture = _config.Picture;
                road.raycastTarget = false;
                var fit = road.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = (float)_config.Picture.width / _config.Picture.height;
                if (_config.Runner.Length > 0 && _config.Path.Length > 1)
                {
                    foreach (PlayerController player in players)
                    {
                        RawImage runner = Child<RawImage>("Runner", road.transform);
                        runner.texture = _config.Runner[0];
                        runner.raycastTarget = false;
                        runner.color = Color.Lerp(new Color(0.12f, 0.08f, 0.14f), player.Color, 0.3f);
                        _runners.Add(runner);
                    }
                }
            }

            // Subtle dark bottom gradient vignette bar so Title & READY button read crisply over any terrain.
            Image footerScrim = Child<Image>("Footer Scrim", card);
            footerScrim.color = new Color32(0x05, 0x0A, 0x15, 0xC4);
            footerScrim.raycastTarget = false;
            RectTransform scrimRect = footerScrim.rectTransform;
            scrimRect.anchorMin = new Vector2(0f, 0f);
            scrimRect.anchorMax = new Vector2(1f, 0f);
            scrimRect.pivot = new Vector2(0.5f, 0f);
            scrimRect.anchoredPosition = Vector2.zero;
            scrimRect.sizeDelta = new Vector2(0f, _twoPlayerReadyMode ? 186f : 156f);

            Image scrimRule = Child<Image>("Footer Rule", footerScrim.transform);
            scrimRule.color = new Color32(0xDE, 0xB7, 0x78, 0x66);
            scrimRule.raycastTarget = false;
            RectTransform ruleRect = scrimRule.rectTransform;
            ruleRect.anchorMin = new Vector2(0.03f, 1f);
            ruleRect.anchorMax = new Vector2(0.97f, 1f);
            ruleRect.pivot = new Vector2(0.5f, 1f);
            ruleRect.anchoredPosition = Vector2.zero;
            ruleRect.sizeDelta = new Vector2(0f, 1.5f);

            if (summary != null)
            {
                StageSummaryPanel.Build(card, summary, departingScene, liveCollectibles);
            }

            Text title = Label("Title", card, _config.Title, 52, new Vector2(0f, 0f), new Vector2(72f, 44f), TextAnchor.LowerLeft);
            title.fontStyle = FontStyle.Bold;

            BuildReadyControls(card);
        }

        void BuildReadyControls(Transform card)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Tactile editorial READY button (bottom-right, warm-gold border).
            var go = new GameObject("Ready Button", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(card, false);
            _readyBg = go.GetComponent<Image>();
            _readyBg.color = ReadyBgWaiting;

            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-72f, 52f);
            rect.sizeDelta = new Vector2(292f, 68f);

            _readyBorders.Clear();
            _readyBorders.Add(AddBorder(go.transform, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 2.5f)));
            _readyBorders.Add(AddBorder(go.transform, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 2.5f)));
            _readyBorders.Add(AddBorder(go.transform, "Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(2.5f, 0f)));
            _readyBorders.Add(AddBorder(go.transform, "Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(2.5f, 0f)));

            _readyButton = go.GetComponent<Button>();
            _readyButton.navigation = new Navigation { mode = Navigation.Mode.None };
            _readyButton.interactable = false;
            ColorBlock colors = _readyButton.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.12f, 1.02f, 1f);
            colors.pressedColor = new Color(0.86f, 0.80f, 0.70f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(0.75f, 0.75f, 0.78f, 0.85f);
            _readyButton.colors = colors;
            _readyButton.onClick.AddListener(OnReadyButtonClicked);
            go.AddComponent<HoverFocusRelay>().Init(() => SetFocus(chapterPage: false));

            _readyLabel = Child<Text>("Label", go.transform);
            _readyLabel.font = font;
            _readyLabel.text = "TRAVELLING...";
            _readyLabel.fontSize = 28;
            _readyLabel.fontStyle = FontStyle.Bold;
            _readyLabel.alignment = TextAnchor.MiddleCenter;
            _readyLabel.color = MutedText;
            _readyLabel.raycastTarget = false;
            Outline labelEdge = _readyLabel.gameObject.AddComponent<Outline>();
            labelEdge.effectColor = OutlineInk;
            labelEdge.effectDistance = new Vector2(1.5f, -1.5f);
            Stretch(_readyLabel);

            _readyHint = Label("Ready Hint", card, "Preparing the road ahead...", 19, new Vector2(1f, 0f), new Vector2(-72f, 16f), TextAnchor.LowerRight);
            _readyHint.color = MutedText;
            _readyHint.rectTransform.sizeDelta = new Vector2(820f, 30f);

            // Optional secondary CHAPTER PAGE button when this stage has an illustrated comic page.
            if (StoryPanelOverlay.HasChapter(_scene))
            {
                var storyGo = new GameObject("Story Button", typeof(RectTransform), typeof(Image), typeof(Button));
                storyGo.transform.SetParent(card, false);
                _storyBg = storyGo.GetComponent<Image>();
                _storyBg.color = ReadyBgWaiting;
                var srect = (RectTransform)storyGo.transform;
                srect.anchorMin = srect.anchorMax = srect.pivot = new Vector2(1f, 0f);
                srect.anchoredPosition = new Vector2(-384f, 52f);
                srect.sizeDelta = new Vector2(228f, 68f);

                _storyBorders.Clear();
                _storyBorders.Add(AddBorder(storyGo.transform, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1.5f), GoldBorderMuted));
                _storyBorders.Add(AddBorder(storyGo.transform, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 1.5f), GoldBorderMuted));
                _storyBorders.Add(AddBorder(storyGo.transform, "Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(1.5f, 0f), GoldBorderMuted));
                _storyBorders.Add(AddBorder(storyGo.transform, "Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(1.5f, 0f), GoldBorderMuted));

                _storyButton = storyGo.GetComponent<Button>();
                _storyButton.navigation = new Navigation { mode = Navigation.Mode.None };
                _storyButton.interactable = false;
                _storyButton.colors = colors;
                _storyButton.onClick.AddListener(() => StoryPanelOverlay.ShowForStage(_scene));
                storyGo.AddComponent<HoverFocusRelay>().Init(() => SetFocus(chapterPage: true));

                _storyLabel = Child<Text>("Label", storyGo.transform);
                _storyLabel.font = font;
                _storyLabel.text = "CHAPTER PAGE";
                _storyLabel.fontSize = 20;
                _storyLabel.fontStyle = FontStyle.Bold;
                _storyLabel.alignment = TextAnchor.MiddleCenter;
                _storyLabel.color = IvoryText;
                _storyLabel.raycastTarget = false;
                Outline sedge = _storyLabel.gameObject.AddComponent<Outline>();
                sedge.effectColor = OutlineInk;
                sedge.effectDistance = new Vector2(1.5f, -1.5f);
                Stretch(_storyLabel);
            }

            // Crisp side-by-side 2P Ready status pips directly above the READY button.
            if (_twoPlayerReadyMode)
            {
                BuildPlayerReadyPip(card, font, 0, new Vector2(-224f, 130f), "P1 Ready Pip", P1GoldBorderMuted);
                BuildPlayerReadyPip(card, font, 1, new Vector2(-72f, 130f), "P2 Ready Pip", P2CyanBorderMuted);
                UpdateTwoPlayerPips();
            }
        }

        void BuildPlayerReadyPip(Transform card, Font font, int playerIndex, Vector2 offset, string name, Color borderColor)
        {
            var pipGo = new GameObject(name, typeof(RectTransform), typeof(Image));
            pipGo.transform.SetParent(card, false);
            Image bg = pipGo.GetComponent<Image>();
            bg.color = PipBgWaiting;
            bg.raycastTarget = false;
            _pipBgs[playerIndex] = bg;

            var rect = (RectTransform)pipGo.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = offset;
            rect.sizeDelta = new Vector2(140f, 38f);

            _pipBorders[playerIndex].Clear();
            _pipBorders[playerIndex].Add(AddBorder(pipGo.transform, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1.5f), borderColor));
            _pipBorders[playerIndex].Add(AddBorder(pipGo.transform, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 1.5f), borderColor));
            _pipBorders[playerIndex].Add(AddBorder(pipGo.transform, "Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(1.5f, 0f), borderColor));
            _pipBorders[playerIndex].Add(AddBorder(pipGo.transform, "Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(1.5f, 0f), borderColor));

            Text label = Child<Text>("Label", pipGo.transform);
            label.font = font;
            label.text = $"P{playerIndex + 1} READY  ○";
            label.fontSize = 16;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = playerIndex == 0 ? (Color)P1GoldColor : (Color)P2CyanColor;
            label.raycastTarget = false;
            Outline edge = label.gameObject.AddComponent<Outline>();
            edge.effectColor = OutlineInk;
            edge.effectDistance = new Vector2(1.25f, -1.25f);
            Stretch(label);
            _pipLabels[playerIndex] = label;
        }

        static Image AddBorder(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 sizeDelta, Color? color = null)
        {
            Image img = Child<Image>(name, parent);
            img.color = color ?? GoldBorderMuted;
            img.raycastTarget = false;
            RectTransform rect = img.rectTransform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = sizeDelta;
            return img;
        }

        /// <summary>Moves the silhouettes along the connecting road, easing to a calm stop at the destination.</summary>
        void Run(float shown, bool arrived)
        {
            float t = Mathf.Clamp01(shown / Mathf.Max(0.01f, _config.CardTime));
            for (int i = 0; i < _runners.Count; i++)
            {
                Vector3 at = _config.At(Mathf.Sin(t * Mathf.PI * 0.5f) - i * 0.08f);
                var rect = (RectTransform)_runners[i].transform;
                int frameIndex = arrived
                    ? 0
                    : (int)(shown * _config.RunnerFrameRate + i * 3) % _config.Runner.Length;
                Texture2D frame = _config.Runner[frameIndex];
                _runners[i].texture = frame;
                float height = ((RectTransform)rect.parent).rect.height * at.z;
                rect.pivot = new Vector2(0.5f, 0f);
                rect.anchorMin = rect.anchorMax = new Vector2(at.x, at.y);
                rect.sizeDelta = new Vector2(height * frame.width / frame.height, height);
            }
        }

        static T Child<T>(string name, Transform parent) where T : Component
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            return child.AddComponent<T>();
        }

        static RectTransform Stretch(Component part)
        {
            var rect = (RectTransform)part.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        static Text Label(string name, Transform parent, string text, int size, Vector2 corner, Vector2 offset, TextAnchor anchor)
        {
            Text label = Child<Text>(name, parent);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = text;
            label.fontSize = size;
            label.alignment = anchor;
            label.color = IvoryText;
            label.raycastTarget = false;
            Outline edge = label.gameObject.AddComponent<Outline>();
            edge.effectColor = OutlineInk;
            edge.effectDistance = new Vector2(2f, -2f);
            RectTransform rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = offset;
            rect.sizeDelta = new Vector2(1000f, 90f);
            return label;
        }

        sealed class HoverFocusRelay : MonoBehaviour, IPointerEnterHandler
        {
            Action _onHover;

            public void Init(Action onHover) => _onHover = onHover;

            public void OnPointerEnter(PointerEventData eventData) => _onHover?.Invoke();
        }
    }
}
