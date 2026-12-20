using UnityEngine.EventSystems;

namespace Echo.Session
{
    /// <summary>
    /// When mouse clicks belong to the UI or a tool, not to the sword: the pointer is over a menu or button, or a tool
    /// (training-ground enemy placement) has captured the mouse. Game-wide, like the pointer itself.
    /// </summary>
    public static class PointerGameplayBlock
    {
        /// <summary>A tool wants every mouse click (set while placing enemies).</summary>
        public static bool Captured { get; set; }

        public static bool Blocked =>
            Captured || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject());

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            Captured = false;
        }
    }
}
