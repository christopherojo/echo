using System.Collections.Generic;
using System.Linq;
using Echo.Audio;
using Echo.Bosses;
using Echo.Combat;
using Echo.Echoes;
using Echo.Level;
using Echo.Player;
using Echo.Progression;
using Echo.Story;
using Echo.Vfx;
using Echo.World;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Echo.Session
{
    /// <summary>
    /// Owns the local party: spawns player 1 with every device, lets up to three more join from other devices and leave again
    /// by holding a button, notices when the pad somebody plays with is gone, keeps each player's device list current and keeps the shared camera's target group in sync. A party that
    /// travelled here from another stage (<see cref="PartyHandoff"/>) arrives with the same players and devices, and like every party
    /// that begins a stage with full health, one flask and no echo; only Continue gives back what they had at the checkpoint.
    /// </summary>
    public sealed class PlayerJoinManager : MonoBehaviour
    {
        const string SessionMap = "Session";

        /// <summary>How long the camera takes to bring somebody back into the picture whom it had left behind (s).</summary>
        const float ReframeTime = 0.8f;

        /// <summary>How long the button has to be held to leave (s): nobody goes by a slip of the thumb.</summary>
        public const float LeaveHold = 1f;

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
        readonly bool[] _padLost = new bool[PlayerDeviceRoster.MaxPlayers];
        HoldToSkip _leaving = new HoldToSkip(LeaveHold);
        bool _shutIn;
        Pose _beginning;

        // What each place in the party begins with instead of a fresh start: what they had at the checkpoint, or when they left.
        readonly SavedRest[] _had = new SavedRest[PlayerDeviceRoster.MaxPlayers];
        readonly SavedRest[] _hadKept = new SavedRest[PlayerDeviceRoster.MaxPlayers];

        /// <summary>How far whoever joined last has held the button to leave, 0 to 1.</summary>
        public float LeaveShare => _leaving.Share;

        /// <summary>Whose pad was pulled out while they played with it, until it is back or somebody goes on without it; otherwise -1.</summary>
        public int PadLostBy => System.Array.IndexOf(_padLost, true);

        public IReadOnlyList<PlayerController> Players => _players;

        /// <summary>Whom the camera has to show before the others, as they are looking for the way; null for nobody.</summary>
        public PlayerController Favoured { get; set; }

        const float BesideFavoured = 0.35f;

        /// <summary>Per-player combat and survival tally for the current stage.</summary>
        public StageStats Stats => _stats;

        /// <summary>Shared co-op party config (colours, framing, separation).</summary>
        public PartyConfig PartyConfig => _partyConfig;

        /// <summary>Order of the checkpoint the spawn point was last moved to; -1 at the level start.</summary>
        public int CheckpointOrder { get; private set; } = -1;

        /// <summary>Where the party comes back to, and which way they look there when Continue brings them.</summary>
        public Vector3 SpawnPosition => _spawnPoint.position;
        public float SpawnYaw => _spawnPoint.eulerAngles.y;

        /// <summary>The checkpoint Continue brought them to; null when they began the stage at its beginning.</summary>
        public SavedCheckpoint CameBackTo { get; private set; }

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
            StageGrowth.Attach(this);
            // Join/leave listen to every device; gameplay actions are per player.
            _sessionActions = Instantiate(_controls);
            InputActionMap session = _sessionActions.FindActionMap(SessionMap, throwIfNotFound: true);
            _join = session.FindAction("Join", throwIfNotFound: true);
            _leave = session.FindAction("Leave", throwIfNotFound: true);

            JourneyFlasks.Clear();
            CameBackTo = JourneySave.EnterStage(gameObject.scene.name);
            if (CameBackTo != null)
            {
                GoOnFrom(CameBackTo);
            }

            _roster.First = PartyHandoff.Began;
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

        /// <summary>The stage is as it was at that checkpoint, and everybody who comes stands there.</summary>
        void GoOnFrom(SavedCheckpoint checkpoint)
        {
            _beginning = new Pose(_spawnPoint.position, _spawnPoint.rotation);
            CheckpointOrder = checkpoint.Order;
            Vector3 place = checkpoint.Position;
            float nearest = float.MaxValue;
            foreach (Checkpoint lit in FindObjectsByType<Checkpoint>(FindObjectsSortMode.None))
            {
                // The stage may have been built anew since: where it stands now counts.
                float far = (lit.transform.position - checkpoint.Position).sqrMagnitude;
                if (checkpoint.Boss == null && lit.Order == checkpoint.Order && far < nearest)
                {
                    nearest = far;
                    place = lit.transform.position;
                }
            }

            _spawnPoint.SetPositionAndRotation(place, Quaternion.Euler(0f, checkpoint.Yaw, 0f));
            for (int i = 0; i < checkpoint.Players.Count; i++)
            {
                StageNumbers.Restore(_stats, i, checkpoint.Players[i]);
            }

            EchoFlaskConfig flasks = EchoFlaskLink.Load();
            for (int i = 0; i < Mathf.Min(_had.Length, checkpoint.Rests.Count); i++)
            {
                _had[i] = checkpoint.Rests[i].AtLeast(flasks.TryAgainHealth, flasks.StartingCharges);
            }

            StageWorks.Attach(this).GoOnFrom(checkpoint);
        }

        /// <summary>
        /// Everybody side by side at the checkpoint, now that the stage around it is as it was left. If there is no ground any
        /// more, they begin the stage at its beginning instead.
        /// </summary>
        public void StandAtCheckpoint()
        {
            Physics.SyncTransforms();
            if (!Physics.Raycast(_spawnPoint.position + Vector3.up, Vector3.down, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                Debug.LogWarning($"[Echo] No ground at the saved checkpoint {CheckpointOrder}: the stage begins at its beginning.");
                CheckpointOrder = -1;
                _spawnPoint.SetPositionAndRotation(_beginning.position, _beginning.rotation);
            }

            // They stand there already, and mustn't be in their own way.
            foreach (PlayerController player in _players)
            {
                player.GetComponent<CharacterController>().enabled = false;
            }

            Physics.SyncTransforms();
            Vector3 place = _spawnPoint.position;
            for (int i = 0; i < _players.Count; i++)
            {
                float side = (i - (_players.Count - 1) * 0.5f) * _partyConfig.JoinSpawnOffset;
                Vector3 beside = side == 0f ? place
                    : JoinPlacement.Choose(place, _spawnPoint.right * Mathf.Sign(side), Mathf.Abs(side), place, candidate => IsSafeSpawn(candidate, place));
                _players[i].SetRespawnPoint(place);
                _players[i].GetComponent<CharacterController>().enabled = true;
                _players[i].PlaceAt(beside);
                Physics.SyncTransforms();
            }
        }

        /// <summary>Everyone who left the last stage, side by side, with the devices they had.</summary>
        void Arrive(PartyState party)
        {
            _roster.Restore(party.Members.Select(member => (IReadOnlyList<InputDevice>)member.Devices), InputSystem.devices);
            for (int i = 0; i < _roster.PlayerCount; i++)
            {
                // Three and four come in two rows: side by side they wouldn't fit on a narrow way.
                int inRow = Mathf.Min(2, _roster.PlayerCount - i / 2 * 2);
                Vector3 beside = (_spawnPoint.right * (i % 2 - (inRow - 1) * 0.5f) - _spawnPoint.forward * (i / 2)) * _partyConfig.JoinSpawnOffset;
                SpawnPlayer(i, _spawnPoint.position + beside, _spawnPoint.rotation);
            }
        }

        void OnEnable()
        {
            BossGround.FightStarted += OnFightStarted;
            BossGround.FightEnded += OnFightEnded;
            _join.performed += OnJoin;
            _sessionActions.FindActionMap(SessionMap).Enable();
            InputSystem.onDeviceChange += OnDeviceChange;
        }

        void OnDisable()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
            BossGround.FightStarted -= OnFightStarted;
            BossGround.FightEnded -= OnFightEnded;
            if (_sessionActions == null)
            {
                return;
            }

            _sessionActions.FindActionMap(SessionMap).Disable();
            _join.performed -= OnJoin;
        }

        void OnDestroy()
        {
            StageStats.Unbind(_stats);
            Destroy(_sessionActions);
        }

        /// <summary>The ways off a boss's ground are shut now: whoever is down comes along, and nobody leaves by falling.</summary>
        void OnFightStarted()
        {
            _shutIn = true;
            foreach (PlayerController player in _players)
            {
                player.IsShutIn = true;
                player.LieBesidePartner();
            }
        }

        void OnFightEnded()
        {
            _shutIn = false;
            foreach (PlayerController player in _players)
            {
                player.IsShutIn = false;
            }
        }

        void Update()
        {
            // Not from behind a page, and nobody leaves their partner alone with a boss.
            bool free = !GamePause.IsPaused && !StageTravel.IsTravelling && !StoryInterlude.IsShown && !_shutIn && _players.Count > 1;
            bool pressed = false;
            bool held = false;
            for (int i = 0; free && i < _leave.controls.Count; i++)
            {
                if (_leave.controls[i] is ButtonControl button && _roster.PlayerIndexOf(button.device) == _players.Count - 1)
                {
                    pressed |= button.wasPressedThisFrame;
                    held |= button.isPressed;
                }
            }

            if (_leaving.Tick(pressed, held, Time.unscaledDeltaTime) && free)
            {
                _leaving = new HoldToSkip(LeaveHold);
                Leave(_players.Count - 1);
            }
        }

        /// <summary>
        /// Somebody who lies far away at the checkpoint isn't in the picture, or the one who still stands would be pushed out of it;
        /// the mask at the edge of the screen shows the way to them. With nobody standing everything stays as it is.
        /// </summary>
        void LateUpdate()
        {
            if (PartyFight.EveryoneDown(_players))
            {
                return;
            }

            foreach (PlayerController player in _players)
            {
                int place = _targetGroup.FindMember(player.transform);
                if (place >= 0)
                {
                    CinemachineTargetGroup.Target target = _targetGroup.Targets[place];
                    target.Weight = player.IsDead && IsFarFromTheOthers(player) ? 0f
                        : Mathf.MoveTowards(target.Weight, Favoured == null || Favoured == player ? 1f : BesideFavoured, Time.deltaTime / ReframeTime);
                    _targetGroup.Targets[place] = target;
                }
            }
        }

        bool IsFarFromTheOthers(PlayerController fallen)
        {
            float far = _partyConfig.FallenOutOfFrameFrom;
            return !PartyFight.Anyone(_players, at => (at - fallen.transform.position).sqrMagnitude < far * far);
        }

        void OnJoin(InputAction.CallbackContext context)
        {
            if (GamePause.IsPaused || StageTravel.IsTravelling || StoryInterlude.IsShown || !_roster.TryJoin(PadTwins.Really(context.control.device), out int playerIndex))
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

        /// <summary>Their devices go to player 1. Whoever joins again in this stage has what the one who left had: going and coming heals nobody.</summary>
        void Leave(int playerIndex)
        {
            if (!_roster.TryLeave(playerIndex))
            {
                return;
            }

            _padLost[playerIndex] = false;
            TakeOut(playerIndex);
            RefreshDevices();
        }

        void TakeOut(int playerIndex)
        {
            PlayerController leaving = _players[playerIndex];
            _had[playerIndex] = leaving.Now;
            _hadKept[playerIndex] = leaving.Kept;
            _players.RemoveAt(playerIndex);
            _targetGroup.RemoveMember(leaving.transform);
            Destroy(leaving.gameObject);
        }

        /// <summary>
        /// Goes on although a pad is missing. Whoever has nothing else to play with can't stay: the others play on, with everything
        /// that is there. Places have numbers, so whoever joined after them moves up one place, and the last place is the one that goes.
        /// </summary>
        public void GoOnWithoutPad()
        {
            int lost = PadLostBy;
            if (lost < 0)
            {
                return;
            }

            _padLost[lost] = false;
            if (_roster.CloseUp(lost))
            {
                for (int i = lost; i < _padLost.Length; i++)
                {
                    _padLost[i] = i + 1 < _padLost.Length && _padLost[i + 1];
                }

                TakeOut(_players.Count - 1);
                RefreshDevices();
            }
        }

        void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            switch (change)
            {
                case InputDeviceChange.Added:
                case InputDeviceChange.Reconnected:
                    if (device is Gamepad && PadLostBy >= 0)
                    {
                        GiveBack(device, PadLostBy);
                    }
                    else
                    {
                        _roster.AddDevice(device);
                    }

                    RefreshDevices();
                    break;
                case InputDeviceChange.Removed:
                case InputDeviceChange.Disconnected:
                    int owner = _roster.PlayerIndexOf(device);
                    bool played = owner >= 0 && device is Gamepad && LastInput.Latest(_roster.DevicesFor(owner)) == device;
                    _roster.RemoveDevice(device);
                    if (owner >= 0 && (played || _roster.DevicesFor(owner).Count == 0))
                    {
                        _padLost[owner] = true;
                    }

                    RefreshDevices();
                    break;
            }
        }

        /// <summary>The next pad that comes is theirs, whatever else they still have.</summary>
        void GiveBack(InputDevice pad, int playerIndex)
        {
            _padLost[playerIndex] = false;
            var groups = new List<IReadOnlyList<InputDevice>>();
            for (int i = 0; i < _roster.PlayerCount; i++)
            {
                IReadOnlyList<InputDevice> own = _roster.DevicesFor(i);
                groups.Add(i == playerIndex ? own.Append(pad).ToList() : own.ToList());
            }

            _roster.Restore(groups, InputSystem.devices);
        }

        PlayerController SpawnPlayer(int playerIndex, Vector3 position, Quaternion rotation)
        {
            PlayerController player = Instantiate(_playerPrefab, position, rotation);
            var input = new PlayerInputSource(_controls, playerIndex);
            if (StageTravel.Showing == StageTravel.Part.Arriving || StoryInterlude.IsShown)
            {
                // Still behind the picture: stand still until the run in. A journey that hasn't left yet ends when another
                // stage comes, and would never give them back.
                input.Scripted = Vector2.zero;
            }

            player.Initialize(playerIndex, input, _cameraTransform, _players, _partyConfig, _spawnPoint.position);
            player.IsShutIn = _shutIn;
            _stats.MarkJoined(playerIndex);
            SharedProgression prog = JourneyProgression.Current;
            prog.EnsurePlayerCaughtUp(playerIndex);
            player.ApplyUpgrades(prog.UpgradesFor(playerIndex), grantNew: false);
            if (_had[playerIndex] != null)
            {
                player.BeginWith(_had[playerIndex], _hadKept[playerIndex]);
            }

            _players.Insert(playerIndex, player);
            _targetGroup.AddMember(player.transform, 1f, _partyConfig.CameraFramingRadius);
            Rumble.Attach(player);
            Echo.UI.TooFastSign.Attach(player);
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
