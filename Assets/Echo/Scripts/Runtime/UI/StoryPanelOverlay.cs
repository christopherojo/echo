using System;
using System.Collections.Generic;
using Echo.Menus;
using Echo.Session;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// Self-contained runtime graphic-novel / comic story panel overlay. Displays sequential inked comic pages from
    /// <c>Resources/StoryPanels/</c> with warm-gold hairline framing, subtle Ken Burns drift, evocative narrative
    /// captions, interactive Next/Ready and Skip buttons (mouse + keyboard + gamepad), clean <see cref="GamePause"/>
    /// handling, and once-per-stage tracking.
    /// </summary>
    public sealed class StoryPanelOverlay : MonoBehaviour
    {
        public sealed class ChapterSpec
        {
            public readonly string StageScene;
            public readonly string ResourcePrefix;
            public readonly string ChapterTitle;
            public readonly string[] Captions;

            public ChapterSpec(string stageScene, string resourcePrefix, string chapterTitle, string[] captions)
            {
                StageScene = stageScene;
                ResourcePrefix = resourcePrefix;
                ChapterTitle = chapterTitle;
                Captions = captions;
            }
        }

        static readonly ChapterSpec[] Chapters =
        {
            new ChapterSpec(
                SceneNames.Awakening,
                "StoryPanels/01_awakening_prologue",
                "PROLOGUE · THE SHATTERED CROWN",
                new[]
                {
                    "Six echoes once bound the realm in light — until the crown was broken and its radiance scattered across the kingdoms.",
                    "From the fallen court, six fragments tore loose across the sky, leaving silent stone and lingering memory behind.",
                    "Beside an old hill mill, a faint echo stirs awake — the first spark on the long road back to the crown."
                }),
            new ChapterSpec(
                SceneNames.WarFront,
                "StoryPanels/02_warfront_march",
                "CHAPTER I · THE FIRST WAR FRONT",
                new[]
                {
                    "With the mill's shard reclaimed, the road opens onto old lines where two armies still repeat their final charge.",
                    "Beyond the Silent Road waits Saltcoast Market — and the Guard-lord who holds the sea gate against every trespasser.",
                    "Cross the clashing ranks, earn passage at the harbor court, and carry the second light toward the tide."
                }),
            new ChapterSpec(
                SceneNames.SaltPans,
                "StoryPanels/03_saltpans_mirror",
                "CHAPTER II · THE SALT PANS",
                new[]
                {
                    "Pale limestone dykes and flooded basins stretch across the coast — a sunken saltworks sealed behind the tide gate.",
                    "Old ropeways and harbor bells still bind the pools together, waiting for steady hands to wake the mirror beam.",
                    "Turn the tide, unseal the arch, and set out by skiff for the snow-swept mountain road."
                }),
            new ChapterSpec(
                SceneNames.Highmarch,
                "StoryPanels/04_highmarch_ascent",
                "CHAPTER III · HIGHMARCH ROAD",
                new[]
                {
                    "Above the blue cove, timber switchbacks climb through wind-carved arches and frozen cable lines.",
                    "Highmarch's wardens still hold the upper ramparts, keeping the mountain pass sealed against the blizzard beyond.",
                    "Ride the alpine lift, brave the ridge, and force the way onward into the buried heights."
                }),
            new ChapterSpec(
                SceneNames.BuriedPass,
                "StoryPanels/05_buriedpass_ridge",
                "CHAPTER IV · THE BURIED PASS",
                new[]
                {
                    "Behind Highmarch's keep, a snow-drifted stone viaduct spans a quiet chasm of wrecked wagons and frozen bells.",
                    "At the heart of the ridge waits the Clockhorn Ram — keeper of the mountain vault and the shard locked within.",
                    "Weather the storm, break the Ram's charge, and descend toward the glowing chimneys below."
                }),
            new ChapterSpec(
                SceneNames.Ashforge,
                "StoryPanels/06_ashforge_kilns",
                "CHAPTER V · ASHFORGE",
                new[]
                {
                    "Terracotta ramparts and iron foundries rise through amber haze where the old customs terrace once stood.",
                    "Cold crucibles and silent gears line the ascent toward the great furnace court.",
                    "Wake the forge works, face the Kiln Pangolin, and step through the smoldering arch into the dusk marsh."
                }),
            new ChapterSpec(
                SceneNames.Fenlight,
                "StoryPanels/07_fenlight_dusk",
                "CHAPTER VI · FENLIGHT",
                new[]
                {
                    "Paper lanterns drift over dark indigo lagoons where weathered boardwalks float above mirror-still water.",
                    "Each quarter's light holds back the marsh gloom, guiding travellers toward the Lantern Heron's court.",
                    "Keep the lamps burning, outlast the Heron's strike, and cross the arch into the sunlit woods."
                }),
            new ChapterSpec(
                SceneNames.Greenwood,
                "StoryPanels/08_greenwood_belfry",
                "CHAPTER VII · GREENWOOD",
                new[]
                {
                    "Beyond the dusk water, mossy cedar roads climb past waterfalls and turning timber wheels.",
                    "Deep within the Root Hall, old belfry chimes echo through the canopy where the woodland shard sleeps.",
                    "Follow the forest ridge to the heart of the grove and reclaim what the roots have kept."
                }),
        };

        static readonly Color32 PaperBackdropColor = new Color32(0x10, 0x0D, 0x1A, 0xFA);
        static readonly Color32 FrameInkColor = new Color32(0x05, 0x08, 0x11, 0xFF);
        static readonly Color32 BarInkColor = new Color32(0x06, 0x0E, 0x1D, 0xEA);
        static readonly Color32 GoldHairlineColor = new Color32(0xDE, 0xB7, 0x78, 0xF0);
        static readonly Color32 CrestColor = new Color32(0xFF, 0xEC, 0xA2, 0xF0);
        static readonly Color32 IvoryTextColor = new Color32(0xFF, 0xF3, 0xD8, 0xFF);
        static readonly Color32 MutedTextColor = new Color32(0xC8, 0xC0, 0xB4, 0xE0);
        static readonly Color32 OutlineColor = new Color32(0x03, 0x06, 0x0E, 0xEB);
        static readonly Color32 PrimaryButtonBg = new Color32(0x0E, 0x1E, 0x33, 0xF5);
        static readonly Color32 SecondaryButtonBg = new Color32(0x09, 0x13, 0x22, 0xE6);

        const float CrossfadeDuration = 0.36f;
        const float InputGracePeriod = 0.14f;

        static StoryPanelOverlay _current;
        static readonly HashSet<string> _shownStages = new HashSet<string>(StringComparer.Ordinal);
        static string _previousScene = "";

        /// <summary>When true, automatic story panel triggers are skipped (explicit <see cref="ShowForStage"/> still works).</summary>
        public static bool SuppressAutoTrigger { get; set; }

        /// <summary>Allows automatic story panel triggers during headless/batchmode test runs when explicitly testing auto-trigger.</summary>
        public static bool AllowAutoTriggerInBatchMode { get; set; }

        /// <summary>True when automatic chapter story panels should appear on new stage entry.</summary>
        public static bool ShouldAutoTrigger => !SuppressAutoTrigger && (!Application.isBatchMode || AllowAutoTriggerInBatchMode);

        /// <summary>True while a comic story panel overlay is currently visible.</summary>
        public static bool IsShowing => _current != null;

        /// <summary>Currently active overlay instance, if any.</summary>
        public static StoryPanelOverlay Current => _current;

        public static IReadOnlyList<ChapterSpec> AllChapters => Chapters;

        ChapterSpec _spec;
        Texture2D[] _plates;
        Action _onClosed;
        bool _pausedByUs;
        int _beatIndex;
        float _beatElapsed;
        float _openElapsed;
        bool _closing;

        CanvasGroup _rootGroup;
        RawImage _prevImage;
        RawImage _currImage;
        Text _captionText;
        Text _progressText;
        Button _nextButton;
        Text _nextButtonLabel;
        Button _skipButton;

        public string StageName => _spec != null ? _spec.StageScene : "";
        public string ChapterTitle => _spec != null ? _spec.ChapterTitle : "";
        public int BeatIndex => _beatIndex;
        public int BeatCount => _plates != null ? _plates.Length : 0;
        public string CurrentCaption => _spec != null && _beatIndex >= 0 && _beatIndex < _spec.Captions.Length ? _spec.Captions[_beatIndex] : "";
        public Button NextButton => _nextButton;
        public Button SkipButton => _skipButton;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _current = null;
            _shownStages.Clear();
            _previousScene = "";
            SuppressAutoTrigger = false;
            AllowAutoTriggerInBatchMode = false;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single)
            {
                return;
            }

            string prev = _previousScene;
            _previousScene = scene.name;

            if (scene.name == SceneNames.MainMenu)
            {
                _shownStages.Clear();
                return;
            }

            // Entering Awakening from MainMenu starts a new journey: show the Awakening prologue comic once.
            if (scene.name == SceneNames.Awakening && prev == SceneNames.MainMenu)
            {
                TryAutoShowForStage(SceneNames.Awakening);
            }
        }

        public static ChapterSpec FindChapter(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                return null;
            }

            for (int i = 0; i < Chapters.Length; i++)
            {
                if (string.Equals(Chapters[i].StageScene, sceneName, StringComparison.Ordinal))
                {
                    return Chapters[i];
                }
            }

            return null;
        }

        public static bool HasChapter(string sceneName) => FindChapter(sceneName) != null;

        public static bool HasShown(string sceneName) => !string.IsNullOrEmpty(sceneName) && _shownStages.Contains(sceneName);

        public static void ResetShownHistory() => _shownStages.Clear();

        /// <summary>
        /// Shows the comic story panel for <paramref name="sceneName"/> only if auto-trigger is enabled and this
        /// stage's chapter has not been shown yet during this journey.
        /// </summary>
        public static bool TryAutoShowForStage(string sceneName, Action onClosed = null)
        {
            if (!ShouldAutoTrigger || HasShown(sceneName) || !HasChapter(sceneName))
            {
                return false;
            }

            return ShowForStage(sceneName, onClosed, recordShown: true) != null;
        }

        /// <summary>Explicitly opens the comic story panel overlay for <paramref name="sceneName"/>.</summary>
        public static StoryPanelOverlay ShowForStage(string sceneName, Action onClosed = null, bool recordShown = true)
        {
            if (_current != null)
            {
                return _current;
            }

            ChapterSpec spec = FindChapter(sceneName);
            if (spec == null)
            {
                return null;
            }

            Texture2D[] plates = LoadPlates(spec);
            if (plates.Length == 0)
            {
                Debug.LogWarning($"[Echo] StoryPanelOverlay: No story plates found under Resources/{spec.ResourcePrefix}_*.");
                return null;
            }

            if (recordShown)
            {
                _shownStages.Add(sceneName);
            }

            var root = new GameObject($"Story Panel ({sceneName})");
            DontDestroyOnLoad(root);
            var overlay = root.AddComponent<StoryPanelOverlay>();
            overlay.Initialize(spec, plates, onClosed);
            _current = overlay;
            return overlay;
        }

        public static Texture2D[] LoadPlates(ChapterSpec spec)
        {
            if (spec == null)
            {
                return Array.Empty<Texture2D>();
            }

            var loaded = new List<Texture2D>(3);
            for (int i = 1; i <= 3; i++)
            {
                Texture2D tex = Resources.Load<Texture2D>($"{spec.ResourcePrefix}_{i:00}");
                if (tex != null)
                {
                    loaded.Add(tex);
                }
            }

            return loaded.ToArray();
        }

        void Initialize(ChapterSpec spec, Texture2D[] plates, Action onClosed)
        {
            _spec = spec;
            _plates = plates;
            _onClosed = onClosed;
            _beatIndex = 0;
            _beatElapsed = 0f;
            _openElapsed = 0f;

            if (!GamePause.IsPaused)
            {
                GamePause.Pause();
                _pausedByUs = true;
            }

            MenuUi.EnsureEventSystem();
            BuildUi();
            ApplyBeat(0, immediate: true);
        }

        void OnDestroy()
        {
            if (_pausedByUs)
            {
                _pausedByUs = false;
                GamePause.Resume();
            }

            if (_current == this)
            {
                _current = null;
            }
        }

        void Update()
        {
            if (_closing)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            _openElapsed += dt;
            _beatElapsed += dt;

            if (_rootGroup != null)
            {
                _rootGroup.alpha = Mathf.Clamp01(_openElapsed / 0.22f);
            }

            // Smooth crossfade & subtle Ken Burns drift on the active comic plate.
            if (_currImage != null)
            {
                float fade = Mathf.Clamp01(_beatElapsed / CrossfadeDuration);
                _currImage.color = new Color(1f, 1f, 1f, fade);

                float driftT = Mathf.Clamp01(_beatElapsed / 8f);
                float scale = Mathf.Lerp(1.00f, 1.032f, driftT);
                float panX = Mathf.Lerp(-8f, 8f, driftT) * (_beatIndex % 2 == 0 ? 1f : -1f);
                float panY = Mathf.Lerp(-4f, 4f, driftT);
                var rt = (RectTransform)_currImage.transform;
                rt.localScale = new Vector3(scale, scale, 1f);
                rt.anchoredPosition = new Vector2(panX, panY);
            }

            if (_openElapsed < InputGracePeriod)
            {
                return;
            }

            if (FreshSkipPress())
            {
                Dismiss();
                return;
            }

            if (FreshAdvancePress())
            {
                Advance();
            }
        }

        /// <summary>Advances to the next comic panel beat, or closes the overlay cleanly on the final panel.</summary>
        public void Advance()
        {
            if (_closing)
            {
                return;
            }

            MenuUi.PlayConfirmSfx();
            if (_beatIndex + 1 < BeatCount)
            {
                ApplyBeat(_beatIndex + 1, immediate: false);
            }
            else
            {
                CloseNow();
            }
        }

        /// <summary>Immediately skips and dismisses the story panel overlay, restoring gameplay cleanly.</summary>
        public void Dismiss()
        {
            if (_closing)
            {
                return;
            }

            MenuUi.PlayBackSfx();
            CloseNow();
        }

        void CloseNow()
        {
            _closing = true;
            if (_pausedByUs)
            {
                _pausedByUs = false;
                GamePause.Resume();
            }

            Action callback = _onClosed;
            _onClosed = null;
            if (_current == this)
            {
                _current = null;
            }

            Destroy(gameObject);
            callback?.Invoke();
        }

        void ApplyBeat(int index, bool immediate)
        {
            _beatIndex = Mathf.Clamp(index, 0, Mathf.Max(0, BeatCount - 1));
            _beatElapsed = immediate ? CrossfadeDuration : 0f;

            if (_prevImage != null && _currImage != null)
            {
                if (!immediate && _currImage.texture != null)
                {
                    _prevImage.texture = _currImage.texture;
                    _prevImage.color = Color.white;
                    _prevImage.enabled = true;
                }
                else
                {
                    _prevImage.enabled = false;
                }

                _currImage.texture = _plates[_beatIndex];
                _currImage.color = immediate ? Color.white : new Color(1f, 1f, 1f, 0f);
                var rt = (RectTransform)_currImage.transform;
                rt.localScale = Vector3.one;
                rt.anchoredPosition = Vector2.zero;
            }

            if (_captionText != null)
            {
                _captionText.text = CurrentCaption;
            }

            if (_progressText != null)
            {
                var chars = new char[BeatCount * 2 - 1];
                for (int i = 0; i < BeatCount; i++)
                {
                    chars[i * 2] = i <= _beatIndex ? '◆' : '◇';
                    if (i * 2 + 1 < chars.Length)
                    {
                        chars[i * 2 + 1] = ' ';
                    }
                }

                _progressText.text = new string(chars);
            }

            if (_nextButtonLabel != null)
            {
                _nextButtonLabel.text = _beatIndex + 1 < BeatCount ? "NEXT  →" : "READY  →";
            }
        }

        void BuildUi()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 140;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            gameObject.AddComponent<GraphicRaycaster>();

            _rootGroup = gameObject.AddComponent<CanvasGroup>();
            _rootGroup.alpha = 0f;
            _rootGroup.blocksRaycasts = true;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Full-screen comic ink backdrop.
            Image backdrop = CreateImage("Backdrop", transform, PaperBackdropColor);
            Stretch(backdrop.rectTransform);

            // Top editorial chapter header bar.
            Image headerBar = CreateImage("Header Bar", transform, BarInkColor);
            RectTransform headerRect = headerBar.rectTransform;
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.anchoredPosition = Vector2.zero;
            headerRect.sizeDelta = new Vector2(0f, 70f);
            AddRule(headerBar.transform, "Header Gold Rule", GoldHairlineColor, new Vector2(0.04f, 0f), new Vector2(0.96f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 2f));

            Text chapterLabel = CreateText("Chapter Title", headerBar.transform, font, $"◆  {_spec.ChapterTitle}  ◆", 24, FontStyle.Bold, GoldHairlineColor, TextAnchor.MiddleCenter);
            Stretch(chapterLabel.rectTransform);

            // Graphic-novel framed comic stage in center (16:9 folio framed with ink gutter + warm-gold hairline).
            Image outerFrame = CreateImage("Comic Folio Frame", transform, FrameInkColor);
            RectTransform frameRect = outerFrame.rectTransform;
            frameRect.anchorMin = frameRect.anchorMax = frameRect.pivot = new Vector2(0.5f, 0.54f);
            frameRect.anchoredPosition = Vector2.zero;
            frameRect.sizeDelta = new Vector2(1420f, 804f);

            AddRule(outerFrame.transform, "Gold Top", GoldHairlineColor, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 2f));
            AddRule(outerFrame.transform, "Gold Bottom", GoldHairlineColor, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 2f));
            AddRule(outerFrame.transform, "Gold Left", GoldHairlineColor, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(2f, 0f));
            AddRule(outerFrame.transform, "Gold Right", GoldHairlineColor, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(2f, 0f));
            AddCrest(outerFrame.transform, "Crest TL", new Vector2(0f, 1f), new Vector2(10f, -10f));
            AddCrest(outerFrame.transform, "Crest TR", new Vector2(1f, 1f), new Vector2(-10f, -10f));
            AddCrest(outerFrame.transform, "Crest BL", new Vector2(0f, 0f), new Vector2(10f, 10f));
            AddCrest(outerFrame.transform, "Crest BR", new Vector2(1f, 0f), new Vector2(-10f, 10f));

            var maskGo = new GameObject("Panel Mask", typeof(RectTransform), typeof(RectMask2D));
            maskGo.transform.SetParent(outerFrame.transform, false);
            var maskRect = (RectTransform)maskGo.transform;
            maskRect.anchorMin = Vector2.zero;
            maskRect.anchorMax = Vector2.one;
            maskRect.offsetMin = new Vector2(10f, 10f);
            maskRect.offsetMax = new Vector2(-10f, -10f);

            _prevImage = CreateRawImage("Previous Plate", maskGo.transform);
            Stretch(_prevImage.rectTransform);
            _prevImage.enabled = false;

            _currImage = CreateRawImage("Current Plate", maskGo.transform);
            Stretch(_currImage.rectTransform);

            // Bottom narrative caption strip + Next/Ready & Skip buttons.
            Image footerBar = CreateImage("Footer Bar", transform, BarInkColor);
            RectTransform footerRect = footerBar.rectTransform;
            footerRect.anchorMin = new Vector2(0f, 0f);
            footerRect.anchorMax = new Vector2(1f, 0f);
            footerRect.pivot = new Vector2(0.5f, 0f);
            footerRect.anchoredPosition = Vector2.zero;
            footerRect.sizeDelta = new Vector2(0f, 134f);
            AddRule(footerBar.transform, "Footer Gold Rule", GoldHairlineColor, new Vector2(0.04f, 1f), new Vector2(0.96f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 2f));

            _captionText = CreateText("Narrative Caption", footerBar.transform, font, "", 24, FontStyle.Normal, IvoryTextColor, TextAnchor.MiddleLeft);
            _captionText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _captionText.verticalOverflow = VerticalWrapMode.Truncate;
            RectTransform capRect = _captionText.rectTransform;
            capRect.anchorMin = new Vector2(0f, 0f);
            capRect.anchorMax = new Vector2(1f, 1f);
            capRect.offsetMin = new Vector2(72f, 34f);
            capRect.offsetMax = new Vector2(-530f, -14f);

            _progressText = CreateText("Beat Progress", footerBar.transform, font, "◆ ◇ ◇", 18, FontStyle.Bold, GoldHairlineColor, TextAnchor.LowerLeft);
            RectTransform progRect = _progressText.rectTransform;
            progRect.anchorMin = new Vector2(0f, 0f);
            progRect.anchorMax = new Vector2(0f, 0f);
            progRect.pivot = new Vector2(0f, 0f);
            progRect.anchoredPosition = new Vector2(72f, 12f);
            progRect.sizeDelta = new Vector2(220f, 26f);

            Text controlsHint = CreateText("Controls Hint", footerBar.transform, font, "Space / Enter / A: Next   ·   Esc / B: Skip", 17, FontStyle.Normal, MutedTextColor, TextAnchor.LowerLeft);
            RectTransform hintRect = controlsHint.rectTransform;
            hintRect.anchorMin = new Vector2(0f, 0f);
            hintRect.anchorMax = new Vector2(0f, 0f);
            hintRect.pivot = new Vector2(0f, 0f);
            hintRect.anchoredPosition = new Vector2(180f, 12f);
            hintRect.sizeDelta = new Vector2(460f, 26f);

            (_skipButton, _) = CreateActionButton(footerBar.transform, font, "Skip Button", "SKIP", SecondaryButtonBg, new Color32(0xBF, 0xA8, 0x82, 0x88), MutedTextColor, new Vector2(-334f, 36f), new Vector2(150f, 60f), Dismiss);
            (_nextButton, _nextButtonLabel) = CreateActionButton(footerBar.transform, font, "Next Button", "NEXT  →", PrimaryButtonBg, GoldHairlineColor, IvoryTextColor, new Vector2(-72f, 36f), new Vector2(244f, 60f), Advance);
        }

        static (Button, Text) CreateActionButton(Transform parent, Font font, string name, string labelText, Color bgColor,
            Color borderColor, Color textColor, Vector2 rightOffset, Vector2 size, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Image bg = go.GetComponent<Image>();
            bg.color = bgColor;

            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = rightOffset;
            rect.sizeDelta = size;

            AddRule(go.transform, "Top", borderColor, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 2f));
            AddRule(go.transform, "Bottom", borderColor, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 2f));
            AddRule(go.transform, "Left", borderColor, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(2f, 0f));
            AddRule(go.transform, "Right", borderColor, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(2f, 0f));

            Button button = go.GetComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.25f, 1.18f, 1.05f, 1f);
            colors.pressedColor = new Color(0.88f, 0.82f, 0.72f, 1f);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;
            button.onClick.AddListener(() => onClick?.Invoke());

            Text label = CreateText("Label", go.transform, font, labelText, 24, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            Stretch(label.rectTransform);
            return (button, label);
        }

        static bool FreshAdvancePress()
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

        static bool FreshSkipPress()
        {
            foreach (InputDevice device in InputSystem.devices)
            {
                if (device is Keyboard keyboard && keyboard.escapeKey.wasPressedThisFrame)
                {
                    return true;
                }

                if (device is Gamepad pad && pad.buttonEast.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        static Image CreateImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static RawImage CreateRawImage(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            RawImage img = go.GetComponent<RawImage>();
            img.raycastTarget = false;
            return img;
        }

        static Text CreateText(string name, Transform parent, Font font, string text, int size, FontStyle style, Color color, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text label = go.GetComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.alignment = align;
            label.raycastTarget = false;
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = OutlineColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return label;
        }

        static void AddRule(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 position, Vector2 sizeDelta)
        {
            Image img = CreateImage(name, parent, color);
            RectTransform rect = img.rectTransform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = sizeDelta;
        }

        static void AddCrest(Transform parent, string name, Vector2 anchor, Vector2 offset)
        {
            Image img = CreateImage(name, parent, CrestColor);
            RectTransform rect = img.rectTransform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = offset;
            rect.sizeDelta = new Vector2(7f, 7f);
            rect.localEulerAngles = new Vector3(0f, 0f, 45f);
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
