using UnityEngine;
using UnityEngine.EventSystems;

namespace Echo.Menus
{
    /// <summary>Pointing at a menu item selects it, so mouse and controller share one highlight.</summary>
    public sealed class SelectOnHover : MonoBehaviour, IPointerEnterHandler
    {
        static int _frame = -10;

        /// <summary>The mouse has chosen in this frame or the one before: the page must not move away under it.</summary>
        public static bool JustNow => Time.frameCount - _frame <= 1;

        public void OnPointerEnter(PointerEventData eventData)
        {
            // A page that moves under a mouse that lies still chooses nothing.
            if (EventSystem.current != null && eventData.delta != Vector2.zero)
            {
                _frame = Time.frameCount;
                EventSystem.current.SetSelectedGameObject(gameObject);
            }
        }
    }
}
