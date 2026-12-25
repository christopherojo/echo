using UnityEngine;
using UnityEngine.UI;

namespace Echo.Bosses
{
    /// <summary>What is left of the double, in the colour of whoever it is just now. It empties from both ends, like a picture in a mirror. No words.</summary>
    public sealed class DoubleBar : MonoBehaviour
    {
        [SerializeField] Image _fill;

        public bool IsShown => gameObject.activeSelf;
        public float Shown => _fill.rectTransform.anchorMax.x - _fill.rectTransform.anchorMin.x;

        public void Show(float share, Color color)
        {
            share = Mathf.Clamp01(share);
            _fill.rectTransform.anchorMin = new Vector2(0.5f - share * 0.5f, 0f);
            _fill.rectTransform.anchorMax = new Vector2(0.5f + share * 0.5f, 1f);
            _fill.color = color;
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
