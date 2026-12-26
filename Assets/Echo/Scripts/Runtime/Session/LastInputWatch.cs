using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Echo.Session
{
    /// <summary>
    /// Notes every frame which devices are used (<see cref="LastInput"/>), before anybody asks. The mouse pointer is there while
    /// the mouse is used and gone as soon as somebody takes a pad or the keys.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class LastInputWatch : MonoBehaviour
    {
        /// <summary>A knock against the table is not somebody taking the mouse (pixels in a frame).</summary>
        const float Moved = 3f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            var watch = new GameObject("Last Input");
            DontDestroyOnLoad(watch);
            watch.AddComponent<LastInputWatch>();
        }

        void Update()
        {
            bool others = false;
            bool mouse = false;
            double now = Time.realtimeSinceStartupAsDouble;
            for (int i = 0; i < InputSystem.devices.Count; i++)
            {
                InputDevice device = InputSystem.devices[i];
                switch (device)
                {
                    case Mouse one:
                        bool clicked = one.leftButton.isPressed || one.rightButton.isPressed || one.middleButton.isPressed;
                        mouse |= clicked || one.delta.ReadValue().sqrMagnitude > Moved * Moved;
                        if (clicked)
                        {
                            LastInput.Note(one, now);
                        }

                        break;
                    case Keyboard keys when keys.anyKey.isPressed:
                        LastInput.Note(keys, now);
                        others = true;
                        break;
                    case Gamepad pad when IsUsed(pad):
                        LastInput.Note(pad, now);
                        others = true;
                        break;
                }
            }

            if (mouse != others)
            {
                Cursor.visible = mouse;
            }
        }

        /// <summary>Any button, or a stick or the cross pushed: those count as buttons too.</summary>
        static bool IsUsed(Gamepad pad)
        {
            for (int i = 0; i < pad.allControls.Count; i++)
            {
                if (pad.allControls[i] is ButtonControl button && button.isPressed)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
