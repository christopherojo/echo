using UnityEngine;
using UnityEngine.EventSystems;

namespace Echo.Menus
{
    /// <summary>Pointing at a menu item selects it, so mouse and controller share one highlight.</summary>
    public sealed class SelectOnHover : MonoBehaviour, IPointerEnterHandler
    {
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(gameObject);
            }
        }
    }
}
