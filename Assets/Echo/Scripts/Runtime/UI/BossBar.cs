using UnityEngine;

namespace Echo.UI
{
    /// <summary>A boss's bar at the bottom of the HUD. Its object is off when no fight is on.</summary>
    public sealed class BossBar : MonoBehaviour
    {
        [SerializeField] RectTransform _fill;

        public bool IsShown => gameObject.activeSelf;
        public float Shown => _fill.anchorMax.x;

        /// <param name="fraction">What is left, 0 to 1.</param>
        public void Show(float fraction)
        {
            _fill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
