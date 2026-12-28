using System.Collections.Generic;
using Echo.Session;
using UnityEngine.InputSystem;

namespace Echo.Menus
{
    /// <summary>
    /// What stands on the left and on the right of the page of the buttons (<see cref="ButtonsPage"/>), and whose it is. One alone
    /// has both: the keys on the left, a pad on the right. Of two, each has the side they sit on and nothing on the other one; it
    /// shows what they play with, a pad's buttons always from their own set.
    /// </summary>
    public sealed class ButtonSides
    {
        public const int Left = 0;
        public const int Right = 1;
        public const int Count = 2;

        readonly bool[] _keys = new bool[Count];
        readonly bool[] _pad = new bool[Count];
        readonly bool[] _onPad = new bool[Count];
        int _alone;

        /// <summary>Whether two have the page between them.</summary>
        public bool AreTwo { get; private set; }

        /// <summary>One alone, and which side they begin on.</summary>
        public void Begin(int side)
        {
            AreTwo = false;
            _alone = side;
        }

        /// <param name="seats">The devices of each who is there; fewer than two, or null: one alone.</param>
        /// <returns>Whether there are two now and one before, or the other way round.</returns>
        public bool Sit(IReadOnlyList<IReadOnlyList<InputDevice>> seats)
        {
            bool before = AreTwo;
            AreTwo = seats != null && seats.Count >= Count;
            for (int player = 0; AreTwo && player < Count; player++)
            {
                _keys[player] = _pad[player] = false;
                foreach (InputDevice device in seats[player])
                {
                    _keys[player] |= device is Keyboard;
                    _pad[player] |= device is Gamepad;
                }

                // Whoever has no keys, or has just lost their pad, doesn't get the other one's keyboard.
                _onPad[player] = !_keys[player] || LastInput.UsedPad(seats[player]);
            }

            return before != AreTwo;
        }

        /// <summary>The side this player is on.</summary>
        public int SideOf(int player) => AreTwo ? player : _alone;

        /// <summary>Which column of a <see cref="ButtonPlan"/> stands there.</summary>
        public int ColumnAt(int side) => AreTwo ? ButtonPlan.ColumnOf(side, _onPad[side]) : side == Left ? ButtonPlan.Keys : ButtonPlan.Pad;

        /// <summary>Whether that player may go there and change something.</summary>
        public bool May(int player, int side) => !AreTwo || player == side;

        /// <summary>To the other side; only for one alone.</summary>
        /// <returns>Whether anything changed.</returns>
        public bool Go(int side)
        {
            if (AreTwo || side == _alone)
            {
                return false;
            }

            _alone = side;
            return true;
        }

        /// <summary>Whether that player has this column to save and to put back, seen now or not.</summary>
        public bool Owns(int player, int column) => !AreTwo ? column != ButtonPlan.SecondPad
            : column == ButtonPlan.Keys ? _keys[player] : column == ButtonPlan.ColumnOf(player, pad: true) && (_pad[player] || !_keys[player]);
    }
}
