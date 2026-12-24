using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>One line of the HUD on a dark strip cut to its words, readable over pale walls. Gone when it has none.</summary>
    public sealed class Caption : MonoBehaviour
    {
        [SerializeField] Text _text;

        [Tooltip("Dark strip left round the words: beside them (x) and above and below (y).")]
        [SerializeField] Vector2 _margin = new Vector2(30f, 10f);

        /// <summary>The words on screen, or nothing.</summary>
        public string Shown => gameObject.activeSelf ? _text.text : "";

        public void Show(string words)
        {
            _text.text = words;
            if (words.Length > 0)
            {
                ((RectTransform)transform).sizeDelta = new Vector2(_text.preferredWidth, _text.preferredHeight) + _margin * 2f;
            }

            gameObject.SetActive(words.Length > 0);
        }

        /// <summary>Creates a dark-backed runtime caption strip under <paramref name="parent"/>.</summary>
        public static Caption CreateRuntime(Transform parent, string name, Vector2 anchor, Vector2 offset, int fontSize = 28)
        {
            var strip = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Caption));
            strip.transform.SetParent(parent, false);
            Image bg = strip.GetComponent<Image>();
            bg.color = new Color(0.08f, 0.06f, 0.11f, 0.78f);
            bg.raycastTarget = false;

            var rect = (RectTransform)strip.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = offset;

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(strip.transform, false);
            Text label = textGo.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize;
            label.fontStyle = FontStyle.Bold;
            label.color = new Color(1f, 0.96f, 0.88f);
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;

            var textRect = (RectTransform)textGo.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;

            Caption caption = strip.GetComponent<Caption>();
            caption._text = label;
            caption.Show("");
            return caption;
        }
    }
}
