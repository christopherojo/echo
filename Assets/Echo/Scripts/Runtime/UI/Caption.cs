using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// Editorial world-prompt ribbon matching <c>AbilityGuide</c>: horizontally feathered dark-ink backdrop,
    /// warm-gold top and bottom hairlines, subtle flanking gold diamond crests, crisp outlined warm-ivory text,
    /// automatic width fit, and clean vertical clearance above <c>AbilityGuide</c>.
    /// Upgrades existing scene captions in place with no scene rebuild required.
    /// </summary>
    public sealed class Caption : MonoBehaviour
    {
        static readonly Color32 InkRibbonColor = new Color32(0x06, 0x0E, 0x1D, 0xCC);
        static readonly Color32 GoldHairlineColor = new Color32(0xDE, 0xB7, 0x78, 0xD4);
        static readonly Color32 CrestDiamondColor = new Color32(0xFF, 0xEC, 0xA2, 0xE0);
        static readonly Color32 IvoryTextColor = new Color32(0xF6, 0xED, 0xDA, 0xFF);
        static readonly Color32 TextOutlineColor = new Color32(0x03, 0x06, 0x0E, 0xEB);

        /// <summary>Minimum bottom-edge clearance (1080p reference px) so bottom-anchored captions sit cleanly above AbilityGuide's 38..76 px band.</summary>
        public const float MinBottomClearance = 92f;

        /// <summary>Recommended bottom-edge offset for bottom-anchored runtime captions.</summary>
        public const float DefaultBottomOffset = 94f;

        const float DefaultHorizontalPadding = 72f;
        const float DefaultVerticalPadding = 10f;
        const float MinRibbonWidth = 340f;
        const float MaxRibbonWidth = 1520f;
        const float MinRibbonHeight = 46f;
        const float HairlineThickness = 1.5f;
        const float CrestSize = 7f;
        const float CrestInset = 34f;
        const float FadeInSpeed = 8f;
        const float FadeOutSpeed = 9f;

        [SerializeField] Text _text;

        [Tooltip("Minimum dark-ink padding around the words: beside them (x) and above and below (y).")]
        [SerializeField] Vector2 _margin = new Vector2(30f, 10f);

        Image _backdrop;
        CanvasGroup _canvasGroup;
        Texture2D _ribbonTexture;
        Sprite _ribbonSprite;
        Texture2D _hairlineTexture;
        Sprite _hairlineSprite;

        string _shown = string.Empty;
        bool _targetVisible;
        float _fadeAlpha;
        bool _visualsReady;

        /// <summary>The words currently on screen, or empty when hidden or fading out.</summary>
        public string Shown => gameObject.activeSelf && _targetVisible ? _shown : string.Empty;

        /// <summary>Current visual fade alpha of the ribbon (0..1).</summary>
        public float FadeAlpha => _canvasGroup != null ? _canvasGroup.alpha : _fadeAlpha;

        /// <summary>Root rect of the caption ribbon.</summary>
        public RectTransform RibbonRect => transform as RectTransform;

        /// <summary>Feathered dark-ink backdrop image.</summary>
        public Image Backdrop => _backdrop;

        /// <summary>Primary warm-ivory caption text.</summary>
        public Text Label => _text;

        void Awake()
        {
            EnsureVisuals();
            if (string.IsNullOrEmpty(_shown) && _text != null && !string.IsNullOrEmpty(_text.text) && gameObject.activeSelf)
            {
                _shown = _text.text;
                _targetVisible = true;
                _fadeAlpha = 1f;
                ApplyAlpha();
            }
        }

        void Update()
        {
            if (!_visualsReady)
            {
                return;
            }

            StepFade(Time.unscaledDeltaTime);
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

        /// <summary>Shows <paramref name="words"/> on the editorial ribbon, or hides it when empty.</summary>
        public void Show(string words)
        {
            EnsureVisuals();
            string next = words ?? string.Empty;
            if (next.Length > 0)
            {
                bool wasVisible = gameObject.activeSelf && _targetVisible;
                _shown = next;
                _targetVisible = true;
                if (_text != null)
                {
                    _text.text = next;
                }

                UpdateRibbonLayout();
                if (!gameObject.activeSelf)
                {
                    gameObject.SetActive(true);
                }

                if (!Application.isPlaying)
                {
                    _fadeAlpha = 1f;
                }
                else if (!wasVisible && _fadeAlpha <= 0.005f)
                {
                    _fadeAlpha = 0f;
                }

                ApplyAlpha();
                return;
            }

            _shown = string.Empty;
            _targetVisible = false;

            if (!Application.isPlaying || !gameObject.activeSelf || _fadeAlpha <= 0.005f)
            {
                _fadeAlpha = 0f;
                ApplyAlpha();
                if (_text != null)
                {
                    _text.text = string.Empty;
                }

                if (gameObject.activeSelf)
                {
                    gameObject.SetActive(false);
                }
            }
        }

        /// <summary>Advances the editorial fade-in/out smoothly by <paramref name="deltaTime"/> seconds.</summary>
        public void StepFade(float deltaTime)
        {
            if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime <= 0f)
            {
                ApplyAlpha();
                return;
            }

            float target = _targetVisible ? 1f : 0f;
            float speed = _targetVisible ? FadeInSpeed : FadeOutSpeed;
            _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, target, speed * deltaTime);
            ApplyAlpha();

            if (!_targetVisible && _fadeAlpha <= 0.005f)
            {
                _fadeAlpha = 0f;
                ApplyAlpha();
                if (_text != null)
                {
                    _text.text = string.Empty;
                }

                if (gameObject.activeSelf)
                {
                    gameObject.SetActive(false);
                }
            }
        }

        /// <summary>Ensures feathered dark-ink backdrop, warm-gold hairlines, diamond crests, and text outline exist.</summary>
        public void EnsureVisuals()
        {
            if (_visualsReady)
            {
                return;
            }

            _visualsReady = true;

            if (_text == null)
            {
                _text = GetComponentInChildren<Text>(includeInactive: true);
            }

            _ribbonTexture = CreateHorizontalFeatherTexture(256, featherFraction: 0.16f, "CaptionRibbonTex");
            _ribbonSprite = Sprite.Create(_ribbonTexture, new Rect(0f, 0f, _ribbonTexture.width, _ribbonTexture.height), new Vector2(0.5f, 0.5f));
            _ribbonSprite.hideFlags = HideFlags.DontSave;

            _hairlineTexture = CreateHorizontalFeatherTexture(256, featherFraction: 0.22f, "CaptionHairlineTex");
            _hairlineSprite = Sprite.Create(_hairlineTexture, new Rect(0f, 0f, _hairlineTexture.width, _hairlineTexture.height), new Vector2(0.5f, 0.5f));
            _hairlineSprite.hideFlags = HideFlags.DontSave;

            _backdrop = GetComponent<Image>();
            if (_backdrop == null)
            {
                _backdrop = gameObject.AddComponent<Image>();
            }

            _backdrop.sprite = _ribbonSprite;
            _backdrop.type = Image.Type.Simple;
            _backdrop.color = InkRibbonColor;
            _backdrop.raycastTarget = false;

            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
            {
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;

            var rect = transform as RectTransform;
            if (rect != null)
            {
                EnsureHairline("Gold Border Top", rect, top: true);
                EnsureHairline("Gold Border Bottom", rect, top: false);
                EnsureCrestDiamond("Crest Left", rect, left: true);
                EnsureCrestDiamond("Crest Right", rect, left: false);
            }

            if (_text != null)
            {
                StyleLabel(_text);
            }
        }

        /// <summary>Creates an editorial runtime caption ribbon under <paramref name="parent"/>.</summary>
        public static Caption CreateRuntime(Transform parent, string name, Vector2 anchor, Vector2 offset, int fontSize = 28)
        {
            var strip = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Caption));
            strip.transform.SetParent(parent, false);

            var rect = (RectTransform)strip.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = offset;

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(strip.transform, false);
            Text label = textGo.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize;
            label.fontStyle = FontStyle.Bold;
            label.color = IvoryTextColor;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;

            Caption caption = strip.GetComponent<Caption>();
            caption._text = label;
            caption.EnsureVisuals();
            caption.EnforceBottomClearance(rect);
            caption.Show(string.Empty);
            return caption;
        }

        void UpdateRibbonLayout()
        {
            var rect = transform as RectTransform;
            if (rect == null)
            {
                return;
            }

            float horizontalPad = Mathf.Max(_margin.x, DefaultHorizontalPadding);
            float verticalPad = Mathf.Max(_margin.y, DefaultVerticalPadding);

            float preferredWidth = _text != null ? _text.preferredWidth : 0f;
            float preferredHeight = _text != null ? _text.preferredHeight : 28f;

            float width = Mathf.Clamp(preferredWidth + horizontalPad * 2f, MinRibbonWidth, MaxRibbonWidth);
            float height = Mathf.Max(preferredHeight + verticalPad * 2f, MinRibbonHeight);
            rect.sizeDelta = new Vector2(width, height);

            if (_text != null)
            {
                RectTransform textRect = _text.rectTransform;
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = new Vector2(horizontalPad * 0.5f, 0f);
                textRect.offsetMax = new Vector2(-horizontalPad * 0.5f, 0f);
                _text.transform.SetAsLastSibling();
            }

            EnforceBottomClearance(rect);
        }

        void EnforceBottomClearance(RectTransform rect)
        {
            if (rect == null || rect.anchorMin.y > 0.01f || rect.anchorMax.y > 0.01f)
            {
                return;
            }

            float bottomEdge = rect.anchoredPosition.y - rect.sizeDelta.y * rect.pivot.y;
            if (bottomEdge < MinBottomClearance)
            {
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, MinBottomClearance + rect.sizeDelta.y * rect.pivot.y);
            }
        }

        void ApplyAlpha()
        {
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = _fadeAlpha;
            }
        }

        void StyleLabel(Text label)
        {
            if (label.font == null)
            {
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            label.fontStyle = FontStyle.Bold;
            label.color = IvoryTextColor;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;

            Outline outline = label.GetComponent<Outline>();
            if (outline == null)
            {
                outline = label.gameObject.AddComponent<Outline>();
            }

            outline.effectColor = TextOutlineColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            RectTransform textRect = label.rectTransform;
            float inset = Mathf.Max(_margin.x, DefaultHorizontalPadding) * 0.5f;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(inset, 0f);
            textRect.offsetMax = new Vector2(-inset, 0f);
            label.transform.SetAsLastSibling();
        }

        void EnsureHairline(string hairlineName, RectTransform parent, bool top)
        {
            Transform existing = parent.Find(hairlineName);
            Image image = existing != null ? existing.GetComponent<Image>() : null;
            if (image == null)
            {
                var go = new GameObject(hairlineName, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                image = go.GetComponent<Image>();
            }

            image.sprite = _hairlineSprite;
            image.type = Image.Type.Simple;
            image.color = GoldHairlineColor;
            image.raycastTarget = false;

            var rect = (RectTransform)image.transform;
            rect.anchorMin = new Vector2(0.04f, top ? 1f : 0f);
            rect.anchorMax = new Vector2(0.96f, top ? 1f : 0f);
            rect.pivot = new Vector2(0.5f, top ? 1f : 0f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, HairlineThickness);
        }

        static void EnsureCrestDiamond(string crestName, RectTransform parent, bool left)
        {
            Transform existing = parent.Find(crestName);
            Image image = existing != null ? existing.GetComponent<Image>() : null;
            if (image == null)
            {
                var go = new GameObject(crestName, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                image = go.GetComponent<Image>();
            }

            image.color = CrestDiamondColor;
            image.raycastTarget = false;

            var rect = (RectTransform)image.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(left ? 0f : 1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(left ? CrestInset : -CrestInset, 0f);
            rect.sizeDelta = new Vector2(CrestSize, CrestSize);
            rect.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        static Texture2D CreateHorizontalFeatherTexture(int width, float featherFraction, string textureName)
        {
            var tex = new Texture2D(width, 2, TextureFormat.RGBA32, mipChain: false)
            {
                name = textureName,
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
