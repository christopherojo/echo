using System;
using System.Collections.Generic;
using Echo.Menus;
using Echo.Session;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// Self-contained runtime graphic-novel / comic story panel overlay covering all 10 campaign chapters
    /// (<c>01 Awakening</c> through <c>10 Old Capital</c>) with Hyper Light Drifter-inspired memory vision context,
    /// rock-steady locked folio framing (zero whole-page zoom/pan shift on Next), smooth in-place panel reveal,
    /// accurate progressive Crown Shard counter (<c>0 of 8</c> through <c>8 of 8</c>), and full zero-mouse
    /// keyboard + gamepad navigation (<c>A/D</c> between <c>SKIP</c> and <c>NEXT</c>; <c>J/Enter/Space/A/X</c> confirms).
    /// </summary>
    public sealed class StoryPanelOverlay : MonoBehaviour
    {
        public sealed class ChapterSpec
        {
            public readonly string StageScene;
            public readonly string ResourcePrefix;
            public readonly string ChapterTitle;
            public readonly string[] Captions;
            public readonly int ShardsHeldOnEntry;
            public readonly int ShardsTargetAfterStage;
            public readonly string MemoryStatusLabel;
            public readonly string PostBossMemoryFlash;
            public readonly string[] VisionBeatHeadings;

            public ChapterSpec(
                string stageScene,
                string resourcePrefix,
                string chapterTitle,
                string[] captions,
                int shardsHeldOnEntry,
                int shardsTargetAfterStage,
                string memoryStatusLabel,
                string postBossMemoryFlash,
                string[] visionBeatHeadings = null)
            {
                StageScene = stageScene;
                ResourcePrefix = resourcePrefix;
                ChapterTitle = chapterTitle;
                Captions = captions;
                ShardsHeldOnEntry = shardsHeldOnEntry;
                ShardsTargetAfterStage = shardsTargetAfterStage;
                MemoryStatusLabel = memoryStatusLabel;
                PostBossMemoryFlash = postBossMemoryFlash;
                VisionBeatHeadings = visionBeatHeadings ?? new[] { "MEMORY I", "MEMORY II", "MEMORY III" };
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
                    "Before the silence, a golden crown bound eight realms in shared memory — until the night the palace fractured into pale violet glass.",
                    "Eight radiant shards tore across the sky from the monarch's outstretched hand, and a nameless guard fell through the white void with every memory erased.",
                    "Two echoes still cross blades beside a broken mill; beneath the roots a lantern wakes you — 0 of 8 shards held, only a fractured sword and a vow to remember."
                },
                shardsHeldOnEntry: 0,
                shardsTargetAfterStage: 1,
                memoryStatusLabel: "CROWN MEMORY · 0 OF 8 SHARDS",
                postBossMemoryFlash: "Memory stirs: you once wore the Crown's oath beside the silent mill.",
                visionBeatHeadings: new[] { "THE GOLDEN REIGN", "THE SHATTERING", "AWAKENING" }),
            new ChapterSpec(
                SceneNames.WarFront,
                "StoryPanels/02_warfront_march",
                "CHAPTER I · THE FIRST WAR FRONT",
                new[]
                {
                    "With the Mill Hare's shard in hand (1 of 8), a first memory burns back: you were sworn to the Crown's inner guard the day the peace broke.",
                    "Across the meadow front, two phantom armies still replay the charge that tore the border open — a battle you remember fighting to stop.",
                    "Ahead in Saltcoast waits the Guard-lord, your former captain, who still believes your masked blade struck down the monarch — face her to reclaim the second shard (2 of 8)."
                },
                shardsHeldOnEntry: 1,
                shardsTargetAfterStage: 2,
                memoryStatusLabel: "CROWN MEMORY · 1 OF 8 SHARDS",
                postBossMemoryFlash: "Memory returns: your former captain sealed the harbor to trap the true assassin."),
            new ChapterSpec(
                SceneNames.SaltPans,
                "StoryPanels/03_saltpans_mirror",
                "CHAPTER II · THE SALT PANS",
                new[]
                {
                    "Reclaiming the Guard-lord's shard (2 of 8) restores her final oath: she did not bar the harbor out of cruelty, but to keep the true assassin from fleeing by sea.",
                    "Two of eight shards now stir your memory — flashes of white cliffside towers and a secret accord signed above the flooded saltworks.",
                    "Beneath the tide basins glides the Mirror Ray, keeper of the coastal beacon whose mirror vault swallowed the third shard (3 of 8) the night the harbor fell."
                },
                shardsHeldOnEntry: 2,
                shardsTargetAfterStage: 3,
                memoryStatusLabel: "CROWN MEMORY · 2 OF 8 SHARDS",
                postBossMemoryFlash: "Memory clears: a masked shadow fled north across the salt mirrors toward the peaks."),
            new ChapterSpec(
                SceneNames.Highmarch,
                "StoryPanels/04_highmarch_ascent",
                "CHAPTER III · HIGHMARCH ROAD",
                new[]
                {
                    "With the Mirror Ray's shard reclaimed (3 of 8), the sea haze clears in your mind: the assassin escaped inland toward the northern peaks wearing a mask like yours.",
                    "Three of eight fragments now resonate together, restoring the ring of alpine bells and the pledge shared by the Wardens of Highmarch.",
                    "Highmarch's Commander still seals the upper ramparts to contain whatever climbed past the snowline — fight up the ridge to open the Buried Pass beyond."
                },
                shardsHeldOnEntry: 3,
                shardsTargetAfterStage: 3,
                memoryStatusLabel: "CROWN MEMORY · 3 OF 8 SHARDS",
                postBossMemoryFlash: "The mountain gate yields; frozen tracks lead straight into the Buried Pass."),
            new ChapterSpec(
                SceneNames.BuriedPass,
                "StoryPanels/05_buriedpass_ridge",
                "CHAPTER IV · THE BURIED PASS",
                new[]
                {
                    "Beyond Highmarch's gate, the freezing gale carries a stinging memory: royal carriages fleeing the capital, overturned in the snow before shelter could be reached.",
                    "Three of eight shards pulse against the storm, echoing the broken royal convoy buried along this viaduct — the night half the court vanished.",
                    "Through the blizzard charges the Clockhorn Ram, an ancient vault-warden driven mad by the fourth shard (4 of 8) lodged in its core; break its storm to learn who betrayed the convoy."
                },
                shardsHeldOnEntry: 3,
                shardsTargetAfterStage: 4,
                memoryStatusLabel: "CROWN MEMORY · 3 OF 8 SHARDS",
                postBossMemoryFlash: "Half the past returns: you were sent to warn the realms, never to betray the throne."),
            new ChapterSpec(
                SceneNames.Ashforge,
                "StoryPanels/06_ashforge_kilns",
                "CHAPTER V · ASHFORGE",
                new[]
                {
                    "Reclaiming the Clockhorn Ram's shard (4 of 8) brings half your past roaring back: you remember the royal smiths forging the Crown's eight relays in molten gold.",
                    "Four of eight memories now hold steady — you were never the traitor; you rode down from the peaks to warn the foundries before their fires died.",
                    "Below the amber haze, the Kiln Pangolin coils around the fifth shard (5 of 8) inside the cold furnace court — defeat it to recover the forge's witness to the shattering."
                },
                shardsHeldOnEntry: 4,
                shardsTargetAfterStage: 5,
                memoryStatusLabel: "CROWN MEMORY · 4 OF 8 SHARDS",
                postBossMemoryFlash: "Memory deepens: whoever broke the Crown knew the royal forges and lanterns by name."),
            new ChapterSpec(
                SceneNames.Fenlight,
                "StoryPanels/07_fenlight_dusk",
                "CHAPTER VI · FENLIGHT",
                new[]
                {
                    "With the Kiln Pangolin's shard claimed (5 of 8), a sharper truth surfaces: the Crown was not broken by a stranger's blade, but by someone who knew every lantern by name.",
                    "Five of eight fragments now glow as one, revealing two silhouettes mirrored in dark dusk water — you and a quiet keeper who once tended the marsh lamps.",
                    "Out in the indigo lagoons, the Lantern Heron guards the sixth shard (6 of 8) in pitch darkness — light the town's lamps to strip away its veil and learn whose hand dimmed the capital."
                },
                shardsHeldOnEntry: 5,
                shardsTargetAfterStage: 6,
                memoryStatusLabel: "CROWN MEMORY · 5 OF 8 SHARDS",
                postBossMemoryFlash: "Memory glows: two silhouettes reflected in dusk water — you and a quiet keeper."),
            new ChapterSpec(
                SceneNames.Greenwood,
                "StoryPanels/08_greenwood_belfry",
                "CHAPTER VII · GREENWOOD",
                new[]
                {
                    "The Lantern Heron's shard (6 of 8) unlocks a warm, aching memory: the cedar belfries of Greenwood, where all eight wardens once celebrated peace beneath the canopy.",
                    "Six of eight pieces now shine in your restored memory — nearly all your past has returned, save the name of the companion who vanished into the valley below.",
                    "Inside the Root Hall waits the Belfry Stag, bound by ancient chimes to guard the seventh shard (7 of 8) — lay the woodland guardian to rest and follow the roots toward the Lost Valley."
                },
                shardsHeldOnEntry: 6,
                shardsTargetAfterStage: 7,
                memoryStatusLabel: "CROWN MEMORY · 6 OF 8 SHARDS",
                postBossMemoryFlash: "Memory nears whole: eight wardens once sang beneath the cedar belfries in peace."),
            new ChapterSpec(
                SceneNames.LostValley,
                "StoryPanels/09_lostvalley_hounds",
                "CHAPTER VIII · THE LOST VALLEY",
                new[]
                {
                    "With the Belfry Stag's shard reclaimed (7 of 8), the veil almost completely lifts: this quiet valley housed the builders of the Old Capital, frozen mid-breath the night the Crown broke.",
                    "Seven of eight shards burn clear in your mind; only one missing fragment stands between you and the full truth of what happened on the palace steps.",
                    "Across the restored aqueduct prowl the Twin Valley Hounds, Dawn and Dusk, guarding the eighth and final Crown Piece (8 of 8) before the flooded road to the Old Capital."
                },
                shardsHeldOnEntry: 7,
                shardsTargetAfterStage: 8,
                memoryStatusLabel: "CROWN MEMORY · 7 OF 8 SHARDS",
                postBossMemoryFlash: "Every memory returns: the Lantern Keeper broke the Crown to freeze the realm in echo.",
                visionBeatHeadings: new[] { "SEVEN OF EIGHT RESTORED", "THE FROZEN VALLEY", "THE TWIN HOUNDS · 8 OF 8" }),
            new ChapterSpec(
                SceneNames.OldCapital,
                "StoryPanels/10_oldcapital_crown",
                "CHAPTER IX · THE OLD CAPITAL",
                new[]
                {
                    "With the Valley Hounds' shard claimed (8 of 8), every memory returns at last: you stood beside the throne as the Lantern Keeper shattered the Crown to trap the realm in an endless, painless echo.",
                    "All eight shards now resonate as one — no longer a nameless mask, you remember every warden, every fallen friend, and the promise to let the world move forward again.",
                    "Beyond the sunken lake waits the Lantern Keeper on the Crown's Isle; confront the keeper of the frozen past and reforge the Crown so tomorrow can finally begin."
                },
                shardsHeldOnEntry: 8,
                shardsTargetAfterStage: 8,
                memoryStatusLabel: "CROWN MEMORY · 8 OF 8 COMPLETE",
                postBossMemoryFlash: "The Crown stands whole once more — the endless echo breaks, and dawn reaches the capital.",
                visionBeatHeadings: new[] { "ALL EIGHT SHARDS RESTORED", "THE TRUTH OF THE THRONE", "THE LANTERN KEEPER" }),
        };

        static readonly Color32 PaperBackdropColor = new Color32(0x10, 0x0D, 0x1A, 0xFA);
        static readonly Color32 FrameInkColor = new Color32(0x05, 0x08, 0x11, 0xFF);
        static readonly Color32 BarInkColor = new Color32(0x06, 0x0E, 0x1D, 0xEA);
        static readonly Color32 GoldHairlineColor = new Color32(0xDE, 0xB7, 0x78, 0xF0);
        static readonly Color32 GoldFocusColor = new Color32(0xFF, 0xE6, 0x9E, 0xFF);
        static readonly Color32 MutedBorderColor = new Color32(0x88, 0x7A, 0x66, 0x92);
        static readonly Color32 CrestColor = new Color32(0xFF, 0xEC, 0xA2, 0xF0);
        static readonly Color32 VioletAccent = new Color32(0xB8, 0x74, 0xFF, 0xFF);
        static readonly Color32 IvoryTextColor = new Color32(0xFF, 0xF3, 0xD8, 0xFF);
        static readonly Color32 MutedTextColor = new Color32(0xC8, 0xC0, 0xB4, 0xE0);
        static readonly Color32 OutlineColor = new Color32(0x03, 0x06, 0x0E, 0xEB);
        static readonly Color32 PrimaryButtonBg = new Color32(0x0E, 0x1E, 0x33, 0xF5);
        static readonly Color32 FocusedButtonBg = new Color32(0x18, 0x30, 0x50, 0xFC);
        static readonly Color32 SecondaryButtonBg = new Color32(0x09, 0x13, 0x22, 0xE6);

        const float CrossfadeDuration = 0.42f;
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
        bool _proceduralVisionMode;
        Action _onClosed;
        bool _pausedByUs;
        int _beatIndex;
        float _beatElapsed;
        float _openElapsed;
        bool _closing;

        // Horizontal focus: 0 = SKIP, 1 = NEXT/READY (default).
        int _focusIndex = 1;
        int _stickNavLatch;

        CanvasGroup _rootGroup;
        RawImage _prevImage;
        RawImage _currImage;
        Image _revealShimmer;
        GameObject _greenwoodCrownPatch;
        readonly CanvasGroup[] _visionPanelGroups = new CanvasGroup[3];
        readonly RectTransform[] _visionPanelRects = new RectTransform[3];
        Text _captionText;
        Text _progressText;
        Button _nextButton;
        Image _nextButtonBg;
        Text _nextButtonLabel;
        readonly List<Image> _nextBorders = new List<Image>();
        Button _skipButton;
        Image _skipButtonBg;
        Text _skipButtonLabel;
        readonly List<Image> _skipBorders = new List<Image>();

        public string StageName => _spec != null ? _spec.StageScene : "";
        public string ChapterTitle => _spec != null ? _spec.ChapterTitle : "";
        public int BeatIndex => _beatIndex;
        public int BeatCount => _proceduralVisionMode
            ? (_spec != null ? _spec.Captions.Length : 0)
            : (_plates != null ? _plates.Length : 0);
        public string CurrentCaption => _spec != null && _beatIndex >= 0 && _beatIndex < _spec.Captions.Length ? _spec.Captions[_beatIndex] : "";
        public Button NextButton => _nextButton;
        public Button SkipButton => _skipButton;

        /// <summary>True when NEXT / READY holds keyboard/gamepad focus.</summary>
        public bool IsNextFocused => _focusIndex == 1;

        /// <summary>True when SKIP holds keyboard/gamepad focus.</summary>
        public bool IsSkipFocused => _focusIndex == 0;

        /// <summary>Current localScale of the active comic plate (always Vector3.one — never shifts/zooms the page).</summary>
        public Vector3 CurrentPlateScale => _currImage != null ? _currImage.rectTransform.localScale : Vector3.one;

        /// <summary>Current anchoredPosition of the active comic plate (always Vector2.zero — never shifts/pans the page).</summary>
        public Vector2 CurrentPlatePosition => _currImage != null ? _currImage.rectTransform.anchoredPosition : Vector2.zero;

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

            // Entering Awakening from MainMenu starts a new journey: show the HLD-inspired Awakening prologue vision once.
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

        /// <summary>Returns the HLD-style post-boss memory flash caption for <paramref name="sceneName"/>.</summary>
        public static string GetPostBossMemoryFlash(string sceneName)
        {
            ChapterSpec spec = FindChapter(sceneName);
            return spec != null ? spec.PostBossMemoryFlash : string.Empty;
        }

        /// <summary>Shows the Hyper Light Drifter-inspired multi-beat Awakening Opening Prologue Vision.</summary>
        public static StoryPanelOverlay ShowOpeningPrologue(Action onClosed = null)
        {
            return ShowForStage(SceneNames.Awakening, onClosed, recordShown: true);
        }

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
            bool useProceduralVision = plates.Length == 0;

            if (recordShown)
            {
                _shownStages.Add(sceneName);
            }

            var root = new GameObject($"Story Panel ({sceneName})");
            DontDestroyOnLoad(root);
            var overlay = root.AddComponent<StoryPanelOverlay>();
            overlay.Initialize(spec, plates, useProceduralVision, onClosed);
            _current = overlay;
            return overlay;
        }

        public static Texture2D[] LoadPlates(ChapterSpec spec)
        {
            if (spec == null || string.IsNullOrEmpty(spec.ResourcePrefix))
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

        void Initialize(ChapterSpec spec, Texture2D[] plates, bool proceduralVisionMode, Action onClosed)
        {
            _spec = spec;
            _plates = plates;
            _proceduralVisionMode = proceduralVisionMode;
            _onClosed = onClosed;
            _beatIndex = 0;
            _beatElapsed = 0f;
            _openElapsed = 0f;
            _focusIndex = 1;
            _stickNavLatch = 0;

            if (!GamePause.IsPaused)
            {
                GamePause.Pause();
                _pausedByUs = true;
            }

            MenuUi.EnsureEventSystem();
            BuildUi();
            ApplyBeat(0, immediate: true);
            UpdateFocusVisuals();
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

            AnimateCurrentBeatInPlace();
            UpdateFocusVisuals();

            if (_openElapsed < InputGracePeriod)
            {
                return;
            }

            if (FreshSkipPress())
            {
                Dismiss();
                return;
            }

            int navDir = ReadHorizontalNavDirection();
            if (navDir < 0 && _focusIndex != 0)
            {
                _focusIndex = 0;
                MenuUi.PlaySelectSfx();
                UpdateFocusVisuals();
            }
            else if (navDir > 0 && _focusIndex != 1)
            {
                _focusIndex = 1;
                MenuUi.PlaySelectSfx();
                UpdateFocusVisuals();
            }

            if (FreshConfirmPress())
            {
                if (_focusIndex == 0)
                {
                    Dismiss();
                }
                else
                {
                    Advance();
                }
            }
        }

        /// <summary>
        /// Keeps the comic folio frame rock-steady (scale = 1, position = 0) and cleanly animates ONLY the newly
        /// revealed panel crossfading / expanding in place.
        /// </summary>
        void AnimateCurrentBeatInPlace()
        {
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_beatElapsed / CrossfadeDuration));

            if (_proceduralVisionMode)
            {
                for (int i = 0; i < _visionPanelGroups.Length; i++)
                {
                    CanvasGroup group = _visionPanelGroups[i];
                    RectTransform rect = _visionPanelRects[i];
                    if (group == null || rect == null)
                    {
                        continue;
                    }

                    if (i < _beatIndex)
                    {
                        group.alpha = 1f;
                        rect.localScale = Vector3.one;
                    }
                    else if (i == _beatIndex)
                    {
                        group.alpha = t;
                        float s = Mathf.Lerp(0.94f, 1f, t);
                        rect.localScale = new Vector3(s, s, 1f);
                    }
                    else
                    {
                        group.alpha = 0f;
                        rect.localScale = new Vector3(0.94f, 0.94f, 1f);
                    }
                }

                return;
            }

            if (_currImage != null)
            {
                // Folio plate stays rock-steady at exact (1,1,1) scale and (0,0) offset — zero page-shifting zoom!
                _currImage.color = new Color(1f, 1f, 1f, t);
                _currImage.rectTransform.localScale = Vector3.one;
                _currImage.rectTransform.anchoredPosition = Vector2.zero;
            }

            if (_prevImage != null)
            {
                _prevImage.rectTransform.localScale = Vector3.one;
                _prevImage.rectTransform.anchoredPosition = Vector2.zero;
            }

            if (_revealShimmer != null)
            {
                float shimmerAlpha = Mathf.Sin(t * Mathf.PI) * 0.14f;
                _revealShimmer.color = new Color(1f, 0.92f, 0.72f, shimmerAlpha);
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

        /// <summary>Sets keyboard/gamepad button focus directly (<c>true</c> = SKIP, <c>false</c> = NEXT/READY).</summary>
        public void SetFocus(bool skipButton)
        {
            int target = skipButton ? 0 : 1;
            if (_focusIndex != target)
            {
                _focusIndex = target;
                MenuUi.PlaySelectSfx();
                UpdateFocusVisuals();
            }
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

            if (!_proceduralVisionMode && _prevImage != null && _currImage != null && _plates != null && _plates.Length > 0)
            {
                if (!immediate && _currImage.texture != null)
                {
                    _prevImage.texture = _currImage.texture;
                    _prevImage.color = Color.white;
                    _prevImage.enabled = true;
                    _prevImage.rectTransform.localScale = Vector3.one;
                    _prevImage.rectTransform.anchoredPosition = Vector2.zero;
                }
                else
                {
                    _prevImage.enabled = false;
                }

                _currImage.texture = _plates[_beatIndex];
                _currImage.color = immediate ? Color.white : new Color(1f, 1f, 1f, 0f);
                _currImage.rectTransform.localScale = Vector3.one;
                _currImage.rectTransform.anchoredPosition = Vector2.zero;
            }

            // On Greenwood's final comic plate, show the corrected 8-slot Crown Progress inset (6 of 8 -> 7 of 8).
            if (_greenwoodCrownPatch != null)
            {
                _greenwoodCrownPatch.SetActive(_beatIndex == BeatCount - 1);
            }

            if (_captionText != null)
            {
                _captionText.text = CurrentCaption;
            }

            if (_progressText != null && BeatCount > 0)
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

            AnimateCurrentBeatInPlace();
        }

        void UpdateFocusVisuals()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(_openElapsed * 4.8f);
            Color activeGold = Color.Lerp(GoldHairlineColor, GoldFocusColor, pulse);

            bool nextFocused = _focusIndex == 1;
            if (_nextButtonBg != null)
            {
                _nextButtonBg.color = nextFocused ? FocusedButtonBg : PrimaryButtonBg;
            }

            if (_nextButtonLabel != null)
            {
                _nextButtonLabel.color = nextFocused ? GoldFocusColor : IvoryTextColor;
            }

            SetBorderStyle(_nextBorders, nextFocused ? activeGold : MutedBorderColor, nextFocused ? 3.5f : 1.5f);

            bool skipFocused = _focusIndex == 0;
            if (_skipButtonBg != null)
            {
                _skipButtonBg.color = skipFocused ? FocusedButtonBg : SecondaryButtonBg;
            }

            if (_skipButtonLabel != null)
            {
                _skipButtonLabel.color = skipFocused ? GoldFocusColor : MutedTextColor;
            }

            SetBorderStyle(_skipBorders, skipFocused ? activeGold : MutedBorderColor, skipFocused ? 3.5f : 1.5f);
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

            // Authoritative progressive Crown Shard memory badge in header right.
            Text shardBadge = CreateText("Crown Memory Badge", headerBar.transform, font, $"♛  {_spec.MemoryStatusLabel}", 17, FontStyle.Bold, GoldFocusColor, TextAnchor.MiddleRight);
            RectTransform shardRect = shardBadge.rectTransform;
            shardRect.anchorMin = new Vector2(0.62f, 0f);
            shardRect.anchorMax = new Vector2(0.96f, 1f);
            shardRect.offsetMin = Vector2.zero;
            shardRect.offsetMax = Vector2.zero;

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

            if (_proceduralVisionMode)
            {
                BuildProceduralVisionFolio(maskGo.transform, font);
            }
            else
            {
                _prevImage = CreateRawImage("Previous Plate", maskGo.transform);
                Stretch(_prevImage.rectTransform);
                _prevImage.enabled = false;

                _currImage = CreateRawImage("Current Plate", maskGo.transform);
                Stretch(_currImage.rectTransform);

                _revealShimmer = CreateImage("Panel Reveal Shimmer", maskGo.transform, new Color(1f, 0.92f, 0.72f, 0f));
                Stretch(_revealShimmer.rectTransform);

                // Replace Greenwood's legacy 3/6 bottom-right crown inset with the accurate 8-slot Crown Progress inset (6/8 -> 7/8).
                if (string.Equals(_spec.StageScene, SceneNames.Greenwood, StringComparison.Ordinal))
                {
                    _greenwoodCrownPatch = BuildCorrectedCrownInset(maskGo.transform, font, _spec.ShardsHeldOnEntry, _spec.ShardsTargetAfterStage);
                    _greenwoodCrownPatch.SetActive(false);
                }
            }

            // Bottom narrative caption strip + Skip & Next/Ready buttons.
            Image footerBar = CreateImage("Footer Bar", transform, BarInkColor);
            RectTransform footerRect = footerBar.rectTransform;
            footerRect.anchorMin = new Vector2(0f, 0f);
            footerRect.anchorMax = new Vector2(1f, 0f);
            footerRect.pivot = new Vector2(0.5f, 0f);
            footerRect.anchoredPosition = Vector2.zero;
            footerRect.sizeDelta = new Vector2(0f, 140f);
            AddRule(footerBar.transform, "Footer Gold Rule", GoldHairlineColor, new Vector2(0.04f, 1f), new Vector2(0.96f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 2f));

            _captionText = CreateText("Narrative Caption", footerBar.transform, font, "", 22, FontStyle.Normal, IvoryTextColor, TextAnchor.MiddleLeft);
            _captionText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _captionText.verticalOverflow = VerticalWrapMode.Truncate;
            RectTransform capRect = _captionText.rectTransform;
            capRect.anchorMin = new Vector2(0f, 0f);
            capRect.anchorMax = new Vector2(1f, 1f);
            capRect.offsetMin = new Vector2(72f, 36f);
            capRect.offsetMax = new Vector2(-530f, -12f);

            _progressText = CreateText("Beat Progress", footerBar.transform, font, "◆ ◇ ◇", 18, FontStyle.Bold, GoldHairlineColor, TextAnchor.LowerLeft);
            RectTransform progRect = _progressText.rectTransform;
            progRect.anchorMin = new Vector2(0f, 0f);
            progRect.anchorMax = new Vector2(0f, 0f);
            progRect.pivot = new Vector2(0f, 0f);
            progRect.anchoredPosition = new Vector2(72f, 10f);
            progRect.sizeDelta = new Vector2(220f, 26f);

            Text controlsHint = CreateText("Controls Hint", footerBar.transform, font,
                "A/D or Stick: Select   ·   J / Enter / Space / A / X: Confirm   ·   Esc / B: Skip",
                16, FontStyle.Normal, MutedTextColor, TextAnchor.LowerLeft);
            RectTransform hintRect = controlsHint.rectTransform;
            hintRect.anchorMin = new Vector2(0f, 0f);
            hintRect.anchorMax = new Vector2(0f, 0f);
            hintRect.pivot = new Vector2(0f, 0f);
            hintRect.anchoredPosition = new Vector2(178f, 10f);
            hintRect.sizeDelta = new Vector2(760f, 26f);

            (_skipButton, _skipButtonBg, _skipButtonLabel) = CreateActionButton(
                footerBar.transform, font, "Skip Button", "SKIP", SecondaryButtonBg, MutedBorderColor, MutedTextColor,
                new Vector2(-334f, 38f), new Vector2(150f, 62f), _skipBorders, Dismiss, () => SetFocus(skipButton: true));

            (_nextButton, _nextButtonBg, _nextButtonLabel) = CreateActionButton(
                footerBar.transform, font, "Next Button", "NEXT  →", PrimaryButtonBg, GoldHairlineColor, IvoryTextColor,
                new Vector2(-72f, 38f), new Vector2(244f, 62f), _nextBorders, Advance, () => SetFocus(skipButton: false));
        }

        /// <summary>
        /// Builds an atmospheric 3-panel Hyper Light Drifter-inspired graphic-novel vision folio for chapters without
        /// pre-rendered PNG plates (Lost Valley & Old Capital), where each panel expands smoothly in its own locked frame.
        /// </summary>
        void BuildProceduralVisionFolio(Transform parent, Font font)
        {
            Image bg = CreateImage("Vision Folio Canvas", parent, new Color32(0x09, 0x0A, 0x16, 0xFF));
            Stretch(bg.rectTransform);

            // Three asymmetric graphic-novel panels inside the locked 1400x784 interior.
            var specs = new (Vector2 min, Vector2 max, Color32 tint)[]
            {
                (new Vector2(0.025f, 0.44f), new Vector2(0.56f, 0.96f), new Color32(0x14, 0x18, 0x2E, 0xFF)),
                (new Vector2(0.585f, 0.44f), new Vector2(0.975f, 0.96f), new Color32(0x1C, 0x13, 0x32, 0xFF)),
                (new Vector2(0.025f, 0.04f), new Vector2(0.975f, 0.405f), new Color32(0x17, 0x12, 0x24, 0xFF)),
            };

            for (int i = 0; i < 3; i++)
            {
                var panelGo = new GameObject($"Vision Panel {i + 1}", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                panelGo.transform.SetParent(parent, false);
                Image panelBg = panelGo.GetComponent<Image>();
                panelBg.color = specs[i].tint;
                panelBg.raycastTarget = false;

                var rt = (RectTransform)panelGo.transform;
                rt.anchorMin = specs[i].min;
                rt.anchorMax = specs[i].max;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                AddRule(panelGo.transform, "Top", GoldHairlineColor, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 2f));
                AddRule(panelGo.transform, "Bottom", GoldHairlineColor, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 2f));
                AddRule(panelGo.transform, "Left", GoldHairlineColor, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(2f, 0f));
                AddRule(panelGo.transform, "Right", GoldHairlineColor, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(2f, 0f));

                // Luminous violet/gold HLD-inspired horizon monolith motif inside each panel.
                Image glowBand = CreateImage("Echo Horizon", panelGo.transform, new Color(0.72f, 0.46f, 1f, 0.14f));
                RectTransform glowRt = glowBand.rectTransform;
                glowRt.anchorMin = new Vector2(0.06f, 0.16f);
                glowRt.anchorMax = new Vector2(0.94f, 0.52f);
                glowRt.offsetMin = glowRt.offsetMax = Vector2.zero;

                Image shardDiamond = CreateImage("Vision Emblem", panelGo.transform, i == 2 ? (Color)GoldFocusColor : (Color)VioletAccent);
                RectTransform dRt = shardDiamond.rectTransform;
                dRt.anchorMin = dRt.anchorMax = new Vector2(0.5f, 0.68f);
                dRt.pivot = new Vector2(0.5f, 0.5f);
                dRt.anchoredPosition = Vector2.zero;
                dRt.sizeDelta = new Vector2(24f, 24f);
                dRt.localEulerAngles = new Vector3(0f, 0f, 45f);

                string heading = i < _spec.VisionBeatHeadings.Length ? _spec.VisionBeatHeadings[i] : $"VISION {i + 1}";
                Text headText = CreateText("Heading", panelGo.transform, font, $"◆  {heading}  ◆", 22, FontStyle.Bold, GoldFocusColor, TextAnchor.MiddleCenter);
                RectTransform headRt = headText.rectTransform;
                headRt.anchorMin = new Vector2(0.06f, 0.44f);
                headRt.anchorMax = new Vector2(0.94f, 0.62f);
                headRt.offsetMin = headRt.offsetMax = Vector2.zero;

                string caption = i < _spec.Captions.Length ? _spec.Captions[i] : string.Empty;
                Text bodyText = CreateText("Vision Body", panelGo.transform, font, caption, 21, FontStyle.Italic, IvoryTextColor, TextAnchor.MiddleCenter);
                bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
                bodyText.verticalOverflow = VerticalWrapMode.Overflow;
                RectTransform bodyRt = bodyText.rectTransform;
                bodyRt.anchorMin = new Vector2(0.08f, 0.08f);
                bodyRt.anchorMax = new Vector2(0.92f, 0.44f);
                bodyRt.offsetMin = bodyRt.offsetMax = Vector2.zero;

                if (i == 2)
                {
                    BuildCrownBar(panelGo.transform, font, _spec.ShardsHeldOnEntry, _spec.ShardsTargetAfterStage);
                }

                _visionPanelGroups[i] = panelGo.GetComponent<CanvasGroup>();
                _visionPanelRects[i] = rt;
            }
        }

        static GameObject BuildCorrectedCrownInset(Transform parent, Font font, int heldCount, int targetCount)
        {
            var inset = new GameObject("Greenwood Corrected Crown Inset", typeof(RectTransform), typeof(Image));
            inset.transform.SetParent(parent, false);
            Image bg = inset.GetComponent<Image>();
            bg.color = new Color32(0x0D, 0x0B, 0x1E, 0xFA);
            bg.raycastTarget = false;

            var rt = (RectTransform)inset.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-36f, 34f);
            rt.sizeDelta = new Vector2(286f, 152f);

            AddRule(inset.transform, "Top", GoldHairlineColor, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 2f));
            AddRule(inset.transform, "Bottom", GoldHairlineColor, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 2f));
            AddRule(inset.transform, "Left", GoldHairlineColor, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(2f, 0f));
            AddRule(inset.transform, "Right", GoldHairlineColor, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(2f, 0f));

            // 8 miniature crown spires showing accurate 6 of 8 held -> 7 of 8 next.
            Image band = CreateImage("Mini Band", inset.transform, GoldHairlineColor);
            RectTransform bandRt = band.rectTransform;
            bandRt.anchorMin = bandRt.anchorMax = bandRt.pivot = new Vector2(0.5f, 0f);
            bandRt.anchoredPosition = new Vector2(0f, 44f);
            bandRt.sizeDelta = new Vector2(228f, 10f);

            for (int i = 0; i < CrownProgressOverlay.TotalCrownPieces; i++)
            {
                int slotNum = i + 1;
                bool lit = slotNum <= heldCount;
                bool nextTarget = slotNum == targetCount && slotNum > heldCount;
                float x = -98f + i * 28f;
                float h = 24f + (3.5f - Mathf.Abs(i - 3.5f)) * 7f;
                Color spireCol = lit ? (Color)GoldFocusColor
                    : nextTarget ? (Color)VioletAccent
                    : new Color(0.28f, 0.24f, 0.42f, 0.85f);

                Image spire = CreateImage($"Spire {slotNum}", inset.transform, spireCol);
                RectTransform sRt = spire.rectTransform;
                sRt.anchorMin = sRt.anchorMax = sRt.pivot = new Vector2(0.5f, 0f);
                sRt.anchoredPosition = new Vector2(x, 54f);
                sRt.sizeDelta = new Vector2(16f, h);
            }

            Text label = CreateText("Inset Label", inset.transform, font, $"{heldCount} OF 8 HELD  ·  SEEKING {targetCount} OF 8", 14, FontStyle.Bold, GoldFocusColor, TextAnchor.MiddleCenter);
            RectTransform lRt = label.rectTransform;
            lRt.anchorMin = new Vector2(0.04f, 0f);
            lRt.anchorMax = new Vector2(0.96f, 0f);
            lRt.pivot = new Vector2(0.5f, 0f);
            lRt.anchoredPosition = new Vector2(0f, 10f);
            lRt.sizeDelta = new Vector2(0f, 26f);

            return inset;
        }

        static void BuildCrownBar(Transform parent, Font font, int heldCount, int targetCount)
        {
            var bar = new GameObject("Vision Crown Bar", typeof(RectTransform));
            bar.transform.SetParent(parent, false);
            var rt = (RectTransform)bar.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -26f);
            rt.sizeDelta = new Vector2(360f, 32f);

            for (int i = 0; i < CrownProgressOverlay.TotalCrownPieces; i++)
            {
                int slot = i + 1;
                bool lit = slot <= heldCount;
                bool target = slot == targetCount && slot > heldCount;
                Image pip = CreateImage($"Shard {slot}", bar.transform,
                    lit ? (Color)GoldFocusColor : target ? (Color)VioletAccent : new Color(0.32f, 0.28f, 0.45f, 0.7f));
                RectTransform pRt = pip.rectTransform;
                pRt.anchorMin = pRt.anchorMax = pRt.pivot = new Vector2(0.5f, 0.5f);
                pRt.anchoredPosition = new Vector2(-112f + i * 32f, 0f);
                pRt.sizeDelta = new Vector2(14f, 14f);
                pRt.localEulerAngles = new Vector3(0f, 0f, 45f);
            }
        }

        static (Button, Image, Text) CreateActionButton(Transform parent, Font font, string name, string labelText, Color bgColor,
            Color borderColor, Color textColor, Vector2 rightOffset, Vector2 size, List<Image> borderList, Action onClick, Action onHover)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Image bg = go.GetComponent<Image>();
            bg.color = bgColor;

            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = rightOffset;
            rect.sizeDelta = size;

            borderList.Clear();
            borderList.Add(AddRuleReturn(go.transform, "Top", borderColor, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 2f)));
            borderList.Add(AddRuleReturn(go.transform, "Bottom", borderColor, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 2f)));
            borderList.Add(AddRuleReturn(go.transform, "Left", borderColor, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(2f, 0f)));
            borderList.Add(AddRuleReturn(go.transform, "Right", borderColor, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(2f, 0f)));

            Button button = go.GetComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.12f, 1.02f, 1f);
            colors.pressedColor = new Color(0.88f, 0.82f, 0.72f, 1f);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;
            button.onClick.AddListener(() => onClick?.Invoke());
            go.AddComponent<HoverRelay>().Init(onHover);

            Text label = CreateText("Label", go.transform, font, labelText, 24, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            Stretch(label.rectTransform);
            return (button, bg, label);
        }

        int ReadHorizontalNavDirection()
        {
            bool leftPressed = false;
            bool rightPressed = false;
            float maxStickX = 0f;

            for (int i = 0; i < InputSystem.devices.Count; i++)
            {
                InputDevice device = InputSystem.devices[i];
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
                if (_stickNavLatch != -1)
                {
                    _stickNavLatch = -1;
                    leftPressed = true;
                }
            }
            else if (maxStickX > 0.55f)
            {
                if (_stickNavLatch != 1)
                {
                    _stickNavLatch = 1;
                    rightPressed = true;
                }
            }
            else if (Mathf.Abs(maxStickX) < 0.35f)
            {
                _stickNavLatch = 0;
            }

            if (leftPressed && !rightPressed) return -1;
            if (rightPressed && !leftPressed) return 1;
            return 0;
        }

        static bool FreshConfirmPress()
        {
            for (int i = 0; i < InputSystem.devices.Count; i++)
            {
                InputDevice device = InputSystem.devices[i];
                if (device is Keyboard keyboard &&
                    (keyboard.jKey.wasPressedThisFrame
                     || keyboard.enterKey.wasPressedThisFrame
                     || keyboard.numpadEnterKey.wasPressedThisFrame
                     || keyboard.spaceKey.wasPressedThisFrame))
                {
                    return true;
                }

                if (device is Gamepad pad &&
                    (pad.buttonSouth.wasPressedThisFrame
                     || pad.buttonWest.wasPressedThisFrame
                     || pad.startButton.wasPressedThisFrame))
                {
                    return true;
                }
            }

            return false;
        }

        static bool FreshSkipPress()
        {
            for (int i = 0; i < InputSystem.devices.Count; i++)
            {
                InputDevice device = InputSystem.devices[i];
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
            AddRuleReturn(parent, name, color, anchorMin, anchorMax, pivot, position, sizeDelta);
        }

        static Image AddRuleReturn(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 position, Vector2 sizeDelta)
        {
            Image img = CreateImage(name, parent, color);
            RectTransform rect = img.rectTransform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = sizeDelta;
            return img;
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

        sealed class HoverRelay : MonoBehaviour, IPointerEnterHandler
        {
            Action _onHover;

            public void Init(Action onHover) => _onHover = onHover;

            public void OnPointerEnter(PointerEventData eventData) => _onHover?.Invoke();
        }
    }
}
