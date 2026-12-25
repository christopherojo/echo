using System.Collections.Generic;
using System.Linq;
using Echo.Audio;
using Echo.Combat;
using Echo.Echoes;
using Echo.Player;
using Echo.Progression;
using Echo.Vfx;
using Echo.World;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echo.Session
{
    /// <summary>
    /// Owns the local party: spawns player 1 with every device, lets a second player join or leave from another
    /// device, keeps each player's device list current and keeps the shared camera's target group in sync. A party that
    /// travelled here from another stage (<see cref="PartyHandoff"/>) arrives as it left.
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
        readonly StageStats _stats = new StageStats();
        InputActionAsset _sessionActions;
        InputAction _join;
        InputAction _leave;

        public IReadOnlyList<PlayerController> Players => _players;

        /// <summary>Per-player combat and survival tally for the current stage.</summary>
        public StageStats Stats => _stats;

        /// <summary>Shared co-op party config (colours, framing, separation).</summary>
        public PartyConfig PartyConfig => _partyConfig;

        /// <summary>Order of the checkpoint the spawn point was last moved to; -1 at the level start.</summary>
        public int CheckpointOrder { get; private set; } = -1;

        /// <summary>
        /// Moves the party's spawn point to a checkpoint, for every current and future player. Ignored unless
        /// <paramref name="order"/> is further along than the current checkpoint. Returns true if it moved.
        /// </summary>
        /// <param name="again">Another one just as far along will do too: open ground without a first and a last.</param>
        public bool SetCheckpoint(Vector3 position, int order, bool again = false)
        {
            if (order < CheckpointOrder || order == CheckpointOrder && (!again || _spawnPoint.position == position))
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
            StageStats.Bind(_stats);
            MoveLedger.Current.BeginStage(gameObject.scene.name);
            SoundPlayer.Attach(gameObject);
            // Join/leave listen to every device; gameplay actions are per player.
            _sessionActions = Instantiate(_controls);
            InputActionMap session = _sessionActions.FindActionMap(SessionMap, throwIfNotFound: true);
            _join = session.FindAction("Join", throwIfNotFound: true);
            _leave = session.FindAction("Leave", throwIfNotFound: true);

            PartyState arriving = PartyHandoff.For(gameObject.scene.name);
            if (arriving != null && arriving.Members.Count > 0)
            {
                Arrive(arriving);
            }
            else
            {
                _roster.StartSolo(InputSystem.devices);
                SpawnPlayer(0, _spawnPoint.position, _spawnPoint.rotation);
            }

            RefreshDevices();
            Echo.Tutorial.AbilityGuide.Attach(this);
            CoopTetherVfx.Attach(this);
            EchoSynergyVfx.Attach(gameObject);
        }

        /// <summary>Everyone who left the last stage, side by side, with the health, echoes and devices they had.</summary>
        void Arrive(PartyState party)
        {
            _roster.Restore(party.Members.Select(member => (IReadOnlyList<InputDevice>)member.Devices), InputSystem.devices);
            for (int i = 0; i < _roster.PlayerCount; i++)
            {
                Vector3 beside = _spawnPoint.right * ((i - (_roster.PlayerCount - 1) * 0.5f) * _partyConfig.JoinSpawnOffset);
                PlayerController player = SpawnPlayer(i, _spawnPoint.position + beside, _spawnPoint.rotation);
                PartyMember member = party.Members[i];
                if (member.Health.HasValue)
                {
                    player.Life.Health.Set(member.Health.Value);
                }

                if (member.EchoParts.HasValue && player.TryGetComponent(out EchoCaster caster))
                {
                    caster.Charges.Restore(member.EchoParts.Value);
                }
            }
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
            StageStats.Unbind(_stats);
            Destroy(_sessionActions);
        }

        void OnJoin(InputAction.CallbackContext context)
        {
            if (GamePause.IsPaused || StageTravel.IsTravelling || !_roster.TryJoin(context.control.device, out int playerIndex))
            {
                return;
            }

            Transform anchor = _players[0].transform;
            Vector3 right = _cameraTransform != null ? _cameraTransform.right : Vector3.right;
            Vector3 position = JoinPlacement.Choose(anchor.position, right, _partyConfig.JoinSpawnOffset, _spawnPoint.position,
                candidate => IsSafeSpawn(candidate, anchor.position));
            SpawnPlayer(playerIndex, position, anchor.rotation);
            RefreshDevices();
        }

        /// <summary>
        /// Ground under the spot, room for a player's capsule, and nothing solid between it and player 1 (so a join
        /// never lands behind a rail or wall, or over a drop).
        /// </summary>
        bool IsSafeSpawn(Vector3 candidate, Vector3 anchor)
        {
            var capsule = _playerPrefab.GetComponent<CharacterController>();
            float radius = capsule != null ? capsule.radius : 0.4f;
            float height = capsule != null ? capsule.height : 1.8f;
            const float probe = 1f;
            if (!Physics.Raycast(candidate + Vector3.up * probe, Vector3.down, out RaycastHit ground, probe + 1f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || ground.normal.y < 0.7f)
            {
                return false;
            }

            Vector3 feet = ground.point;
            Vector3 bottom = feet + Vector3.up * (radius + 0.05f);
            Vector3 top = feet + Vector3.up * Mathf.Max(radius + 0.05f, height - radius);
            if (Physics.CheckCapsule(bottom, top, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            Vector3 eye = Vector3.up * (height * 0.5f);
            return !Physics.Linecast(anchor + eye, feet + eye, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        void OnLeave(InputAction.CallbackContext context)
        {
            int playerIndex = _roster.PlayerIndexOf(context.control.device);
            if (GamePause.IsPaused || StageTravel.IsTravelling || !_roster.TryLeave(playerIndex))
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

        PlayerController SpawnPlayer(int playerIndex, Vector3 position, Quaternion rotation)
        {
            PlayerController player = Instantiate(_playerPrefab, position, rotation);
            var input = new PlayerInputSource(_controls);
            if (StageTravel.IsTravelling)
            {
                // Still behind the picture: stand still until the run in.
                input.Scripted = Vector2.zero;
            }

            player.Initialize(playerIndex, input, _cameraTransform, _players, _partyConfig, _spawnPoint.position);
            _stats.MarkJoined(playerIndex);
            SharedProgression prog = JourneyProgression.Current;
            prog.EnsurePlayerCaughtUp(playerIndex);
            player.ApplyUpgrades(prog.UpgradesFor(playerIndex), grantNew: false);
            _players.Insert(playerIndex, player);
            _targetGroup.AddMember(player.transform, 1f, _partyConfig.CameraFramingRadius);
            return player;
        }

        void RefreshDevices()
        {
            for (int i = 0; i < _players.Count; i++)
            {
                _players[i].InputSource.SetDevices(_roster.DevicesFor(i));
            }

            PartyHandoff.For(gameObject.scene.name)?.Follow(_roster);
        }
    }
}
