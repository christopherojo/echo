using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Echo.Menus
{
    /// <summary>
    /// Moves the column of a page that is longer than the screen, so that the row one is on can always be seen with some of what
    /// comes after it. The wheel of the mouse moves it, too. A page that fits stays where it is.
    /// </summary>
    public sealed class MenuScroll : MonoBehaviour
    {
        /// <summary>Kept free above the first row and below the last.</summary>
        const float Edge = 40f;
        const float Ahead = 130f;
        const float Quick = 14f;
        const float WheelStep = 150f;

        RectTransform _column;
        GameObject _on;
        float _wanted;
        float _now;
        float _room;
        float _tall;

        public static void Attach(RectTransform page, RectTransform column) => page.gameObject.AddComponent<MenuScroll>()._column = column;

        void OnEnable()
        {
            _on = null;
            _wanted = _now = _room = _tall = 0f;
        }

        void LateUpdate()
        {
            float room = ((RectTransform)transform).rect.height, tall = _column.rect.height;
            float most = Mathf.Max(0f, (tall + 2f * Edge - room) * 0.5f);
            if (_on == null || !Mathf.Approximately(room, _room) || !Mathf.Approximately(tall, _tall))
            {
                // It begins at its top; also anew once its rows are laid out, or when the screen has another shape.
                (_room, _tall, _on) = (room, tall, null);
                _wanted = _now = -most;
            }

            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected != null && selected != _on)
            {
                bool byKeys = !SelectOnHover.JustNow;
                _on = selected;
                if (byKeys && selected.transform.parent == _column)
                {
                    float at = ((RectTransform)selected.transform).localPosition.y, half = room * 0.5f - Ahead;
                    // The column's own middle is its pivot: a row at height "at" is seen at at + _wanted.
                    _wanted = Mathf.Clamp(_wanted, -half - at, half - at);
                }
            }

            float wheel = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
            if (wheel != 0f)
            {
                _wanted -= Mathf.Sign(wheel) * WheelStep;
            }

            _wanted = Mathf.Clamp(_wanted, -most, most);
            _now = Mathf.Lerp(_now, _wanted, 1f - Mathf.Exp(-Quick * Time.unscaledDeltaTime));
            _column.anchoredPosition = new Vector2(_column.anchoredPosition.x, _now);
        }
    }
}
