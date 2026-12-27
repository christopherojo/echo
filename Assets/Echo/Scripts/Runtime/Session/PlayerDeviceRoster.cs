using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace Echo.Session
{
    /// <summary>
    /// Decides which input devices belong to which player.
    /// Solo: player 1 owns every supported device, so keyboard and controller both drive the same character.
    /// Co-op: a join press on a device moves that device's group (keyboard+mouse, or one gamepad) to a new player.
    /// See D6 in docs/DECISIONS.md.
    /// </summary>
    public sealed class PlayerDeviceRoster
    {
        public const int MaxPlayers = 4;

        readonly List<List<InputDevice>> _players = new List<List<InputDevice>>();
        readonly List<InputDevice> _unassigned = new List<InputDevice>();

        public int PlayerCount => _players.Count;

        public static bool IsSupported(InputDevice device) => device is Keyboard || device is Mouse || device is Gamepad;

        public IReadOnlyList<InputDevice> DevicesFor(int playerIndex) => _players[playerIndex];

        public void StartSolo(IEnumerable<InputDevice> devices)
        {
            _players.Clear();
            _unassigned.Clear();
            var playerOne = new List<InputDevice>();
            foreach (InputDevice device in devices)
            {
                if (IsSupported(device) && !playerOne.Contains(device))
                {
                    playerOne.Add(device);
                }
            }

            _players.Add(playerOne);
        }

        /// <summary>
        /// Brings back an earlier party: each player keeps the devices they had that are still connected. Anything new goes
        /// where it would if it had just been plugged in.
        /// </summary>
        public void Restore(IEnumerable<IReadOnlyList<InputDevice>> groups, IEnumerable<InputDevice> connected)
        {
            _players.Clear();
            _unassigned.Clear();
            var here = new List<InputDevice>(connected);
            foreach (IReadOnlyList<InputDevice> group in groups)
            {
                if (_players.Count == MaxPlayers)
                {
                    break;
                }

                var devices = new List<InputDevice>();
                foreach (InputDevice device in group)
                {
                    if (here.Contains(device) && PlayerIndexOf(device) < 0)
                    {
                        devices.Add(device);
                    }
                }

                _players.Add(devices);
            }

            foreach (InputDevice device in here)
            {
                AddDevice(device);
            }
        }

        public int PlayerIndexOf(InputDevice device)
        {
            for (int i = 0; i < _players.Count; i++)
            {
                if (_players[i].Contains(device))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// Moves <paramref name="device"/>'s group from player 1 to a new player, or gives them one that nobody plays with yet.
        /// Refused when the roster is full, the device is another player's, or player 1 would be left without any device.
        /// </summary>
        public bool TryJoin(InputDevice device, out int playerIndex)
        {
            playerIndex = -1;
            if (_players.Count == 0 || _players.Count >= MaxPlayers)
            {
                return false;
            }

            if (_unassigned.Remove(device))
            {
                _players.Add(new List<InputDevice> { device });
                playerIndex = _players.Count - 1;
                return true;
            }

            if (PlayerIndexOf(device) != 0)
            {
                return false;
            }

            List<InputDevice> playerOne = _players[0];
            var group = playerOne.FindAll(owned => SameGroup(owned, device));
            if (group.Count == playerOne.Count)
            {
                return false;
            }

            playerOne.RemoveAll(group.Contains);
            _players.Add(group);
            playerIndex = _players.Count - 1;
            return true;
        }

        /// <summary>Removes a joined player and returns their devices to player 1. Player 1 cannot leave.</summary>
        public bool TryLeave(int playerIndex)
        {
            if (playerIndex <= 0 || playerIndex >= _players.Count)
            {
                return false;
            }

            _players[0].AddRange(_players[playerIndex]);
            _players.RemoveAt(playerIndex);
            GiveBackUnassigned();
            return true;
        }

        /// <summary>Takes away the seat of somebody who has nothing left to play with. Everybody after them moves up by one.</summary>
        public bool CloseUp(int emptySeat)
        {
            if (_players.Count < 2 || emptySeat < 0 || emptySeat >= _players.Count || _players[emptySeat].Count > 0)
            {
                return false;
            }

            _players.RemoveAt(emptySeat);
            GiveBackUnassigned();
            return true;
        }

        /// <summary>Alone again, player 1 has everything that is there.</summary>
        void GiveBackUnassigned()
        {
            if (_players.Count == 1)
            {
                _players[0].AddRange(_unassigned);
                _unassigned.Clear();
            }
        }

        /// <summary>Assigns a newly connected device. Returns the receiving player index, or -1 if held unassigned or ignored.</summary>
        public int AddDevice(InputDevice device)
        {
            if (_players.Count == 0 || !IsSupported(device) || PlayerIndexOf(device) >= 0 || _unassigned.Contains(device))
            {
                return -1;
            }

            int owner = OwnerOfGroup(device);
            if (owner < 0 && _players.Count == 1)
            {
                owner = 0;
            }

            if (owner < 0)
            {
                owner = _players.FindIndex(devices => devices.Count == 0);
            }

            if (owner < 0)
            {
                _unassigned.Add(device);
                return -1;
            }

            _players[owner].Add(device);
            return owner;
        }

        /// <summary>Forgets a disconnected device. Returns the player that lost it, or -1.</summary>
        public int RemoveDevice(InputDevice device)
        {
            _unassigned.Remove(device);
            int owner = PlayerIndexOf(device);
            if (owner >= 0)
            {
                _players[owner].Remove(device);
            }

            return owner;
        }

        int OwnerOfGroup(InputDevice device)
        {
            for (int i = 0; i < _players.Count; i++)
            {
                foreach (InputDevice owned in _players[i])
                {
                    if (SameGroup(owned, device))
                    {
                        return i;
                    }
                }
            }

            return -1;
        }

        static bool SameGroup(InputDevice a, InputDevice b)
        {
            return a == b || (IsKeyboardOrMouse(a) && IsKeyboardOrMouse(b));
        }

        static bool IsKeyboardOrMouse(InputDevice device) => device is Keyboard || device is Mouse;
    }
}
