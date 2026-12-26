using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace Echo.Session
{
    /// <summary>The players at the pages between two stages: each with their own button, and whether they are ready (<see cref="ReadyUp"/>).</summary>
    public sealed class ReadyParty : IDisposable
    {
        readonly ConfirmButton[] _buttons;
        readonly Func<int, IReadOnlyList<InputDevice>> _devices;
        readonly float _beat;

        /// <param name="devices">What the player of a seat holds now; null for "anything that is plugged in".</param>
        public ReadyParty(int seats, float beat, Func<int, IReadOnlyList<InputDevice>> devices)
        {
            _buttons = new ConfirmButton[seats];
            for (int i = 0; i < seats; i++)
            {
                _buttons[i] = new ConfirmButton();
            }

            _devices = devices;
            _beat = beat;
            Ask();
        }

        public int Seats => _buttons.Length;

        public ReadyUp Ready { get; private set; }

        /// <summary>The buttons are shown, and a press means "ready". Before that it means nothing here.</summary>
        public bool Open { get; set; }

        /// <summary>The seat whose readiness changed this frame, or -1.</summary>
        public int Changed { get; private set; }

        public ConfirmButton Button(int seat) => _buttons[seat];

        /// <summary>Asks everybody anew, for the next page.</summary>
        public void Ask()
        {
            Ready = new ReadyUp(_buttons.Length, _beat);
            Open = false;
            Changed = -1;
        }

        public void Tick(float deltaTime)
        {
            Changed = -1;
            for (int i = 0; i < _buttons.Length; i++)
            {
                _buttons[i].Follow(_devices(i));
                Ready.SetHere(i, _buttons[i].HasDevice);
                bool takesBack = _buttons[i].BackPressedThisFrame && Ready.IsReady(i);
                if (Open && (_buttons[i].PressedThisFrame || takesBack) && Ready.Toggle(i))
                {
                    Changed = i;
                }
            }

            Ready.Tick(deltaTime);
        }

        public void Dispose()
        {
            foreach (ConfirmButton button in _buttons)
            {
                button.Dispose();
            }
        }
    }
}
