using Echo.Session;
using UnityEngine;

namespace Echo.UI
{
    /// <summary>
    /// For a boss that moves a plain bar of its own (the Mill Hare): draws <see cref="BossBarInk"/> over it and follows how
    /// full the plain one is.
    /// </summary>
    public sealed class BrushedBar : MonoBehaviour
    {
        readonly BossBarState _state = new BossBarState();
        RectTransform _fill;
        BossBarInk _ink;

        /// <param name="fill">The part of it whose right anchor is what is left.</param>
        /// <param name="marks">Where the boss changes, as in <see cref="BossBar.SetMarks"/>.</param>
        public static BrushedBar Dress(RectTransform bar, RectTransform fill, params float[] marks)
        {
            if (bar == null || fill == null || bar.TryGetComponent(out BrushedBar _))
            {
                return null;
            }

            BrushedBar brushed = bar.gameObject.AddComponent<BrushedBar>();
            brushed._fill = fill;
            brushed._ink = new BossBarInk(bar);
            brushed._ink.SetMarks(marks);
            return brushed;
        }

        void OnEnable() => _state.Reset();

        void LateUpdate()
        {
            if (_ink == null || GamePause.IsPaused)
            {
                return;
            }

            _state.SetFraction(_fill.anchorMax.x);
            _state.Tick(Time.deltaTime);
            _ink.Show(_state);
        }
    }
}
