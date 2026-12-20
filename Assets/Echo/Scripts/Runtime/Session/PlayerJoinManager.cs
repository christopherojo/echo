using System.Collections.Generic;
using Echo.Player;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echo.Session
{
    /// <summary>
    /// Owns the local party: spawns player 1 with every device, lets a second player join or leave from another
    /// device, keeps each player's device list current and keeps the shared camera's target group in sync.
    /// </summary>
    public sealed class PlayerJoinManager : MonoBehaviour
    {
        const string SessionMap = "Session";

        [SerializeField] PlayerController _playerPrefab;
        [SerializeField] InputActionAsset _controls;
        [SerializeField] PartyConfig _partyConfig;
        [SerializeField] Transform _spawnPoint;
        [SerializeField] CinemachineTargetGroup _targetGroup;
        [SerializeField] Transform _cameraTransform;

        readonly PlayerDeviceRoster _roster = new PlayerDeviceRoster();
        readonly List<PlayerController> _players = new List<PlayerController>(PlayerDeviceRoster.MaxPlayers);
        InputActionAsset _sessionActions;
        InputAction _join;
        InputAction _leave;

        public IReadOnlyList<PlayerController> Players => _players;

        /// <summary>Order of the checkpoint the spawn point was last moved to; -1 at the level start.</summary>
        public int CheckpointOrder { get; private set; } = -1;

        /// <summary>
        /// Moves the party's spawn point to a checkpoint, for every current and future player. Ignored unless
        /// <paramref name="order"/> is further along than the current checkpoint. Returns true if it moved.
        /// </summary>
        public bool SetCheckpoint(Vector3 position, int order)
        {
            if (order <= CheckpointOrder)
            {
                return false;
            }

            CheckpointOrder = order;
            _spawnPoint.position = position;
            foreach (PlayerController player in _players)
            {
                player.SetRespawnPoint(position);
            }

            return true;
        }

        void Awake()
        {
            // Join/leave listen to every device; gameplay actions are per player.
            _sessionActions = Instantiate(_controls);
            InputActionMap session = _sessionActions.FindActionMap(SessionMap, throwIfNotFound: true);
            _join = session.FindAction("Join", throwIfNotFound: true);
            _leave = session.FindAction("Leave", throwIfNotFound: true);

            _roster.StartSolo(InputSystem.devices);
            SpawnPlayer(0, _spawnPoint.position, _spawnPoint.rotation);
            RefreshDevices();
        }

        void OnEnable()
        {
            _join.performed += OnJoin;
            _leave.performed += OnLeave;
            _sessionActions.FindActionMap(SessionMap).Enable();
            InputSystem.onDeviceChange += OnDeviceChange;
        }

        void OnDisable()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
            if (_sessionActions == null)
            {
                return;
            }

            _sessionActions.FindActionMap(SessionMap).Disable();
            _join.performed -= OnJoin;
            _leave.performed -= OnLeave;
        }

        void OnDestroy()
        {
            Destroy(_sessionActions);
        }

        void OnJoin(InputAction.CallbackContext context)
        {
            if (GamePause.IsPaused || !_roster.TryJoin(context.control.device, out int playerIndex))
            {
                return;
            }

            Transform anchor = _players[0].transform;
            Vector3 side = _cameraTransform != null
                ? Vector3.ProjectOnPlane(_cameraTransform.right, Vector3.up).normalized
                : Vector3.right;
            SpawnPlayer(playerIndex, anchor.position + side * _partyConfig.JoinSpawnOffset, anchor.rotation);
            RefreshDevices();
        }

        void OnLeave(InputAction.CallbackContext context)
        {
            int playerIndex = _roster.PlayerIndexOf(context.control.device);
            if (GamePause.IsPaused || !_roster.TryLeave(playerIndex))
            {
                return;
            }

            PlayerController leaving = _players[playerIndex];
            _players.RemoveAt(playerIndex);
            _targetGroup.RemoveMember(leaving.transform);
            Destroy(leaving.gameObject);
            RefreshDevices();
        }

        void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            switch (change)
            {
                case InputDeviceChange.Added:
                case InputDeviceChange.Reconnected:
                    _roster.AddDevice(device);
                    RefreshDevices();
                    break;
                case InputDeviceChange.Removed:
                case InputDeviceChange.Disconnected:
                    _roster.RemoveDevice(device);
                    RefreshDevices();
                    break;
            }
        }

        void SpawnPlayer(int playerIndex, Vector3 position, Quaternion rotation)
        {
            PlayerController player = Instantiate(_playerPrefab, position, rotation);
            player.Initialize(playerIndex, new PlayerInputSource(_controls), _cameraTransform, _players, _partyConfig, _spawnPoint.position);
            _players.Insert(playerIndex, player);
            _targetGroup.AddMember(player.transform, 1f, _partyConfig.CameraFramingRadius);
        }

        void RefreshDevices()
        {
            for (int i = 0; i < _players.Count; i++)
            {
                _players[i].InputSource.SetDevices(_roster.DevicesFor(i));
            }
        }
    }
}
