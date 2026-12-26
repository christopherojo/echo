using UnityEngine;

namespace Echo.Menus
{
    /// <summary>
    /// For a page that is built anew each time it is opened: once it is closed it is thrown away (<see cref="MenuPanel.Close"/>).
    /// While another page only lies over it, it stays.
    /// </summary>
    public sealed class GoneWhenClosed : MonoBehaviour
    {
    }
}
