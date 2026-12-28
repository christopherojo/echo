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

        /// <summary>
        /// What player 1 began with on the start page: nobody else joins with it, whatever else they give away. Null where
        /// nobody was asked.
        /// </summary>
        public InputDevice First { get; set; }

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
        /// Whether somebody could join with it: there is room, and nobody plays with it yet, or whoever has it keeps another. Not with
        /// what player 1 began with, nor with the keys of somebody who joined with them.
        /// </summary>
        public bool MayJoin(InputDevice device)
        {
            if (_players.Count == 0 || _players.Count >= MaxPlayers || First != null && SameGroup(First, device))
            {
                return false;
            }

            int owner = PlayerIndexOf(device);
            return owner < 0 ? _unassigned.Contains(device)
                : (owner == 0 || device is Gamepad) && _players[owner].Exists(owned => !SameGroup(owned, device));
        }

        /// <summary>Moves <paramref name="device"/>'s group from whoever has it, or from nobody, to a new player, if it may (<see cref="MayJoin"/>).</summary>
        public bool TryJoin(InputDevice device, out int playerIndex)
        {
            playerIndex = -1;
            if (!MayJoin(device))
            {
                return false;
            }

            int owner = PlayerIndexOf(device);
            List<InputDevice> from = owner < 0 ? _unassigned : _players[owner];
            var group = from.FindAll(owned => SameGroup(owned, device));
            from.RemoveAll(group.Contains);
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

            if (owner < 0 && device is Gamepad)
            {
                // Two play, and one of them has only the keys: they may use both.
                owner = _players.FindIndex(devices => !devices.Exists(owned => owned is Gamepad));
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
