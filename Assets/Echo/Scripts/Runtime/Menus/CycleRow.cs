using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// A settings row showing "Label    &lt; value &gt;". Left/right (stick, D-pad, arrow keys) change the value;
    /// submit or clicking the right half steps forward, clicking the left half steps back.
    /// </summary>
    public sealed class CycleRow : Selectable, ISubmitHandler, IPointerClickHandler
    {
        Text _value;
        Func<string> _getValue;
        Action<int> _step;

        public string ValueText => _value != null ? _value.text : string.Empty;

        public void Initialize(Text value, Func<string> getValue, Action<int> step)
        {
            _value = value;
            _getValue = getValue;
            _step = step;
            Refresh();
        }

        public void Step(int direction)
        {
            MenuUi.PlaySelectSfx();
            _step?.Invoke(direction);
            Refresh();
        }

        public void Refresh()
        {
            if (_value != null && _getValue != null)
            {
                _value.text = $"<   {_getValue()}   >";
            }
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

            var rect = (RectTransform)transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, eventData.pressEventCamera, out Vector2 local);
            Step(local.x < rect.rect.center.x ? -1 : 1);
        }
    }
}
