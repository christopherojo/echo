using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Session;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// Minimalist drawn boss victory card and unscaled slow-mo finisher beat matching <c>BossEntrance</c>.
    /// Created on demand the first time a boss is genuinely defeated (never on party wipe, never requiring scene rebuilds),
    /// guarantees once-per-boss firing, respects <see cref="GamePause.IsPaused"/>, and always restores
    /// <c>Time.timeScale = 1f</c> on completion, disable, or destroy.
    /// </summary>
    public sealed class BossVictoryOverlay : MonoBehaviour
    {
        const float MaxRuleWidth = 580f;
        const float RuleHeight = 2.5f;
        const float MaxScrimAlpha = 0.44f;
        const float MaxGlowAlpha = 0.34f;
        const int ScrimWidth = 256;
        const int ScrimHeight = 128;

        static readonly Color HeadlineColor = new Color(0.99f, 0.91f, 0.66f, 1f);
        static readonly Color SubtitleColor = new Color(0.97f, 0.94f, 0.88f, 0.96f);
        static readonly Color EyebrowColor = new Color(0.94f, 0.80f, 0.44f, 0.86f);
        static readonly Color RuleColor = new Color(0.95f, 0.78f, 0.38f, 0.94f);
        static readonly Color CrestColor = new Color(1f, 0.92f, 0.62f, 0.98f);
        static readonly Color OutlineColor = new Color(0.05f, 0.03f, 0.06f, 0.94f);
        static readonly Color GlowTint = new Color(0.96f, 0.76f, 0.34f, 1f);

        static BossVictoryOverlay _current;

        readonly HashSet<string> _defeatedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        BossVictoryState _state = new BossVictoryState();
        bool _ownsTimeScale;

        GameObject _overlayRoot;
        CanvasGroup _cardGroup;
        Image _scrim;
        Image _glow;
        Text _eyebrow;
        Text _headline;
        Text _subtitle;
        RectTransform _ruleRect;

        Texture2D _scrimTexture;
        Sprite _scrimSprite;
        Texture2D _glowTexture;
        Sprite _glowSprite;

        public static BossVictoryOverlay Current => _current;
        public BossVictoryState State => _state;
        public bool IsPlaying => _state.IsActive;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _current = null;
        }

        /// <summary>
        /// Triggers the boss victory slow-mo beat and drawn card once for the given boss. Safe no-op in EditMode.
        /// </summary>
        public static bool Trigger(string bossTitle, GameObject owner = null)
        {
            if (!Application.isPlaying)
            {
                return false;
            }

            BossVictoryOverlay overlay = Ensure();
            return overlay != null && overlay.TryPlay(bossTitle, owner);
        }

        /// <summary>Gets or creates the scene-local <see cref="BossVictoryOverlay"/> host without needing a scene rebuild.</summary>
        public static BossVictoryOverlay Ensure()
        {
            if (_current != null)
            {
                return _current;
            }

            var host = new GameObject("Boss Victory Overlay");
            _current = host.AddComponent<BossVictoryOverlay>();
            return _current;
        }

        public bool TryPlay(string bossTitle, GameObject owner = null)
        {
            string normalized = (bossTitle ?? string.Empty).Trim();
            string key = !string.IsNullOrEmpty(normalized)
                ? normalized
                : (owner != null ? $"__owner_{owner.GetInstanceID()}" : "__boss");

            if (!_defeatedKeys.Add(key))
            {
                return false;
            }

            _state = new BossVictoryState();
            if (!_state.TryTrigger(normalized))
            {
                return false;
            }

            EnsureOverlay();
            ConfigureText(normalized);
            ApplyVisuals();

            SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f, duckAmbience: true);
            SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.72f, pitchJitter: 0f, cooldown: 0.1f);
            CameraShake.PunchFov(1.8f);

            if (!GamePause.IsPaused)
            {
                ApplyTimeScale(_state.TimeScale);
            }

            return true;
        }

        void Awake()
        {
            if (_current != null && _current != this)
            {
                Destroy(gameObject);
                return;
            }

            _current = this;
        }

        void Update()
        {
            if (!_state.IsActive)
            {
                ReleaseTimeScale();
                return;
            }

            if (GamePause.IsPaused)
            {
                return;
            }

            _state.Tick(Time.unscaledDeltaTime, isPaused: false);

            if (_state.IsSlowMoActive)
            {
                ApplyTimeScale(_state.TimeScale);
            }
            else
            {
                ReleaseTimeScale();
            }

            if (_state.IsActive)
            {
                ApplyVisuals();
            }
            else
            {
                HideOverlay();
            }
        }

        void OnDisable()
        {
            ReleaseTimeScale();
        }

        void OnDestroy()
        {
            ReleaseTimeScale();
            if (_current == this)
            {
                _current = null;
            }

            if (_scrimSprite != null)
            {
                Destroy(_scrimSprite);
                _scrimSprite = null;
            }

            if (_scrimTexture != null)
            {
                Destroy(_scrimTexture);
                _scrimTexture = null;
            }

            if (_glowSprite != null)
            {
                Destroy(_glowSprite);
                _glowSprite = null;
            }

            if (_glowTexture != null)
            {
                Destroy(_glowTexture);
                _glowTexture = null;
            }

            if (_overlayRoot != null)
            {
                Destroy(_overlayRoot);
                _overlayRoot = null;
            }
        }

        void ApplyTimeScale(float scale)
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            Time.timeScale = scale;
            _ownsTimeScale = true;
        }

        void ReleaseTimeScale()
        {
            if (!_ownsTimeScale)
            {
                return;
            }

            _ownsTimeScale = false;
            if (!GamePause.IsPaused)
            {
                Time.timeScale = 1f;
            }
        }

        void ConfigureText(string bossTitle)
        {
            bool hasTitle = !string.IsNullOrWhiteSpace(bossTitle);
            bool disarmed = BossVictoryState.IsDisarmedBoss(bossTitle);

            if (_eyebrow != null)
            {
                _eyebrow.text = disarmed ? string.Empty : "V I C T O R Y";
                _eyebrow.gameObject.SetActive(!disarmed && hasTitle);
            }

            if (_headline != null)
            {
                _headline.text = _state.SpacedOutcome;
            }

            if (_subtitle != null)
            {
                _subtitle.text = hasTitle ? bossTitle.ToUpperInvariant() : "V I C T O R Y";
            }
        }

        void ApplyVisuals()
        {
            if (_overlayRoot == null)
            {
                return;
            }

            _overlayRoot.SetActive(true);
            float bannerAlpha = _state.BannerAlpha;
            float glowAlpha = _state.GlowAlpha;
            float ruleFrac = _state.RuleWidthFraction;

            if (_cardGroup != null)
            {
                _cardGroup.alpha = bannerAlpha;
            }

            if (_scrim != null)
            {
                _scrim.color = new Color(0.03f, 0.02f, 0.05f, MaxScrimAlpha * bannerAlpha);
            }

            if (_glow != null)
            {
                _glow.color = new Color(GlowTint.r, GlowTint.g, GlowTint.b, MaxGlowAlpha * glowAlpha);
            }

            if (_ruleRect != null)
            {
                _ruleRect.sizeDelta = new Vector2(MaxRuleWidth * ruleFrac, RuleHeight);
            }
        }

        void HideOverlay()
        {
            if (_overlayRoot != null)
            {
                _overlayRoot.SetActive(false);
            }
        }

        void EnsureOverlay()
        {
            if (_overlayRoot != null)
            {
                return;
            }

            _overlayRoot = new GameObject("Boss Victory Canvas");
            _overlayRoot.transform.SetParent(transform, false);
            var canvas = _overlayRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 85;
            var scaler = _overlayRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var rootGroup = _overlayRoot.AddComponent<CanvasGroup>();
            rootGroup.blocksRaycasts = false;
            rootGroup.interactable = false;

            // Subtle soft radial scrim — zero opaque box or hard borders.
            _scrimTexture = CreateEllipticalGlowTexture(ScrimWidth, ScrimHeight, sharpness: 2.2f);
            _scrimSprite = Sprite.Create(_scrimTexture, new Rect(0f, 0f, ScrimWidth, ScrimHeight), new Vector2(0.5f, 0.5f), 100f);
            _scrim = CreateImage("Radial Scrim", _overlayRoot.transform, new Color(0.03f, 0.02f, 0.05f, 0f));
            _scrim.sprite = _scrimSprite;
            RectTransform scrimRect = _scrim.rectTransform;
            scrimRect.anchorMin = scrimRect.anchorMax = scrimRect.pivot = new Vector2(0.5f, 0.56f);
            scrimRect.anchoredPosition = Vector2.zero;
            scrimRect.sizeDelta = new Vector2(1720f, 440f);

            // Soft warm-gold horizontal light bloom behind the lettering.
            _glowTexture = CreateEllipticalGlowTexture(ScrimWidth, ScrimHeight, sharpness: 3.1f);
            _glowSprite = Sprite.Create(_glowTexture, new Rect(0f, 0f, ScrimWidth, ScrimHeight), new Vector2(0.5f, 0.5f), 100f);
            _glow = CreateImage("Victory Glow", _overlayRoot.transform, new Color(GlowTint.r, GlowTint.g, GlowTint.b, 0f));
            _glow.sprite = _glowSprite;
            RectTransform glowRect = _glow.rectTransform;
            glowRect.anchorMin = glowRect.anchorMax = glowRect.pivot = new Vector2(0.5f, 0.56f);
            glowRect.anchoredPosition = Vector2.zero;
            glowRect.sizeDelta = new Vector2(1080f, 220f);

            // Minimalist centered victory card container.
            var cardObj = new GameObject("Victory Card", typeof(RectTransform));
            cardObj.transform.SetParent(_overlayRoot.transform, false);
            var cardRect = (RectTransform)cardObj.transform;
            cardRect.anchorMin = cardRect.anchorMax = cardRect.pivot = new Vector2(0.5f, 0.56f);
            cardRect.anchoredPosition = Vector2.zero;
            cardRect.sizeDelta = new Vector2(1400f, 220f);
            _cardGroup = cardObj.AddComponent<CanvasGroup>();
            _cardGroup.blocksRaycasts = false;
            _cardGroup.interactable = false;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            _eyebrow = CreateText("Eyebrow", cardObj.transform, font, 19, EyebrowColor, new Vector2(0f, 64f), new Vector2(900f, 34f));
            _eyebrow.fontStyle = FontStyle.Normal;

            _headline = CreateText("Headline", cardObj.transform, font, 74, HeadlineColor, new Vector2(0f, 18f), new Vector2(1300f, 96f));
            _headline.fontStyle = FontStyle.Bold;

            // Expanding warm-gold hairline rule + rotated diamond crest matching BossEntrance.
            Image rule = CreateImage("Victory Rule", cardObj.transform, RuleColor);
            _ruleRect = rule.rectTransform;
            _ruleRect.anchorMin = _ruleRect.anchorMax = _ruleRect.pivot = new Vector2(0.5f, 0.5f);
            _ruleRect.anchoredPosition = new Vector2(0f, -32f);
            _ruleRect.sizeDelta = new Vector2(0f, RuleHeight);

            Image crest = CreateImage("Victory Crest", rule.transform, CrestColor);
            RectTransform crestRect = crest.rectTransform;
            crestRect.anchorMin = crestRect.anchorMax = crestRect.pivot = new Vector2(0.5f, 0.5f);
            crestRect.anchoredPosition = Vector2.zero;
            crestRect.sizeDelta = new Vector2(12f, 12f);
            crestRect.localRotation = Quaternion.Euler(0f, 0f, 45f);

            _subtitle = CreateText("Boss Subtitle", cardObj.transform, font, 26, SubtitleColor, new Vector2(0f, -66f), new Vector2(1000f, 44f));
            _subtitle.fontStyle = FontStyle.Bold;
        }

        static Image CreateImage(string objName, Transform parent, Color color)
        {
            var img = new GameObject(objName, typeof(RectTransform)).AddComponent<Image>();
            img.rectTransform.SetParent(parent, false);
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Text CreateText(string objName, Transform parent, Font font, int fontSize, Color color, Vector2 pos, Vector2 size)
        {
            var text = new GameObject(objName, typeof(RectTransform)).AddComponent<Text>();
            RectTransform rect = text.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.color = color;
            text.raycastTarget = false;

            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = OutlineColor;
            outline.effectDistance = fontSize >= 50 ? new Vector2(3f, -3f) : new Vector2(1.5f, -1.5f);
            return text;
        }

        static Texture2D CreateEllipticalGlowTexture(int width, int height, float sharpness)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "Boss Victory Soft Glow",
            };

            var pixels = new Color32[width * height];
            float invX = 2f / (width - 1);
            float invY = 2f / (height - 1);
            for (int y = 0; y < height; y++)
            {
                float ny = y * invY - 1f;
                for (int x = 0; x < width; x++)
                {
                    float nx = x * invX - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float falloff = Mathf.Clamp01(1f - dist);
                    float alpha = Mathf.Pow(falloff, sharpness);
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
