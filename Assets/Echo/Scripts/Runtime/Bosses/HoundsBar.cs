using UnityEngine;
using UnityEngine.UI;

namespace Echo.Bosses
{
    /// <summary>
    /// One bar in two halves, Dawn's gold on the left and Dusk's blue on the right, both emptying toward the middle. In the half of a
    /// fallen one its strength comes back pale while it wakes. No words. Its object is off when no fight is on.
    /// </summary>
    public sealed class HoundsBar : MonoBehaviour
    {
        const float Memory = 0.3f;

        [Tooltip("Dawn's, then Dusk's.")]
        [SerializeField] Image[] _fills = new Image[0];
        [SerializeField] Color[] _colors = { new Color(1f, 0.74f, 0.3f), new Color(0.3f, 0.86f, 0.9f) };

        public bool IsShown => gameObject.activeSelf;

        /// <summary>How much of a half is filled (0 to 1).</summary>
        public float Shown(int half) => half == 0 ? 1f - _fills[0].rectTransform.anchorMin.x : _fills[1].rectTransform.anchorMax.x;

        /// <param name="fraction">What is left of this one, or what it will have when it wakes.</param>
        /// <param name="waking">It is down.</param>
        /// <param name="solid">False: only a memory of it is here.</param>
        public void Show(int half, float fraction, bool waking, bool solid)
        {
            RectTransform fill = _fills[half].rectTransform;
            fraction = Mathf.Clamp01(fraction);
            fill.anchorMin = new Vector2(half == 0 ? 1f - fraction : 0f, 0f);
            fill.anchorMax = new Vector2(half == 0 ? 1f : fraction, 1f);
            Color color = waking ? Color.Lerp(_colors[half], Color.white, 0.6f) : _colors[half];
            color.a = !solid ? Memory : waking ? 0.55f + 0.3f * Mathf.Sin(Time.time * 9f) : 1f;
            _fills[half].color = color;
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
