using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Menus;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// Atmospheric, non-blocking Crown Progress animation displayed whenever a player collects a boss's Crown Piece
    /// (from Mill Hare or any universal <see cref="Echo.World.CrownPiecePickup"/>). Displays an illustrated sculpted
    /// golden gothic Crown with 9 boss-shard spires, animates the newly recovered shard descending and locking into its
    /// spire slot with a radiant starburst bloom, resonant chime, and post-boss memory flash, then fades cleanly back
    /// to gameplay after ~2.4 s without blocking.
    /// </summary>
    public sealed class CrownProgressOverlay : MonoBehaviour
    {
        public const int TotalCrownPieces = 9;
        public const float DefaultDisplayDuration = 2.4f;

        const string CrownBaseResource = "UI/Crown/CrownBase";
        const string CrownSpireLitResource = "UI/Crown/CrownSpireLit";
        const string CrownSpireEmptyResource = "UI/Crown/CrownSpireEmpty";
        const string CrownShardResource = "UI/Crown/CrownShardSprite";
        const string CrownStarburstResource = "UI/Crown/CrownStarburst";

        public readonly struct BossShardInfo
        {
            public BossShardInfo(int shardNumber, string stageScene, string guardianName, string memoryFlash)
            {
                ShardNumber = shardNumber;
                StageScene = stageScene;
                GuardianName = guardianName;
                MemoryFlash = memoryFlash;
            }

            public int ShardNumber { get; }
            public string StageScene { get; }
            public string GuardianName { get; }
            public string MemoryFlash { get; }
        }

        static readonly BossShardInfo[] ShardCatalog =
        {
            new BossShardInfo(1, SceneNames.Awakening, "MILL HARE",
                "Memory stirs: you once wore the Crown's oath beside the silent mill."),
            new BossShardInfo(2, SceneNames.WarFront, "GUARD-LORD",
                "Memory returns: your former captain sealed the harbor to trap the true assassin."),
            new BossShardInfo(3, SceneNames.SaltPans, "MIRROR RAY",
                "Memory clears: a masked shadow fled north across the salt mirrors toward the peaks."),
            new BossShardInfo(4, SceneNames.BuriedPass, "CLOCKHORN RAM",
                "Memory breaks through: you were sent to warn the realms, never to betray the throne."),
            new BossShardInfo(5, SceneNames.Ashforge, "KILN PANGOLIN",
                "Over half the past returns: whoever broke the Crown knew the royal forges by name."),
            new BossShardInfo(6, SceneNames.Fenlight, "LANTERN HERON",
                "Memory glows: two silhouettes reflected in dusk water — you and a quiet keeper."),
            new BossShardInfo(7, SceneNames.Greenwood, "BELFRY STAG",
                "Memory nears whole: nine wardens once stood beneath the cedar belfries in peace."),
            new BossShardInfo(8, SceneNames.LostValley, "VALLEY HOUNDS",
                "The final veil lifts: the Lantern Keeper broke the Crown to freeze the realm in echo."),
            new BossShardInfo(9, SceneNames.OldCapital, "LANTERN KEEPER",
                "The Crown stands whole once more — the endless echo breaks, and dawn reaches the capital."),
        };

        static readonly Color32 BackdropInk = new Color32(0x05, 0x0A, 0x16, 0xDC);
        static readonly Color32 GoldBright = new Color32(0xFF, 0xE6, 0x9A, 0xFF);
        static readonly Color32 GoldBurnished = new Color32(0xDE, 0xB7, 0x78, 0xF5);
        static readonly Color32 GoldRule = new Color32(0xDE, 0xB7, 0x78, 0xB8);
        static readonly Color32 IvoryText = new Color32(0xFF, 0xF3, 0xD8, 0xFF);
        static readonly Color32 OutlineInk = new Color32(0x04, 0x06, 0x0E, 0xEE);

        static readonly HashSet<int> RecoveredShards = new HashSet<int>();
        static CrownProgressOverlay _current;

        CanvasGroup _rootGroup;
        readonly RawImage[] _spireImages = new RawImage[TotalCrownPieces];
        RectTransform _incomingShard;
        RawImage _starburstImage;
        Texture2D _spireLitTex;
        Text _headline;
        Text _guardianText;
        Text _memoryText;

        int _targetSlotIndex;
        Vector2 _targetSlotPos;
        float _targetSlotAngle;
        float _duration;
        float _elapsed;
        bool _lockedIn;
        bool _closing;
        Action _onFinished;

        /// <summary>True while the Crown Progress animation overlay is visible.</summary>
        public static bool IsShowing => _current != null && !_current._closing;

        /// <summary>Currently active overlay instance, if any.</summary>
        public static CrownProgressOverlay Current => _current;

        /// <summary>Total distinct Crown Pieces recovered in the current play session (0..9).</summary>
        public static int RecoveredCount => RecoveredShards.Count;

        /// <summary>All 9 boss shard entries in campaign order.</summary>
        public static IReadOnlyList<BossShardInfo> AllShards => ShardCatalog;

        public int DisplayedShardNumber => _targetSlotIndex + 1;
        public int DisplayedRecoveredCount { get; private set; }
        public string DisplayedHeadline => _headline != null ? _headline.text : string.Empty;
        public string DisplayedMemoryFlash => _memoryText != null ? _memoryText.text : string.Empty;
        public bool HasLockedIn => _lockedIn;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _current = null;
            RecoveredShards.Clear();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single)
            {
                return;
            }

            if (scene.name == SceneNames.MainMenu)
            {
                RecoveredShards.Clear();
            }

            DismissImmediate();
        }

        /// <summary>True if shard <paramref name="shardNumber"/> (1..9) has been recovered.</summary>
        public static bool IsShardRecovered(int shardNumber) => RecoveredShards.Contains(shardNumber);

        /// <summary>Resets recovered shard state (for fresh journeys and tests).</summary>
        public static void ResetProgress()
        {
            RecoveredShards.Clear();
            DismissImmediate();
        }

        /// <summary>Looks up the canonical shard metadata for a 1-based shard number (1..9).</summary>
        public static BossShardInfo InfoForShard(int shardNumber)
        {
            int clamped = Mathf.Clamp(shardNumber, 1, ShardCatalog.Length);
            return ShardCatalog[clamped - 1];
        }

        /// <summary>Looks up the canonical shard metadata for a stage scene name.</summary>
        public static bool TryInfoForScene(string sceneName, out BossShardInfo info)
        {
            if (!string.IsNullOrEmpty(sceneName))
            {
                for (int i = 0; i < ShardCatalog.Length; i++)
                {
                    if (string.Equals(ShardCatalog[i].StageScene, sceneName, StringComparison.Ordinal))
                    {
                        info = ShardCatalog[i];
                        return true;
                    }
                }
            }

            info = ShardCatalog[0];
            return false;
        }

        /// <summary>
        /// Records recovery of <paramref name="shardNumber"/> (1..9) and plays the illustrated Crown Progress Animation.
        /// Non-blocking and auto-fades cleanly after <paramref name="displayDuration"/> seconds.
        /// </summary>
        public static CrownProgressOverlay ShowShardRecovered(
            int shardNumber,
            string guardianName = null,
            string memoryFlash = null,
            float displayDuration = DefaultDisplayDuration,
            Action onFinished = null)
        {
            int clampedShard = Mathf.Clamp(shardNumber, 1, TotalCrownPieces);
            bool alreadyHad = RecoveredShards.Contains(clampedShard);
            RecoveredShards.Add(clampedShard);

            BossShardInfo defaults = InfoForShard(clampedShard);
            string resolvedGuardian = string.IsNullOrWhiteSpace(guardianName) ? defaults.GuardianName : guardianName.Trim();
            string resolvedMemory = string.IsNullOrWhiteSpace(memoryFlash) ? defaults.MemoryFlash : memoryFlash.Trim();

            if (_current != null)
            {
                DismissImmediate();
            }

            var root = new GameObject($"Crown Progress Overlay ({clampedShard}/{TotalCrownPieces})");
            var overlay = root.AddComponent<CrownProgressOverlay>();
            overlay.Initialize(clampedShard, alreadyHad, resolvedGuardian, resolvedMemory, Mathf.Max(0.6f, displayDuration), onFinished);
            _current = overlay;
            return overlay;
        }

        /// <summary>Convenience helper that resolves shard number, guardian name, and memory flash from the stage scene.</summary>
        public static CrownProgressOverlay ShowShardRecoveredForScene(
            string sceneName,
            float displayDuration = DefaultDisplayDuration,
            Action onFinished = null)
        {
            TryInfoForScene(sceneName, out BossShardInfo info);
            return ShowShardRecovered(info.ShardNumber, info.GuardianName, info.MemoryFlash, displayDuration, onFinished);
        }

        /// <summary>Immediately closes and cleans up any active Crown Progress overlay.</summary>
        public static void DismissImmediate()
        {
            if (_current == null)
            {
                return;
            }

            CrownProgressOverlay active = _current;
            _current = null;
            active._closing = true;
            Action callback = active._onFinished;
            active._onFinished = null;
            if (active != null && active.gameObject != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(active.gameObject);
                }
                else
                {
                    DestroyImmediate(active.gameObject);
                }
            }

            callback?.Invoke();
        }

        void Initialize(int shardNumber, bool alreadyHad, string guardianName, string memoryFlash, float duration, Action onFinished)
        {
            _targetSlotIndex = Mathf.Clamp(shardNumber - 1, 0, TotalCrownPieces - 1);
            _duration = duration;
            _elapsed = 0f;
            _lockedIn = false;
            _closing = false;
            _onFinished = onFinished;
            DisplayedRecoveredCount = Mathf.Max(RecoveredShards.Count, shardNumber);

            BuildUi(shardNumber, alreadyHad, guardianName, memoryFlash);
        }

        void OnDestroy()
        {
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
            _elapsed += dt;

            float fadeInEnd = Mathf.Min(0.24f, _duration * 0.14f);
            float approachEnd = Mathf.Min(0.50f, _duration * 0.26f);
            float lockFlashEnd = Mathf.Min(1.05f, _duration * 0.48f);
            float fadeOutStart = Mathf.Max(lockFlashEnd + 0.25f, _duration - 0.40f);

            if (_rootGroup != null)
            {
                if (_elapsed < fadeInEnd)
                {
                    _rootGroup.alpha = Mathf.Clamp01(_elapsed / Mathf.Max(0.01f, fadeInEnd));
                }
                else if (_elapsed >= fadeOutStart)
                {
                    float outT = Mathf.Clamp01((_elapsed - fadeOutStart) / Mathf.Max(0.01f, _duration - fadeOutStart));
                    _rootGroup.alpha = 1f - outT;
                }
                else
                {
                    _rootGroup.alpha = 1f;
                }
            }

            // Phase 1: Sculpted glowing Crown Shard glides gracefully into its exact spire socket.
            if (_elapsed < approachEnd)
            {
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_elapsed / Mathf.Max(0.01f, approachEnd)));
                if (_incomingShard != null)
                {
                    _incomingShard.gameObject.SetActive(true);
                    _incomingShard.anchoredPosition = Vector2.Lerp(_targetSlotPos + new Vector2(0f, 92f), _targetSlotPos, t);
                    float scale = Mathf.Lerp(1.42f, 1.04f, t);
                    _incomingShard.localScale = new Vector3(scale, scale, 1f);
                    _incomingShard.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(0f, _targetSlotAngle, t));
                }
            }
            else
            {
                // Phase 2: Lock-in snap with crystalline chime, starburst halo & metallic bounce.
                if (!_lockedIn)
                {
                    _lockedIn = true;
                    if (_incomingShard != null)
                    {
                        _incomingShard.gameObject.SetActive(false);
                    }

                    RawImage targetSpire = _spireImages[_targetSlotIndex];
                    if (targetSpire != null)
                    {
                        if (_spireLitTex != null)
                        {
                            targetSpire.texture = _spireLitTex;
                        }

                        targetSpire.color = Color.white;
                    }

                    SoundPlayer.PlayCue(lib => lib.FlaskRefill, volume: 0.72f, pitchJitter: 0.02f, cooldown: 0.05f);
                }

                float flashT = Mathf.Clamp01((_elapsed - approachEnd) / Mathf.Max(0.01f, lockFlashEnd - approachEnd));
                RawImage spire = _spireImages[_targetSlotIndex];
                if (spire != null)
                {
                    float bounce = 1f + 0.30f * Mathf.Sin(flashT * Mathf.PI) * (1f - flashT);
                    spire.rectTransform.localScale = new Vector3(bounce, bounce, 1f);
                }

                if (_starburstImage != null)
                {
                    _starburstImage.gameObject.SetActive(flashT < 1f);
                    float ringScale = Mathf.Lerp(0.45f, 1.85f, flashT);
                    _starburstImage.rectTransform.localScale = new Vector3(ringScale, ringScale, 1f);
                    _starburstImage.rectTransform.localEulerAngles = new Vector3(0f, 0f, flashT * 42f);
                    _starburstImage.color = new Color(1f, 0.94f, 0.76f, (1f - flashT) * 0.92f);
                }
            }

            if (_elapsed >= _duration)
            {
                Finish();
            }
        }

        void Finish()
        {
            if (_closing)
            {
                return;
            }

            _closing = true;
            if (_current == this)
            {
                _current = null;
            }

            Action callback = _onFinished;
            _onFinished = null;
            Destroy(gameObject);
            callback?.Invoke();
        }

        void BuildUi(int shardNumber, bool alreadyHad, string guardianName, string memoryFlash)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 125;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            _rootGroup = gameObject.AddComponent<CanvasGroup>();
            _rootGroup.alpha = 0f;
            _rootGroup.blocksRaycasts = false;
            _rootGroup.interactable = false;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Texture2D crownBaseTex = Resources.Load<Texture2D>(CrownBaseResource);
            _spireLitTex = Resources.Load<Texture2D>(CrownSpireLitResource);
            Texture2D spireEmptyTex = Resources.Load<Texture2D>(CrownSpireEmptyResource);
            Texture2D shardTex = Resources.Load<Texture2D>(CrownShardResource);
            Texture2D starburstTex = Resources.Load<Texture2D>(CrownStarburstResource);

            // Sleek centered-upper editorial ribbon card (non-blocking).
            Image card = CreateImage("Crown Progress Card", transform, BackdropInk);
            RectTransform cardRect = card.rectTransform;
            cardRect.anchorMin = cardRect.anchorMax = cardRect.pivot = new Vector2(0.5f, 0.76f);
            cardRect.anchoredPosition = Vector2.zero;
            cardRect.sizeDelta = new Vector2(840f, 304f);

            AddRule(card.transform, "Top Gold Rule", GoldBurnished, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 2.5f));
            AddRule(card.transform, "Bottom Gold Rule", GoldBurnished, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 2.5f));
            AddRule(card.transform, "Left Rule", GoldRule, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(1.5f, 0f));
            AddRule(card.transform, "Right Rule", GoldRule, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(1.5f, 0f));
            AddCrest(card.transform, "Crest TL", new Vector2(0f, 1f), new Vector2(12f, -12f));
            AddCrest(card.transform, "Crest TR", new Vector2(1f, 1f), new Vector2(-12f, -12f));

            // Sculpted illustrated 9-spire gothic Crown container.
            var crownGo = new GameObject("Crown Diagram", typeof(RectTransform));
            crownGo.transform.SetParent(card.transform, false);
            var crownRect = (RectTransform)crownGo.transform;
            crownRect.anchorMin = crownRect.anchorMax = crownRect.pivot = new Vector2(0.5f, 1f);
            crownRect.anchoredPosition = new Vector2(0f, -140f);
            crownRect.sizeDelta = new Vector2(520f, 140f);

            // 9 symmetrical gothic spires fanning softly across the arched circlet.
            const float halfSpan = 188f;
            for (int i = 0; i < TotalCrownPieces; i++)
            {
                float u = (i / (float)(TotalCrownPieces - 1)) * 2f - 1f; // -1 .. +1
                float x = u * halfSpan;
                float archDrop = (u * u) * 20f;
                float spireHeight = 96f - 30f * Mathf.Abs(u);
                float spireWidth = spireHeight * 0.50f;
                float angle = -u * 10.5f;

                int slotNumber = i + 1;
                bool isTarget = i == _targetSlotIndex;
                bool filledBefore = !isTarget ? (RecoveredShards.Contains(slotNumber) || slotNumber < shardNumber) : alreadyHad;

                RawImage spire = CreateRawImage($"Crown Spire {slotNumber}", crownRect, filledBefore ? _spireLitTex : spireEmptyTex);
                spire.color = filledBefore ? Color.white : new Color(0.90f, 0.88f, 0.98f, 0.92f);
                RectTransform sRt = spire.rectTransform;
                sRt.anchorMin = sRt.anchorMax = new Vector2(0.5f, 0f);
                sRt.pivot = new Vector2(0.5f, 0.08f);
                sRt.anchoredPosition = new Vector2(x, 42f - archDrop);
                sRt.sizeDelta = new Vector2(spireWidth, spireHeight);
                sRt.localEulerAngles = new Vector3(0f, 0f, angle);
                _spireImages[i] = spire;

                if (isTarget)
                {
                    _targetSlotPos = new Vector2(x, 42f - archDrop);
                    _targetSlotAngle = angle;
                }
            }

            // Ornate curved metallic golden CrownBase circlet layered in front of spire bases.
            RawImage bandImg = CreateRawImage("Crown Circlet Base", crownRect, crownBaseTex);
            bandImg.color = Color.white;
            RectTransform bandRect = bandImg.rectTransform;
            bandRect.anchorMin = bandRect.anchorMax = bandRect.pivot = new Vector2(0.5f, 0f);
            bandRect.anchoredPosition = new Vector2(0f, -6f);
            bandRect.sizeDelta = new Vector2(490f, 102f);

            // Radiant starburst lock-in bloom centered over the target spire.
            _starburstImage = CreateRawImage("Lock Starburst", crownRect, starburstTex);
            RectTransform burstRt = _starburstImage.rectTransform;
            burstRt.anchorMin = burstRt.anchorMax = burstRt.pivot = new Vector2(0.5f, 0f);
            burstRt.anchoredPosition = _targetSlotPos + new Vector2(0f, 38f);
            burstRt.sizeDelta = new Vector2(150f, 150f);
            _starburstImage.gameObject.SetActive(false);

            // Descending glowing sculpted Crown Shard sprite.
            RawImage incoming = CreateRawImage("Incoming Crown Piece", crownRect, shardTex != null ? shardTex : _spireLitTex);
            _incomingShard = incoming.rectTransform;
            _incomingShard.anchorMin = _incomingShard.anchorMax = new Vector2(0.5f, 0f);
            _incomingShard.pivot = new Vector2(0.5f, 0.08f);
            _incomingShard.anchoredPosition = _targetSlotPos + new Vector2(0f, 92f);
            _incomingShard.sizeDelta = new Vector2(74f, 102f);

            string headlineText = DisplayedRecoveredCount >= TotalCrownPieces
                ? $"THE CROWN STANDS WHOLE  ·  {TotalCrownPieces} OF {TotalCrownPieces}"
                : $"CROWN PIECE RECLAIMED  ·  {DisplayedRecoveredCount} OF {TotalCrownPieces}";

            _headline = CreateText("Headline", card.transform, font, headlineText, 26, FontStyle.Bold, GoldBright, TextAnchor.MiddleCenter);
            RectTransform headRect = _headline.rectTransform;
            headRect.anchorMin = new Vector2(0.05f, 0f);
            headRect.anchorMax = new Vector2(0.95f, 0f);
            headRect.pivot = new Vector2(0.5f, 0f);
            headRect.anchoredPosition = new Vector2(0f, 114f);
            headRect.sizeDelta = new Vector2(0f, 36f);

            _guardianText = CreateText("Guardian Label", card.transform, font, $"{guardianName.ToUpperInvariant()} DEFEATED", 17, FontStyle.Bold, GoldBurnished, TextAnchor.MiddleCenter);
            RectTransform guardRect = _guardianText.rectTransform;
            guardRect.anchorMin = new Vector2(0.05f, 0f);
            guardRect.anchorMax = new Vector2(0.95f, 0f);
            guardRect.pivot = new Vector2(0.5f, 0f);
            guardRect.anchoredPosition = new Vector2(0f, 84f);
            guardRect.sizeDelta = new Vector2(0f, 26f);

            _memoryText = CreateText("Memory Flash", card.transform, font, memoryFlash, 20, FontStyle.Italic, IvoryText, TextAnchor.MiddleCenter);
            _memoryText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _memoryText.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform memRect = _memoryText.rectTransform;
            memRect.anchorMin = new Vector2(0.06f, 0f);
            memRect.anchorMax = new Vector2(0.94f, 0f);
            memRect.pivot = new Vector2(0.5f, 0f);
            memRect.anchoredPosition = new Vector2(0f, 16f);
            memRect.sizeDelta = new Vector2(0f, 64f);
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

        static RawImage CreateRawImage(string name, Transform parent, Texture2D texture)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            RawImage img = go.GetComponent<RawImage>();
            img.texture = texture;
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
            outline.effectColor = OutlineInk;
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
            Image img = CreateImage(name, parent, GoldBright);
            RectTransform rect = img.rectTransform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = offset;
            rect.sizeDelta = new Vector2(7f, 7f);
            rect.localEulerAngles = new Vector3(0f, 0f, 45f);
        }
    }
}
