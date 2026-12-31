using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Echo.Session
{
    /// <summary>
    /// Notes every frame which devices are used (<see cref="LastInput"/>), before anybody asks. The mouse pointer is there while
    /// the mouse is used and gone as soon as somebody takes a pad or the keys. One pad that is there twice is found out here, and
    /// only one of the two stays (<see cref="PadTwins"/>).
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class LastInputWatch : MonoBehaviour
    {
        /// <summary>A knock against the table is not somebody taking the mouse (pixels in a frame).</summary>
        public const float Moved = 3f;

        readonly Dictionary<(int First, int Second), PadTwins> _twins = new Dictionary<(int First, int Second), PadTwins>();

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

            LookForTwins();
        }

        void LookForTwins()
        {
            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                for (int k = 0; k < Gamepad.all.Count; k++)
                {
                    Gamepad first = Gamepad.all[i], second = Gamepad.all[k];
                    if (!PadTwins.CouldBe(first, second))
                    {
                        continue;
                    }

                    (int, int) both = (first.deviceId, second.deviceId);
                    if (!_twins.TryGetValue(both, out PadTwins twins))
                    {
                        _twins[both] = twins = new PadTwins();
                    }

                    twins.Look(first, second, Time.unscaledDeltaTime);
                    if (twins.AreOne)
                    {
                        // Forgotten first: nobody has lost the pad they play with.
                        Debug.Log($"[Echo] {second.displayName} is {first.displayName} once more, and is left out.");
                        _twins.Remove(both);
                        LastInput.Forget(second);
                        InputSystem.RemoveDevice(second);
                        return;
                    }
                }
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
