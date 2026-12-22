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
    }
}
