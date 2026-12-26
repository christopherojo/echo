using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// A settings row showing "Label    &lt; value &gt;". Left/right (stick, D-pad, arrow keys) change the value;
    /// clicking the dedicated &lt; or &gt; arrow buttons steps backward or forward respectively, and submit steps forward.
    /// </summary>
    public sealed class CycleRow : Selectable, ISubmitHandler, IPointerClickHandler
    {
        Text _value;
        Func<string> _getValue;
        Action<int> _step;
        bool _usesDedicatedArrows;

        /// <summary>What it shows may have changed: for a row that shows more than its value.</summary>
        public event Action Refreshed;

        /// <summary>Formatted display text including chevron brackets for tests and accessibility.</summary>
        public string ValueText => _getValue != null ? $"<   {_getValue()}   >" : (_value != null ? _value.text : string.Empty);

        public void Initialize(Text value, Func<string> getValue, Action<int> step, bool usesDedicatedArrows = false)
        {
            _value = value;
            _getValue = getValue;
            _step = step;
            _usesDedicatedArrows = usesDedicatedArrows;
            Refresh();
        }

        public void Step(int direction)
        {
            int dir = Math.Sign(direction);
            if (dir == 0)
            {
                dir = 1;
            }

            MenuUi.PlaySelectSfx();
            _step?.Invoke(dir);
            Refresh();
        }

        public void Refresh()
        {
            if (_value != null && _getValue != null)
            {
                _value.text = _usesDedicatedArrows ? _getValue() : $"<   {_getValue()}   >";
            }

            Refreshed?.Invoke();
        }

        public override void OnMove(AxisEventData eventData)
        {
            switch (eventData.moveDir)
            {
                case MoveDirection.Left:
                    Step(-1);
                    eventData.Use();
                    break;
                case MoveDirection.Right:
                    Step(1);
                    eventData.Use();
                    break;
                default:
                    base.OnMove(eventData);
                    break;
            }
        }

        public void OnSubmit(BaseEventData eventData)
        {
            Step(1);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(gameObject);
            }

            var rect = (RectTransform)transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, eventData.pressEventCamera, out Vector2 local);
            // Measure against the right-side value column midpoint (76% of row width) so clicking the left half of
            // the value area steps backward (-1) instead of accidentally stepping forward.
            float valueMidX = rect.rect.xMin + rect.rect.width * 0.76f;
            float valueStartX = rect.rect.xMin + rect.rect.width * 0.54f;
            int direction = (local.x >= valueStartX && local.x < valueMidX) ? -1 : 1;
            Step(direction);
        }
    }
}
