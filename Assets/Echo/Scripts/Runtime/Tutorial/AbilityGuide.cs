using System.Collections.Generic;
using Echo.Awakening;
using Echo.Bosses;
using Echo.Combat;
using Echo.Echoes;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.Tutorial
{
    /// <summary>
    /// Thin scene-level onboarding controller (Issue 15). Observes players executing advanced sword moves and Planted
    /// Echo, presents concise device-aware prompts on a sleek translucent dark-ink ribbon with warm-gold hairlines,
    /// auto-suppresses during boss entrances/fights so boss title cards stay pristine, and celebrates first execution
    /// with floating text. Never alters TutorialDirector, TideLock, or boss captions.
    /// </summary>
    public sealed class AbilityGuide : MonoBehaviour
    {
        static readonly Color LearnedColor = new Color(1f, 0.92f, 0.55f);
        static readonly Color32 InkRibbonColor = new Color32(0x06, 0x0E, 0x1D, 0xBA);
        static readonly Color32 GoldHairlineColor = new Color32(0xDE, 0xB7, 0x78, 0xCC);
        static readonly Color32 CrestDiamondColor = new Color32(0xFF, 0xEC, 0xA2, 0xDC);
        static readonly Color32 IvoryTextColor = new Color32(0xF6, 0xED, 0xDA, 0xFF);
        static readonly Color32 TextOutlineColor = new Color32(0x03, 0x06, 0x0E, 0xE6);

        const float RibbonHeight = 38f;
        const float HorizontalPadding = 68f;
        const float MinRibbonWidth = 360f;
        const float MaxRibbonWidth = 1360f;
        const float BottomOffset = 38f;
        const float HairlineThickness = 1.5f;
        const float CrestSize = 6f;
        const float CrestInset = 30f;
        const float CacheRefreshInterval = 0.35f;

        PlayerJoinManager _joinManager;
        AbilityGuideState _state;
        string _sceneName;

        RectTransform _ribbonRect;
        CanvasGroup _ribbonGroup;
        Text _label;
        Texture2D _ribbonTexture;
        Sprite _ribbonSprite;
        Texture2D _hairlineTexture;
        Sprite _hairlineSprite;

        BossBar _cachedBossBar;
        BossEntrance[] _cachedEntrances;
        float _cacheRefreshTimer;
        bool _bossFightActive;
        bool _isSuppressed;
        string _activePrompt = "";
        float _fadeAlpha;

        public AbilityGuideState State => _state;
        public string Shown => _activePrompt;
        public bool IsSuppressed => _isSuppressed;
        public float RibbonAlpha => _ribbonGroup != null ? _ribbonGroup.alpha : _fadeAlpha;
        public RectTransform RibbonRect => _ribbonRect;

        public static AbilityGuide Attach(PlayerJoinManager joinManager)
        {
            var host = new GameObject("Ability Guide Host");
            host.transform.SetParent(joinManager.transform, false);
            var guide = host.AddComponent<AbilityGuide>();
            guide._joinManager = joinManager;
            guide._state = new AbilityGuideState(shareSession: true);
            guide._sceneName = SceneManager.GetActiveScene().name;
            guide.BuildCanvas();
            return guide;
        }

        void OnEnable()
        {
            BossGround.FightStarted += OnBossFightStarted;
            BossGround.FightEnded += OnBossFightEnded;
        }

        void OnDisable()
        {
            BossGround.FightStarted -= OnBossFightStarted;
            BossGround.FightEnded -= OnBossFightEnded;
        }

        void OnDestroy()
        {
            DestroySafe(_ribbonSprite);
            DestroySafe(_ribbonTexture);
            DestroySafe(_hairlineSprite);
            DestroySafe(_hairlineTexture);
            _ribbonSprite = null;
            _ribbonTexture = null;
            _hairlineSprite = null;
            _hairlineTexture = null;
        }

        void OnBossFightStarted() => _bossFightActive = true;
        void OnBossFightEnded() => _bossFightActive = false;

        /// <summary>Ensures the editorial dark-ink ribbon canvas exists (safe to invoke in EditMode tests).</summary>
        public void BuildCanvas()
        {
            if (_ribbonRect != null)
            {
                return;
            }

            if (_state == null)
            {
                _state = new AbilityGuideState(shareSession: false);
            }

            var canvasGo = new GameObject("Ability Guide Canvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 45;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            _ribbonTexture = CreateHorizontalFeatherTexture(256, featherFraction: 0.16f);
            _ribbonSprite = Sprite.Create(_ribbonTexture, new Rect(0f, 0f, _ribbonTexture.width, _ribbonTexture.height), new Vector2(0.5f, 0.5f));
            _hairlineTexture = CreateHorizontalFeatherTexture(256, featherFraction: 0.22f);
            _hairlineSprite = Sprite.Create(_hairlineTexture, new Rect(0f, 0f, _hairlineTexture.width, _hairlineTexture.height), new Vector2(0.5f, 0.5f));

            var ribbonGo = new GameObject("Ability Guide Ribbon", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            ribbonGo.transform.SetParent(canvasGo.transform, false);

            _ribbonRect = (RectTransform)ribbonGo.transform;
            _ribbonRect.anchorMin = _ribbonRect.anchorMax = _ribbonRect.pivot = new Vector2(0.5f, 0f);
            _ribbonRect.anchoredPosition = new Vector2(0f, BottomOffset);
            _ribbonRect.sizeDelta = new Vector2(MinRibbonWidth, RibbonHeight);

            _ribbonGroup = ribbonGo.GetComponent<CanvasGroup>();
            _ribbonGroup.alpha = 0f;
            _ribbonGroup.blocksRaycasts = false;
            _ribbonGroup.interactable = false;

            Image backdrop = ribbonGo.GetComponent<Image>();
            backdrop.sprite = _ribbonSprite;
            backdrop.type = Image.Type.Simple;
            backdrop.color = InkRibbonColor;
            backdrop.raycastTarget = false;

            CreateHairline("Gold Border Top", _ribbonRect, top: true);
            CreateHairline("Gold Border Bottom", _ribbonRect, top: false);
            CreateCrestDiamond("Crest Left", _ribbonRect, left: true);
            CreateCrestDiamond("Crest Right", _ribbonRect, left: false);

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(ribbonGo.transform, false);
            _label = textGo.GetComponent<Text>();
            _label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _label.fontSize = 20;
            _label.fontStyle = FontStyle.Bold;
            _label.color = IvoryTextColor;
            _label.alignment = TextAnchor.MiddleCenter;
            _label.horizontalOverflow = HorizontalWrapMode.Overflow;
            _label.verticalOverflow = VerticalWrapMode.Overflow;
            _label.raycastTarget = false;
            _label.text = "";

            Outline outline = textGo.AddComponent<Outline>();
            outline.effectColor = TextOutlineColor;
            outline.effectDistance = new Vector2(1.2f, -1.2f);

            var textRect = (RectTransform)textGo.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(HorizontalPadding * 0.5f, 0f);
            textRect.offsetMax = new Vector2(-HorizontalPadding * 0.5f, 0f);

            ribbonGo.SetActive(false);
        }

        void CreateHairline(string hairlineName, RectTransform parent, bool top)
        {
            var go = new GameObject(hairlineName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>();
            image.sprite = _hairlineSprite;
            image.type = Image.Type.Simple;
            image.color = GoldHairlineColor;
            image.raycastTarget = false;

            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0.03f, top ? 1f : 0f);
            rect.anchorMax = new Vector2(0.97f, top ? 1f : 0f);
            rect.pivot = new Vector2(0.5f, top ? 1f : 0f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, HairlineThickness);
        }

        static void CreateCrestDiamond(string crestName, RectTransform parent, bool left)
        {
            var go = new GameObject(crestName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>();
            image.color = CrestDiamondColor;
            image.raycastTarget = false;

            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(left ? 0f : 1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(left ? CrestInset : -CrestInset, 0f);
            rect.sizeDelta = new Vector2(CrestSize, CrestSize);
            rect.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (_ribbonRect == null)
            {
                return;
            }

            RefreshBossUiCache(dt);

            bool bossEntrancePlaying = IsAnyBossEntrancePlaying();
            bool bossBarShown = _cachedBossBar != null && _cachedBossBar.IsShown;
            bool bossVictoryPlaying = BossVictoryOverlay.Current != null && BossVictoryOverlay.Current.IsPlaying;

            _isSuppressed = AbilityGuideState.ShouldSuppress(
                GamePause.IsPaused,
                StageTravel.IsTravelling,
                _bossFightActive,
                bossEntrancePlaying,
                bossBarShown,
                bossVictoryPlaying);

            if (_joinManager == null || _isSuppressed)
            {
                SetPrompt("");
                StepFade(dt, visible: false);
                return;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            if (players == null || players.Count == 0)
            {
                SetPrompt("");
                StepFade(dt, visible: false);
                return;
            }

            float leadZ = float.NegativeInfinity;
            bool hasEchoCharge = false;
            bool anyKeyboard = false;
            bool anyGamepad = false;

            for (int i = 0; i < players.Count; i++)
            {
                PlayerController player = players[i];
                if (player == null)
                {
                    continue;
                }

                if (player.transform.position.z > leadZ)
                {
                    leadZ = player.transform.position.z;
                }

                bool pad = AwakeningDirector.UsesGamepad(player);
                anyGamepad |= pad;
                anyKeyboard |= !pad;

                ObservePlayer(player, ref hasEchoCharge);
            }

            PlayerAbility? active = _state.Tick(dt, _sceneName, leadZ, hasEchoCharge);
            string text = active.HasValue ? AbilityGuideState.FormatPrompt(active.Value, anyKeyboard, anyGamepad) : "";
            SetPrompt(text);
            StepFade(dt, visible: text.Length > 0);
        }

        /// <summary>Updates the ribbon prompt and alpha directly (useful for deterministic EditMode tests).</summary>
        public void ApplyDisplayState(string prompt, bool suppressed, float deltaTime)
        {
            if (_ribbonRect == null)
            {
                BuildCanvas();
            }

            _isSuppressed = suppressed;
            string effective = suppressed ? "" : (prompt ?? "");
            SetPrompt(effective);
            StepFade(deltaTime, visible: effective.Length > 0);
        }

        void SetPrompt(string text)
        {
            string next = text ?? "";
            if (_activePrompt == next)
            {
                return;
            }

            _activePrompt = next;
            if (_label == null || _ribbonRect == null)
            {
                return;
            }

            if (next.Length > 0)
            {
                _label.text = next;
                float preferred = _label.preferredWidth;
                float width = Mathf.Clamp(preferred + HorizontalPadding * 2f, MinRibbonWidth, MaxRibbonWidth);
                _ribbonRect.sizeDelta = new Vector2(width, RibbonHeight);
                if (!_ribbonRect.gameObject.activeSelf)
                {
                    _ribbonRect.gameObject.SetActive(true);
                }
            }
        }

        void StepFade(float dt, bool visible)
        {
            _fadeAlpha = AbilityGuideState.TickFadeAlpha(_fadeAlpha, visible, dt);
            if (_ribbonGroup != null)
            {
                _ribbonGroup.alpha = _fadeAlpha;
            }

            if (_ribbonRect != null)
            {
                bool shouldBeActive = visible || _fadeAlpha > 0.005f;
                if (_ribbonRect.gameObject.activeSelf != shouldBeActive)
                {
                    _ribbonRect.gameObject.SetActive(shouldBeActive);
                }

                if (!shouldBeActive && _label != null && _activePrompt.Length == 0)
                {
                    _label.text = "";
                }
            }
        }

        void RefreshBossUiCache(float dt)
        {
            _cacheRefreshTimer -= dt;
            if (_cacheRefreshTimer > 0f && _cachedEntrances != null)
            {
                return;
            }

            _cacheRefreshTimer = CacheRefreshInterval;
            if (_cachedBossBar == null)
            {
                _cachedBossBar = FindAnyObjectByType<BossBar>(FindObjectsInactive.Include);
            }

            _cachedEntrances = FindObjectsByType<BossEntrance>(FindObjectsSortMode.None);
        }

        bool IsAnyBossEntrancePlaying()
        {
            if (_cachedEntrances == null)
            {
                return false;
            }

            for (int i = 0; i < _cachedEntrances.Length; i++)
            {
                BossEntrance entrance = _cachedEntrances[i];
                if (entrance != null && entrance.IsPlaying)
                {
                    return true;
                }
            }

            return false;
        }

        void ObservePlayer(PlayerController player, ref bool hasEchoCharge)
        {
            if (player.CurrentAttack == AttackKind.Heavy && !player.IsCharging && player.ChargeLevel >= 1)
            {
                ReportLearned(PlayerAbility.ChargedHeavy, player);
            }

            switch (player.CurrentAttack)
            {
                case AttackKind.Dash:
                    ReportLearned(PlayerAbility.DashSlash, player);
                    break;
                case AttackKind.DashHeavy:
                    ReportLearned(PlayerAbility.RollingLunge, player);
                    break;
                case AttackKind.Aerial:
                    ReportLearned(PlayerAbility.AerialSlash, player);
                    break;
                case AttackKind.AerialHeavy when !player.IsPlunging && player.IsGrounded:
                    ReportLearned(PlayerAbility.PlungingSmash, player);
                    break;
            }

            if (player.TryGetComponent(out EchoCaster caster))
            {
                if (caster.Charges != null && caster.Charges.Ready > 0)
                {
                    hasEchoCharge = true;
                }

                if (caster.Phase == EchoPhase.Recording)
                {
                    ReportLearned(PlayerAbility.PlantedEcho, player);
                }
            }
        }

        void ReportLearned(PlayerAbility ability, PlayerController player)
        {
            bool wasPrompted = _state.Active == ability;
            if (_state.MarkLearned(ability) && wasPrompted)
            {
                FloatingText.Spawn(player.transform.position + Vector3.up * 2.6f, AbilityGuideState.DisplayName(ability), LearnedColor);
            }
        }

        static Texture2D CreateHorizontalFeatherTexture(int width, float featherFraction)
        {
            var tex = new Texture2D(width, 2, TextureFormat.RGBA32, mipChain: false)
            {
                name = "AbilityGuideRibbonTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };

            var pixels = new Color[width * 2];
            float feather = Mathf.Clamp(featherFraction, 0.02f, 0.45f);
            for (int x = 0; x < width; x++)
            {
                float u = x / (float)(width - 1);
                float edge = Mathf.Min(u, 1f - u);
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edge / feather));
                var c = new Color(1f, 1f, 1f, alpha);
                pixels[x] = c;
                pixels[width + x] = c;
            }

            tex.SetPixels(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return tex;
        }

        static void DestroySafe(Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }
    }
}
