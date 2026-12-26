using Echo.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Bosses
{
    /// <summary>
    /// What is left of the double, in the colour of whoever it is just now. It empties from both ends, like a picture in a mirror. What a
    /// blow took stays pale for a moment, the frame lights up while it stands open, and marks show where its next part begins. No words.
    /// </summary>
    public sealed class DoubleBar : MonoBehaviour
    {
        static readonly Color Trail = new Color(1f, 0.97f, 0.9f), Quiet = new Color(0.55f, 0.45f, 0.75f, 0.55f), Bare = new Color(1f, 0.94f, 1f, 1f);

        [SerializeField] Image _fill;

        [Tooltip("What was just lost, behind the fill.")]
        [SerializeField] Image _lost;

        [Tooltip("Behind everything, a little larger than the bar.")]
        [SerializeField] Image _frame;
        [SerializeField] RectTransform _row;

        readonly BossBarState _state = new BossBarState(chipHold: 0.45f, chipDrainRate: 0.3f);
        float _shaken, _lit;

        public bool IsShown => gameObject.activeSelf;
        public float Shown => _fill.rectTransform.anchorMax.x - _fill.rectTransform.anchorMin.x;

        /// <param name="open">It takes the whole of a blow now.</param>
        public void Show(float share, Color color, bool open, float dt)
        {
            share = Mathf.Clamp01(share);
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
                _state.Snap(share);
                _shaken = _lit = 0f;
            }

            // The deeper the blow, the more the bar shakes.
            _shaken = Mathf.Max(Mathf.MoveTowards(_shaken, 0f, dt / 0.3f), Mathf.Clamp01((_state.CurrentFraction - share) * 60f));
            _state.SetFraction(share);
            _state.Tick(dt);
            Fit(_fill, share);
            Fit(_lost, _state.ChipFraction);
            _fill.color = color;
            _lost.color = Trail;
            _lit = Mathf.MoveTowards(_lit, open ? 1f : 0f, dt / 0.12f);
            _frame.color = Color.Lerp(Quiet, Bare, _lit);
            _row.anchoredPosition = new Vector2(0f, 5f * _shaken * Mathf.Sin(_shaken * 40f));
        }

        static void Fit(Image image, float share)
        {
            image.rectTransform.anchorMin = new Vector2(0.5f - share * 0.5f, 0f);
            image.rectTransform.anchorMax = new Vector2(0.5f + share * 0.5f, 1f);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
