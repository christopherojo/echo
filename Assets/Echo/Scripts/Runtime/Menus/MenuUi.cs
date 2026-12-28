using Echo.Audio;
using Echo.Session;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// Builds Echo's menu screens in code using the palette and typography of docs/gameplay/menus/:
    /// deep midnight translucent strips (#091829c9), hairline warm-gold rules, warm cream ivory (#fff3d8) text,
    /// and warm gold (#ffda97) selection highlights.
    /// </summary>
    public static class MenuUi
    {
        public static readonly Color DeepNight = new Color(0.024f, 0.059f, 0.106f, 1f);
        public static readonly Color ItemColor = new Color(0.035f, 0.094f, 0.161f, 0.79f);
        public static readonly Color HighlightColor = new Color(0.141f, 0.204f, 0.275f, 0.92f);
        public static readonly Color SelectedColor = new Color(0.165f, 0.235f, 0.318f, 0.95f);
        public static readonly Color IvoryText = new Color(1f, 0.953f, 0.847f, 1f);
        public static readonly Color GoldAccent = new Color(1f, 0.855f, 0.592f, 1f);
        public static readonly Color SubtleRule = new Color(0.749f, 0.675f, 0.510f, 0.29f);
        public static readonly Color ActiveRule = new Color(0.871f, 0.718f, 0.471f, 0.95f);

        public const float ItemHeight = 54f;
        public const float ColumnWidth = 640f;
        const float NavSfxCooldown = 0.06f;

        static Font _font;
        static float _lastSelectSfxTime = -10f;
        static float _suppressSelectUntil = -10f;

        public static Font Font => _font != null ? _font : _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        /// <summary>Suppresses the next selection tick briefly so panel transitions don't double-fire with confirm/back cues.</summary>
        public static void SuppressSelectSfx(float duration = 0.09f)
        {
            _suppressSelectUntil = Time.unscaledTime + Mathf.Max(0f, duration);
        }

        public static void PlaySelectSfx()
        {
            float now = Time.unscaledTime;
            if (now < _suppressSelectUntil || now - _lastSelectSfxTime < NavSfxCooldown)
            {
                return;
            }

            _lastSelectSfxTime = now;
            SoundPlayer.PlayCue(lib => lib.MenuFocus, volume: 0.42f, pitchJitter: 0.025f, cooldown: NavSfxCooldown);
        }

        public static void PlayConfirmSfx()
        {
            SoundPlayer.PlayCue(lib => lib.MenuConfirm, volume: 0.50f, pitchJitter: 0.015f, cooldown: 0.05f);
        }

        public static void PlayBackSfx()
        {
            SoundPlayer.PlayCue(lib => lib.MenuBack, volume: 0.46f, pitchJitter: 0.015f, cooldown: 0.06f);
        }

        /// <summary>Creates an EventSystem using the Input System's default UI actions (any device navigates menus).</summary>
        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null || Object.FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
            var module = eventSystem.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        /// <summary>
        /// For a menu in which Enter can mean something else as well: from now on the menu's own module hears only a pad's A,
        /// and the menu says itself when Enter counts.
        /// </summary>
        public static void TakeEnterAway()
        {
            if (EventSystem.current == null || !EventSystem.current.TryGetComponent(out InputSystemUIInputModule module))
            {
                return;
            }

            var actions = ScriptableObject.CreateInstance<InputActionAsset>();
            InputAction submit = actions.AddActionMap("Menu").AddAction("Submit", InputActionType.Button, "<Gamepad>/buttonSouth");
            module.submit = InputActionReference.Create(submit);
            submit.Enable();
        }

        /// <summary>Esc, K or B. Never while somebody chooses a button.</summary>
        public static bool CancelPressedThisFrame()
        {
            if (MenuKeys.Choosing)
            {
                return false;
            }

            if (MenuKeys.BackPressedThisFrame)
            {
                return true;
            }

            var module = EventSystem.current != null ? EventSystem.current.currentInputModule as InputSystemUIInputModule : null;
            return module != null && module.cancel != null && module.cancel.action != null && module.cancel.action.WasPressedThisFrame();
        }

        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            var root = new GameObject(name, typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static Text CreateText(Transform parent, string name, string content, int fontSize, TextAnchor alignment, float height)
        {
            var text = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(parent, false);
            text.font = Font;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = IvoryText;
            text.text = content;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.008f, 0.02f, 0.045f, 0.85f);
            shadow.effectDistance = new Vector2(0f, -2f);
            if (height > 0f)
            {
                text.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            }

            return text;
        }

        public static Button CreateButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick, bool selectOnHover = true)
        {
            GameObject item = CreateItem(parent, label, selectOnHover, out Image topRule, out Image bottomRule);
            var button = item.AddComponent<Button>();
            Style(button);
            bool isBack = label == "Back";
            button.onClick.AddListener(() =>
            {
                if (!isBack)
                {
                    PlayConfirmSfx();
                }

                onClick?.Invoke();
            });
            Text text = CreateText(item.transform, "Label", label, 28, TextAnchor.MiddleCenter, 0f);
            Stretch(text.rectTransform, 0f);
            item.AddComponent<MenuItemVisual>().Bind(text, null, topRule, bottomRule);
            return button;
        }

        public static CycleRow CreateCycleRow(Transform parent, string label, System.Func<string> value, System.Action<int> step, float height = ItemHeight)
        {
            GameObject item = CreateItem(parent, label, true, out Image topRule, out Image bottomRule, height);
            var row = item.AddComponent<CycleRow>();
            Style(row);

            int fontSize = height < 50f ? 22 : 26;
            Text labelText = CreateText(item.transform, "Label", label, fontSize, TextAnchor.MiddleLeft, 0f);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(0.55f, 1f);
            labelRect.offsetMin = new Vector2(24f, 0f);
            labelRect.offsetMax = new Vector2(-6f, 0f);

            Text leftArrow = CreateCycleArrow(item.transform, "Left Arrow", "<", row, -1, 0.55f, 0.64f, fontSize + 2);
            Text valueText = CreateText(item.transform, "Value", string.Empty, fontSize, TextAnchor.MiddleCenter, 0f);
            RectTransform valueRect = valueText.rectTransform;
            valueRect.anchorMin = new Vector2(0.64f, 0f);
            valueRect.anchorMax = new Vector2(0.89f, 1f);
            valueRect.offsetMin = Vector2.zero;
            valueRect.offsetMax = Vector2.zero;
            Text rightArrow = CreateCycleArrow(item.transform, "Right Arrow", ">", row, 1, 0.89f, 0.98f, fontSize + 2);

            row.Initialize(valueText, value, step, usesDedicatedArrows: true);
            item.AddComponent<MenuItemVisual>().Bind(labelText, valueText, topRule, bottomRule, leftArrow, rightArrow);
            return row;
        }

        static Text CreateCycleArrow(Transform parent, string name, string glyph, CycleRow row, int direction, float minX, float maxX, int fontSize)
        {
            var holder = new GameObject(name, typeof(RectTransform), typeof(Image));
            holder.transform.SetParent(parent, false);
            var bg = holder.GetComponent<Image>();
            bg.color = new Color(1f, 0.855f, 0.592f, 0f);
            bg.raycastTarget = true;

            var rect = (RectTransform)holder.transform;
            rect.anchorMin = new Vector2(minX, 0.08f);
            rect.anchorMax = new Vector2(maxX, 0.92f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Text arrowText = CreateText(holder.transform, "Glyph", glyph, fontSize, TextAnchor.MiddleCenter, 0f);
            Stretch(arrowText.rectTransform, 0f);
            arrowText.fontStyle = FontStyle.Bold;
            arrowText.color = GoldAccent;

            holder.AddComponent<CycleArrowButton>().Bind(row, direction, bg, arrowText);
            return arrowText;
        }

        public static Button CreateButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick, bool selectOnHover, float height)
        {
            GameObject item = CreateItem(parent, label, selectOnHover, out Image topRule, out Image bottomRule, height);
            var button = item.AddComponent<Button>();
            Style(button);
            bool isBack = label == "Back";
            button.onClick.AddListener(() =>
            {
                if (!isBack)
                {
                    PlayConfirmSfx();
                }

                onClick?.Invoke();
            });
            int fontSize = height < 50f ? 24 : 28;
            Text text = CreateText(item.transform, "Label", label, fontSize, TextAnchor.MiddleCenter, 0f);
            Stretch(text.rectTransform, 0f);
            item.AddComponent<MenuItemVisual>().Bind(text, null, topRule, bottomRule);
            return button;
        }

        static GameObject CreateItem(Transform parent, string name, bool selectOnHover, out Image topRule, out Image bottomRule, float height = ItemHeight)
        {
            var item = new GameObject(name, typeof(RectTransform));
            item.transform.SetParent(parent, false);
            item.AddComponent<Image>().color = Color.white;
            item.AddComponent<LayoutElement>().preferredHeight = height;
            if (selectOnHover)
            {
                item.AddComponent<SelectOnHover>();
            }

            topRule = CreateRule(item.transform, "Top Rule", top: true);
            bottomRule = CreateRule(item.transform, "Bottom Rule", top: false);
            return item;
        }

        static Image CreateRule(Transform parent, string name, bool top)
        {
            var rule = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            rule.transform.SetParent(parent, false);
            rule.color = SubtleRule;
            rule.raycastTarget = false;
            RectTransform rect = rule.rectTransform;
            rect.anchorMin = new Vector2(0f, top ? 1f : 0f);
            rect.anchorMax = new Vector2(1f, top ? 1f : 0f);
            rect.pivot = new Vector2(0.5f, top ? 1f : 0f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, 1.5f);
            return rule;
        }

        static void Style(Selectable selectable)
        {
            ColorBlock colors = selectable.colors;
            colors.normalColor = ItemColor;
            colors.highlightedColor = HighlightColor;
            colors.selectedColor = SelectedColor;
            colors.pressedColor = SelectedColor * 0.85f;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            selectable.colors = colors;
            selectable.targetGraphic = selectable.GetComponent<Image>();
        }

        public static void Stretch(RectTransform rect, float horizontalPadding)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(horizontalPadding, 0f);
            rect.offsetMax = new Vector2(-horizontalPadding, 0f);
        }

        /// <summary>Highlights text and top/bottom hairline rules in warm gold when this menu strip is focused.</summary>
        sealed class MenuItemVisual : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
        {
            Text _primary;
            Text _secondary;
            Text _leftArrow;
            Text _rightArrow;
            Image _topRule;
            Image _bottomRule;
            bool _selected;
            bool _hovered;

            public void Bind(Text primary, Text secondary, Image topRule, Image bottomRule, Text leftArrow = null, Text rightArrow = null)
            {
                _primary = primary;
                _secondary = secondary;
                _topRule = topRule;
                _bottomRule = bottomRule;
                _leftArrow = leftArrow;
                _rightArrow = rightArrow;
                Apply();
            }

            void OnEnable()
            {
                _selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
                _hovered = false;
                Apply();
            }

            public void OnSelect(BaseEventData eventData)
            {
                bool newlySelected = !_selected;
                _selected = true;
                Apply();
                if (newlySelected)
                {
                    PlaySelectSfx();
                }
            }

            public void OnDeselect(BaseEventData eventData) { _selected = false; Apply(); }

            public void OnPointerEnter(PointerEventData eventData)
            {
                bool newlyHovered = !_hovered && !_selected;
                _hovered = true;
                Apply();
                if (newlyHovered)
                {
                    PlaySelectSfx();
                }
            }

            public void OnPointerExit(PointerEventData eventData) { _hovered = false; Apply(); }

            void Apply()
            {
                bool lit = _selected || _hovered;
                Color textCol = lit ? GoldAccent : IvoryText;
                Color ruleCol = lit ? ActiveRule : SubtleRule;
                if (_primary != null) _primary.color = textCol;
                if (_secondary != null) _secondary.color = textCol;
                if (_leftArrow != null) _leftArrow.color = lit ? GoldAccent : new Color(0.88f, 0.78f, 0.56f, 0.85f);
                if (_rightArrow != null) _rightArrow.color = lit ? GoldAccent : new Color(0.88f, 0.78f, 0.56f, 0.85f);
                if (_topRule != null) _topRule.color = ruleCol;
                if (_bottomRule != null) _bottomRule.color = ruleCol;
            }
        }

        /// <summary>Dedicated clickable &lt; / &gt; arrow target on a <see cref="CycleRow"/> so mouse clicks always step cleanly.</summary>
        sealed class CycleArrowButton : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
        {
            static readonly Color HoverFill = new Color(1f, 0.855f, 0.592f, 0.18f);
            static readonly Color IdleFill = new Color(1f, 0.855f, 0.592f, 0f);

            CycleRow _row;
            int _direction;
            Image _bg;
            Text _glyph;

            public void Bind(CycleRow row, int direction, Image bg, Text glyph)
            {
                _row = row;
                _direction = direction;
                _bg = bg;
                _glyph = glyph;
            }

            public void OnPointerClick(PointerEventData eventData)
            {
                if (eventData.button != PointerEventData.InputButton.Left || _row == null)
                {
                    return;
                }

                if (EventSystem.current != null)
                {
                    EventSystem.current.SetSelectedGameObject(_row.gameObject);
                }

                _row.Step(_direction);
                eventData.Use();
            }

            public void OnPointerEnter(PointerEventData eventData)
            {
                if (_bg != null) _bg.color = HoverFill;
                if (_glyph != null) _glyph.color = Color.white;
            }

            public void OnPointerExit(PointerEventData eventData)
            {
                if (_bg != null) _bg.color = IdleFill;
                if (_glyph != null) _glyph.color = GoldAccent;
            }
        }

        /// <summary>A button that is seldom needed: small, in the corner of the page.</summary>
        public static void TuckToBottomRight(Button button, Transform page, float wide)
        {
            button.transform.SetParent(page, false);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-34f, 28f);
            rect.sizeDelta = new Vector2(wide, 42f);
            Text label = button.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.fontSize = 23;
            }
        }
    }
}
