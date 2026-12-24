using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>What the drawn pages are put together with: children, pictures, places, and the ways things ease.</summary>
    public static class InkUi
    {
        public static readonly Color Cream = new Color(1f, 0.945f, 0.85f);
        public static readonly Color Gold = new Color(1f, 0.79f, 0.42f);
        public static readonly Color Night = new Color(0.035f, 0.05f, 0.115f);

        /// <summary>A canvas over the whole screen on which 1920 by 1080 always fits, whatever the screen's shape.</summary>
        public static Canvas Screen(GameObject on, int order)
        {
            var canvas = on.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
            var scaler = on.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return canvas;
        }

        public static T Child<T>(string name, Transform parent) where T : Component
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            return child.TryGetComponent(out T there) ? there : child.AddComponent<T>();
        }

        public static RectTransform Stretch(Component part)
        {
            var rect = (RectTransform)part.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        /// <summary>Around the middle of its parent.</summary>
        public static RectTransform Place(Component part, float x, float y, float width, float height)
        {
            var rect = (RectTransform)part.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        public static Image Picture(string name, Transform parent, Sprite sprite, Color color, float x, float y, float width, float height)
        {
            Image image = Child<Image>(name, parent);
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            image.enabled = sprite != null;
            Place(image, x, y, width, height);
            return image;
        }

        /// <summary>Puts only the alpha.</summary>
        public static void Fade(Graphic graphic, float alpha)
        {
            Color color = graphic.color;
            if (!Mathf.Approximately(color.a, alpha))
            {
                color.a = alpha;
                graphic.color = color;
            }
        }

        /// <summary>How far something has come that starts at <paramref name="from"/> and takes <paramref name="seconds"/>, 0 to 1.</summary>
        public static float Part(float time, float from, float seconds) => Mathf.Clamp01((time - from) / seconds);

        /// <summary>Fast, then settling.</summary>
        public static float Out(float t)
        {
            float left = 1f - Mathf.Clamp01(t);
            return 1f - left * left * left;
        }

        /// <summary>As <see cref="Out"/>, a little too far first.</summary>
        public static float OutBack(float t)
        {
            float left = Mathf.Clamp01(t) - 1f;
            return 1f + 2.7f * left * left * left + 1.7f * left * left;
        }

        public static float InOut(float t) => Mathf.SmoothStep(0f, 1f, t);
    }
}
