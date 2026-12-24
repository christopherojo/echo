using System;
using System.Collections;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.World
{
    /// <summary>
    /// Takes the party from one stage to the next: fades out, records the party (<see cref="PartyHandoff"/>), shows the
    /// connecting-road diorama with the party running across it alongside the editorial <see cref="StageSummaryPanel"/>,
    /// and waits cleanly until a player clicks the tactile READY button (or presses Enter/Space/Gamepad A/Start) before
    /// advancing into the next stage (optionally showing the chapter's illustrated <see cref="StoryPanelOverlay"/>).
    /// Lives outside both scenes and removes itself when it is done.
    /// </summary>
    public sealed class StageTravel : MonoBehaviour
    {
        static readonly Color32 ReadyBgActive = new Color32(0x0B, 0x1A, 0x2D, 0xF0);
        static readonly Color32 ReadyBgWaiting = new Color32(0x07, 0x10, 0x1E, 0xCC);
        static readonly Color32 GoldBorderActive = new Color32(0xDE, 0xB7, 0x78, 0xF5);
        static readonly Color32 GoldBorderPulse = new Color32(0xFF, 0xE2, 0x9C, 0xFF);
        static readonly Color32 GoldBorderMuted = new Color32(0x8A, 0x7A, 0x62, 0x80);
        static readonly Color32 IvoryText = new Color32(0xFF, 0xF3, 0xD8, 0xFF);
        static readonly Color32 MutedText = new Color32(0xB8, 0xB0, 0xA4, 0xCC);
        static readonly Color32 OutlineInk = new Color32(0x04, 0x06, 0x0E, 0xE8);

        static StageTravel _current;

        StageTravelConfig _config;
        string _scene;
        Action _failed;
        CanvasGroup _group;
        CanvasGroup _picture;
        readonly List<RawImage> _runners = new List<RawImage>();
        readonly List<Image> _readyBorders = new List<Image>();
        Button _readyButton;
        Image _readyBg;
        Text _readyLabel;
        Text _readyHint;
        Button _storyButton;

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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            _current = null;
        }

        /// <summary>
        /// Confirms Ready on the active stage transition (same effect as clicking the READY button or pressing Confirm).
        /// </summary>
        public static bool ConfirmReady()
        {
            if (_current == null || !_current._canConfirm || _current._readyConfirmed)
            {
                return false;
            }

            _current._readyConfirmed = true;
            MenuUi.PlayConfirmSfx();
            return true;
        }

        public static bool Begin(StageTravelConfig config, PlayerJoinManager joinManager, string scene, int shards, Action failed = null)
        {
            if (IsTravelling)
            {
                return false;
            }

            var root = new GameObject("Stage Travel");
            DontDestroyOnLoad(root);
            _current = root.AddComponent<StageTravel>();
            _current._config = config;
            _current._scene = scene;
            _current._failed = failed;
            StageStatsSnapshot summary = joinManager != null && joinManager.Stats != null
                ? joinManager.Stats.Snapshot(joinManager.PartyConfig)
                : null;
            MenuUi.EnsureEventSystem();
            _current.BuildCard(joinManager.Players, summary);
            SoundPlayer.PlayCue(lib => lib.Travel, volume: 0.85f, pitchJitter: 0f, cooldown: 0.1f);
            _current.StartCoroutine(_current.Travel(joinManager, shards));
            return true;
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

            // Never auto-advance when CardTime expires: hold at destination until Ready is clicked or Confirm is pressed.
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
                UpdateReadyVisuals(canReady, arrived, shown);

                if (canReady && !StoryPanelOverlay.IsShowing && FreshConfirmPress())
                {
                    ConfirmReady();
                }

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

        void UpdateReadyVisuals(bool canReady, bool arrived, float shown)
        {
            if (_readyButton == null)
            {
                return;
            }

            _readyButton.interactable = canReady && !StoryPanelOverlay.IsShowing;
            if (_storyButton != null)
            {
                _storyButton.interactable = canReady && !StoryPanelOverlay.IsShowing;
            }

            if (!canReady)
            {
                _readyBg.color = ReadyBgWaiting;
                _readyLabel.text = "TRAVELLING...";
                _readyLabel.color = MutedText;
                _readyHint.text = "Preparing the road ahead...";
                SetReadyBorderColor(GoldBorderMuted);
                return;
            }

            _readyBg.color = ReadyBgActive;
            _readyLabel.color = IvoryText;
            if (arrived)
            {
                _readyLabel.text = "READY  →";
                _readyHint.text = "Click READY or press Enter / Space / A";
                float pulse = 0.5f + 0.5f * Mathf.Sin(shown * 4.2f);
                SetReadyBorderColor(Color.Lerp(GoldBorderActive, GoldBorderPulse, pulse));
            }
            else
            {
                _readyLabel.text = "READY  →";
                _readyHint.text = "Arriving — click READY or press Enter / Space / A";
                SetReadyBorderColor(GoldBorderActive);
            }
        }

        void SetReadyBorderColor(Color color)
        {
            for (int i = 0; i < _readyBorders.Count; i++)
            {
                if (_readyBorders[i] != null)
                {
                    _readyBorders[i].color = color;
                }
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

        /// <summary>A fresh confirm press (Enter, Space, Gamepad A or Start). Held buttons from before never trigger it.</summary>
        static bool FreshConfirmPress()
        {
            foreach (InputDevice device in InputSystem.devices)
            {
                if (device is Keyboard keyboard &&
                    (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                {
                    return true;
                }

                if (device is Gamepad pad && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame))
                {
                    return true;
                }
            }

            return false;
        }

        void BuildCard(IReadOnlyList<PlayerController> players, StageStatsSnapshot summary)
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
            footerScrim.color = new Color32(0x05, 0x0A, 0x15, 0xB8);
            footerScrim.raycastTarget = false;
            RectTransform scrimRect = footerScrim.rectTransform;
            scrimRect.anchorMin = new Vector2(0f, 0f);
            scrimRect.anchorMax = new Vector2(1f, 0f);
            scrimRect.pivot = new Vector2(0.5f, 0f);
            scrimRect.anchoredPosition = Vector2.zero;
            scrimRect.sizeDelta = new Vector2(0f, 152f);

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
                StageSummaryPanel.Build(card, summary);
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
            _readyButton.interactable = false;
            ColorBlock colors = _readyButton.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.25f, 1.18f, 1.04f, 1f);
            colors.pressedColor = new Color(0.86f, 0.80f, 0.70f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(0.75f, 0.75f, 0.78f, 0.85f);
            _readyButton.colors = colors;
            _readyButton.onClick.AddListener(() => ConfirmReady());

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

            _readyHint = Label("Ready Hint", card, "Preparing the road ahead...", 19, new Vector2(1f, 0f), new Vector2(-72f, 18f), TextAnchor.LowerRight);
            _readyHint.color = MutedText;
            _readyHint.rectTransform.sizeDelta = new Vector2(640f, 30f);

            // Optional secondary CHAPTER STORY button when this stage has an illustrated comic page.
            if (StoryPanelOverlay.HasChapter(_scene))
            {
                var storyGo = new GameObject("Story Button", typeof(RectTransform), typeof(Image), typeof(Button));
                storyGo.transform.SetParent(card, false);
                Image sbg = storyGo.GetComponent<Image>();
                sbg.color = ReadyBgWaiting;
                var srect = (RectTransform)storyGo.transform;
                srect.anchorMin = srect.anchorMax = srect.pivot = new Vector2(1f, 0f);
                srect.anchoredPosition = new Vector2(-384f, 52f);
                srect.sizeDelta = new Vector2(216f, 68f);

                AddBorder(storyGo.transform, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1.5f), GoldBorderMuted);
                AddBorder(storyGo.transform, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 1.5f), GoldBorderMuted);
                AddBorder(storyGo.transform, "Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(1.5f, 0f), GoldBorderMuted);
                AddBorder(storyGo.transform, "Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(1.5f, 0f), GoldBorderMuted);

                _storyButton = storyGo.GetComponent<Button>();
                _storyButton.interactable = false;
                _storyButton.colors = colors;
                _storyButton.onClick.AddListener(() => StoryPanelOverlay.ShowForStage(_scene));

                Text slabel = Child<Text>("Label", storyGo.transform);
                slabel.font = font;
                slabel.text = "CHAPTER PAGE";
                slabel.fontSize = 20;
                slabel.fontStyle = FontStyle.Bold;
                slabel.alignment = TextAnchor.MiddleCenter;
                slabel.color = IvoryText;
                slabel.raycastTarget = false;
                Outline sedge = slabel.gameObject.AddComponent<Outline>();
                sedge.effectColor = OutlineInk;
                sedge.effectDistance = new Vector2(1.5f, -1.5f);
                Stretch(slabel);
            }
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
    }
}
