using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>Builds the placeholder menu look in code: canvases, panels, buttons and option rows.</summary>
    public static class MenuUi
    {
        public static readonly Color ItemColor = new Color(0.16f, 0.18f, 0.22f, 0.95f);
        public static readonly Color HighlightColor = new Color(0.28f, 0.42f, 0.56f, 1f);
        public static readonly Color SelectedColor = new Color(0.2f, 0.6f, 0.85f, 1f);

        public const float ItemHeight = 56f;
        public const float ColumnWidth = 720f;

        static Font _font;

        public static Font Font => _font != null ? _font : _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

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

        public static bool CancelPressedThisFrame()
        {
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
            text.color = Color.white;
            text.text = content;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            if (height > 0f)
            {
                text.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            }

            return text;
        }

        public static Button CreateButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick, bool selectOnHover = true)
        {
            GameObject item = CreateItem(parent, label, selectOnHover);
            var button = item.AddComponent<Button>();
            Style(button);
            button.onClick.AddListener(onClick);
            Text text = CreateText(item.transform, "Label", label, 30, TextAnchor.MiddleCenter, 0f);
            Stretch(text.rectTransform, 0f);
            return button;
        }

        public static CycleRow CreateCycleRow(Transform parent, string label, System.Func<string> value, System.Action<int> step)
        {
            GameObject item = CreateItem(parent, label, true);
            var row = item.AddComponent<CycleRow>();
            Style(row);
            Text labelText = CreateText(item.transform, "Label", label, 28, TextAnchor.MiddleLeft, 0f);
            Stretch(labelText.rectTransform, 24f);
            Text valueText = CreateText(item.transform, "Value", string.Empty, 28, TextAnchor.MiddleRight, 0f);
            Stretch(valueText.rectTransform, 24f);
            row.Initialize(valueText, value, step);
            return row;
        }

        static GameObject CreateItem(Transform parent, string name, bool selectOnHover)
        {
            var item = new GameObject(name, typeof(RectTransform));
            item.transform.SetParent(parent, false);
            item.AddComponent<Image>().color = Color.white;
            item.AddComponent<LayoutElement>().preferredHeight = ItemHeight;
            if (selectOnHover)
            {
                item.AddComponent<SelectOnHover>();
            }
            return item;
        }

        static void Style(Selectable selectable)
        {
            ColorBlock colors = selectable.colors;
            colors.normalColor = ItemColor;
            colors.highlightedColor = HighlightColor;
            colors.selectedColor = SelectedColor;
            colors.pressedColor = SelectedColor * 0.8f;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.05f;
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
    }
}
