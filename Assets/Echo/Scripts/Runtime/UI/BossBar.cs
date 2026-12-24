using Echo.Session;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// A boss's bar at the bottom of the HUD. Its object is off when no fight is on. Upgrades existing scene bars in
    /// place with a deep-midnight frame, warm-gold border, trailing damage-drain chip bar, big-hit flash and phase
    /// notch hairlines so no scene rebuild is needed.
    /// </summary>
    public sealed class BossBar : MonoBehaviour
    {
        static readonly Color32 FrameColor = new Color32(0x06, 0x13, 0x26, 0xE6);
        static readonly Color32 OuterShadowColor = new Color32(0x02, 0x06, 0x0D, 0xB8);
        static readonly Color32 GoldBorderColor = new Color32(0xDE, 0xB7, 0x78, 0xFF);
        static readonly Color32 HealthColor = new Color32(0xB8, 0x2A, 0x2A, 0xFF);
        static readonly Color32 HealthSheenColor = new Color32(0xEB, 0xA8, 0x52, 0x5E);
        static readonly Color32 ChipColor = new Color32(0xFA, 0xEE, 0xCC, 0xEC);
        static readonly Color32 FlashColor = new Color32(0xFF, 0xF2, 0xD2, 0x00);
        static readonly Color32 NotchMinorColor = new Color32(0xDE, 0xB7, 0x78, 0x55);
        static readonly Color32 NotchMajorColor = new Color32(0xDE, 0xB7, 0x78, 0x8C);
        static readonly Color32 TitleColor = new Color32(0xF6, 0xED, 0xDA, 0xFF);

        const float BorderThickness = 1.5f;
        const float TrackInset = 3f;

        static readonly float[] PhaseNotches = { 1f / 3f, 0.5f, 2f / 3f };

        [SerializeField] RectTransform _fill;

        readonly BossBarState _state = new BossBarState();
        RectTransform _chipFill;
        Image _flashOverlay;
        Text _title;
        bool _visualsReady;
        bool _wasPositiveShown;
        bool _defeatTriggered;

        public bool IsShown => gameObject.activeSelf;
        public float Shown => _fill != null ? _fill.anchorMax.x : _state.CurrentFraction;
        public float ChipShown => _chipFill != null ? _chipFill.anchorMax.x : Shown;
        public BossBarState State => _state;

        void Awake()
        {
            EnsureVisuals();
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _state.Tick(Time.deltaTime);
            ApplyState();
        }

        /// <param name="fraction">What is left, 0 to 1.</param>
        public void Show(float fraction)
        {
            EnsureVisuals();
            bool wasHidden = !gameObject.activeSelf;
            if (wasHidden)
            {
                _state.Snap(fraction);
            }
            else
            {
                _state.SetFraction(fraction);
            }

            ApplyState();
            gameObject.SetActive(true);

            // Trigger victory only when a live boss bar actually reaches 0 (never on Hide() / party wipe).
            if (fraction > 0f)
            {
                _wasPositiveShown = true;
                _defeatTriggered = false;
            }
            else if (_wasPositiveShown && !_defeatTriggered)
            {
                _defeatTriggered = true;
                _wasPositiveShown = false;
                BossVictoryOverlay.Trigger(_title != null ? _title.text : string.Empty, gameObject);
            }
        }

        /// <summary>Updates the displayed health fraction without changing active state.</summary>
        public void SetFraction(float fraction)
        {
            EnsureVisuals();
            _state.SetFraction(fraction);
            ApplyState();
        }

        /// <summary>Sets or updates the optional boss title above the bar.</summary>
        public void SetTitle(string title)
        {
            EnsureVisuals();
            if (_title != null)
            {
                _title.text = title ?? string.Empty;
            }
        }

        public void Hide()
        {
            _wasPositiveShown = false;
            gameObject.SetActive(false);
        }

        void ApplyState()
        {
            if (_fill != null)
            {
                _fill.anchorMax = new Vector2(_state.CurrentFraction, 1f);
            }

            if (_chipFill != null)
            {
                _chipFill.anchorMax = new Vector2(_state.ChipFraction, 1f);
            }

            if (_flashOverlay != null)
            {
                Color color = FlashColor;
                color.a = _state.FlashAlpha;
                _flashOverlay.color = color;
            }
        }

        void EnsureVisuals()
        {
            if (_visualsReady)
            {
                return;
            }

            _visualsReady = true;
            var root = transform as RectTransform;
            if (root == null)
            {
                return;
            }

            EnsureShadow(root);
            Image back = EnsureBack(root);
            EnsureFill(root, back.transform.GetSiblingIndex());
            _chipFill = EnsureChip(root, _fill);
            EnsureSheenAndFlash(_fill);
            EnsurePhaseNotches(root);
            EnsureBorder(root);
            _title = EnsureTitle(root);
        }

        static void EnsureShadow(RectTransform root)
        {
            Transform existing = root.Find("Outer Shadow");
            if (existing != null)
            {
                return;
            }

            Image shadow = CreateImage("Outer Shadow", root, OuterShadowColor);
            RectTransform rect = shadow.rectTransform;
            rect.offsetMin = new Vector2(-3f, -3f);
            rect.offsetMax = new Vector2(3f, 3f);
            rect.SetAsFirstSibling();
        }

        static Image EnsureBack(RectTransform root)
        {
            Transform existing = root.Find("Back");
            Image back = existing != null ? existing.GetComponent<Image>() : null;
            if (back == null)
            {
                back = CreateImage("Back", root, FrameColor);
                back.rectTransform.offsetMin = Vector2.zero;
                back.rectTransform.offsetMax = Vector2.zero;
            }
            else
            {
                back.color = FrameColor;
                back.raycastTarget = false;
            }

            int shadowIndex = root.Find("Outer Shadow") != null ? 1 : 0;
            back.transform.SetSiblingIndex(shadowIndex);
            return back;
        }

        void EnsureFill(RectTransform root, int backIndex)
        {
            if (_fill == null)
            {
                Transform existing = root.Find("Health");
                _fill = existing != null ? existing as RectTransform : null;
            }

            if (_fill == null)
            {
                Image fillImage = CreateImage("Health", root, HealthColor);
                _fill = fillImage.rectTransform;
                _fill.offsetMin = new Vector2(TrackInset, TrackInset);
                _fill.offsetMax = new Vector2(-TrackInset, -TrackInset);
            }
            else
            {
                Image fillImage = _fill.GetComponent<Image>();
                if (fillImage != null)
                {
                    fillImage.color = HealthColor;
                    fillImage.raycastTarget = false;
                }
            }

            _fill.anchorMin = Vector2.zero;
            _fill.SetSiblingIndex(Mathf.Min(root.childCount - 1, backIndex + 1));
        }

        static RectTransform EnsureChip(RectTransform root, RectTransform fill)
        {
            Transform existing = root.Find("Chip");
            Image chip = existing != null ? existing.GetComponent<Image>() : null;
            if (chip == null)
            {
                chip = CreateImage("Chip", root, ChipColor);
            }
            else
            {
                chip.color = ChipColor;
                chip.raycastTarget = false;
            }

            RectTransform chipRect = chip.rectTransform;
            chipRect.anchorMin = Vector2.zero;
            chipRect.anchorMax = new Vector2(fill.anchorMax.x, 1f);
            chipRect.offsetMin = fill.offsetMin;
            chipRect.offsetMax = fill.offsetMax;
            chipRect.SetSiblingIndex(fill.GetSiblingIndex());
            return chipRect;
        }

        void EnsureSheenAndFlash(RectTransform fill)
        {
            if (fill.Find("Health Sheen") == null)
            {
                Image sheen = CreateImage("Health Sheen", fill, HealthSheenColor);
                RectTransform sheenRect = sheen.rectTransform;
                sheenRect.anchorMin = new Vector2(0f, 0.62f);
                sheenRect.anchorMax = Vector2.one;
                sheenRect.offsetMin = Vector2.zero;
                sheenRect.offsetMax = Vector2.zero;
            }

            Transform existingFlash = fill.Find("Hit Flash");
            _flashOverlay = existingFlash != null ? existingFlash.GetComponent<Image>() : null;
            if (_flashOverlay == null)
            {
                _flashOverlay = CreateImage("Hit Flash", fill, FlashColor);
            }
            else
            {
                _flashOverlay.color = FlashColor;
                _flashOverlay.raycastTarget = false;
            }
        }

        static void EnsurePhaseNotches(RectTransform root)
        {
            for (int i = 0; i < PhaseNotches.Length; i++)
            {
                float fraction = PhaseNotches[i];
                bool major = Mathf.Abs(fraction - 0.5f) < 0.01f;
                string notchName = $"Phase Notch {Mathf.RoundToInt(fraction * 100f)}";
                Transform existing = root.Find(notchName);
                Image notch = existing != null ? existing.GetComponent<Image>() : null;
                if (notch == null)
                {
                    notch = CreateImage(notchName, root, major ? NotchMajorColor : NotchMinorColor);
                }

                RectTransform rect = notch.rectTransform;
                rect.anchorMin = new Vector2(fraction, 0f);
                rect.anchorMax = new Vector2(fraction, 1f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                float width = major ? 2f : 1f;
                float insetY = major ? 1f : TrackInset;
                rect.sizeDelta = new Vector2(width, -insetY * 2f);
                rect.anchoredPosition = Vector2.zero;
            }
        }

        static void EnsureBorder(RectTransform root)
        {
            EnsureEdge(root, "Border Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, BorderThickness));
            EnsureEdge(root, "Border Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, BorderThickness));
            EnsureEdge(root, "Border Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(BorderThickness, 0f));
            EnsureEdge(root, "Border Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
                new Vector2(BorderThickness, 0f));
        }

        static void EnsureEdge(RectTransform root, string name, Vector2 min, Vector2 max, Vector2 pivot, Vector2 size)
        {
            Transform existing = root.Find(name);
            Image edge = existing != null ? existing.GetComponent<Image>() : null;
            if (edge == null)
            {
                edge = CreateImage(name, root, GoldBorderColor);
            }
            else
            {
                edge.color = GoldBorderColor;
                edge.raycastTarget = false;
            }

            RectTransform rect = edge.rectTransform;
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
        }

        static Text EnsureTitle(RectTransform root)
        {
            Transform existing = root.Find("Name");
            Text title = existing != null ? existing.GetComponent<Text>() : null;
            if (title == null)
            {
                title = new GameObject("Name", typeof(RectTransform)).AddComponent<Text>();
                title.rectTransform.SetParent(root, false);
                title.rectTransform.anchorMin = new Vector2(0f, 1f);
                title.rectTransform.anchorMax = new Vector2(1f, 1f);
                title.rectTransform.pivot = new Vector2(0.5f, 0f);
                title.rectTransform.anchoredPosition = new Vector2(0f, 4f);
                title.rectTransform.sizeDelta = new Vector2(0f, 34f);
                title.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                title.fontSize = 24;
                title.fontStyle = FontStyle.Bold;
                title.alignment = TextAnchor.LowerCenter;
                title.horizontalOverflow = HorizontalWrapMode.Overflow;
                title.raycastTarget = false;
            }

            title.color = TitleColor;
            Outline outline = title.GetComponent<Outline>();
            if (outline == null)
            {
                outline = title.gameObject.AddComponent<Outline>();
            }

            outline.effectColor = FrameColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            title.transform.SetAsLastSibling();
            return title;
        }

        static Image CreateImage(string name, RectTransform parent, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = Vector2.zero;
            image.rectTransform.offsetMax = Vector2.zero;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
    }
}
