using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Level;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.Tutorial;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echo.Awakening
{
    /// <summary>
    /// Runs the Awakening opening: feeds the real players to <see cref="AwakeningProgress"/>, poses the past guard, leans
    /// the shared camera toward the opening shot, shows the keys to move over whoever stands still and, once the whole party is through the arch,
    /// moves the checkpoint to the landing. A restart reloads the scene, which starts it all again; a join after the
    /// party is through never resets it.
    /// </summary>
    public sealed class AwakeningDirector : MonoBehaviour, IStageWork
    {
        [SerializeField] AwakeningConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] AwakeningGuide _guide;
        [SerializeField] SharedCameraRig _cameraRig;
        [SerializeField] Waking _waking;

        static readonly Color ClashGold = new Color(1f, 0.85f, 0.4f);
        static readonly Color MemoryViolet = new Color(0.66f, 0.42f, 1f);

        readonly List<PlayerSample> _samples = new List<PlayerSample>(PlayerDeviceRoster.MaxPlayers);
        readonly Dictionary<int, int> _teleports = new Dictionary<int, int>();
        AwakeningProgress _progress;
        readonly PlaceSign[] _moveSigns = new PlaceSign[PlayerDeviceRoster.MaxPlayers];
        readonly bool[] _woke = new bool[PlayerDeviceRoster.MaxPlayers];
        float _strikeTime;
        float _moteTimer;
        bool _openingBiasReady;
        Vector3 _openingBias;
        Vector2 _smoothedCenterOffset;
        Vector2 _centerOffsetVelocity;
        float _lastCentreZ;
        Vector3 _watchLean;
        float _watchDistance;
        float _distance;
        float _distanceVelocity;

        const float CenterOffsetSmoothTime = 0.75f;

        public AwakeningProgress Progress => _progress;
        public AwakeningGuide Guide => _guide;

        /// <summary>The fog they wake in, at the start of a journey.</summary>
        public Waking Waking => _waking;

        /// <summary>The keys or the stick, over a player who hasn't moved for a while.</summary>
        public PlaceSign MoveSign(int player = 0) => _moveSigns[player];

        /// <summary>Developer flag: the party went through the arch.</summary>
        public bool IsComplete => _progress != null && _progress.IsComplete;

        void Awake()
        {
            _progress = new AwakeningProgress(_config);
            _distance = _config.CameraDistance;
            if (_cameraRig != null)
            {
                _cameraRig.transform.rotation = Quaternion.Euler(_config.CameraPitch, 0f, 0f);
            }

            for (int i = 0; i < _moveSigns.Length; i++)
            {
                _moveSigns[i] = PlaceSign.Create(transform, $"Move Sign {i + 1}");
                _moveSigns[i].PadOf = i;
            }
        }

        public int Done => IsComplete ? 1 : 0;

        public void SetDone(int done)
        {
            _progress.Finish();
            _guide.SetFade(0f);
            _strikeTime = 1f;
        }

        void Start()
        {
            // Readable at the edge of the seal from the first visible frame.
            _guide.Pose(_progress.GuidePosition, _progress.GuideFacing, _guide.Look != null ? _guide.Look.IdleState : null);
            _guide.SetFade(1f);
            UpdateCamera(snap: true);
        }

        /// <summary>
        /// Whoever wakes here is hurt and has nothing to drink: what heals means something from the start (N282). Not for a party
        /// that goes on from a checkpoint.
        /// </summary>
        void WakeHurt()
        {
            if (IsComplete || _joinManager.CameBackTo != null)
            {
                return;
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead || player.PlayerIndex >= _woke.Length || _woke[player.PlayerIndex])
                {
                    continue;
                }

                _woke[player.PlayerIndex] = true;
                player.Life.Health.Set(player.Life.Health.Max * _config.WakingHealth);
                if (player.Flask != null)
                {
                    player.Flask.SetCharges(_config.WakingFlasks);
                    JourneyFlasks.Set(player.PlayerIndex, _config.WakingFlasks);
                }
            }
        }

        void Update()
        {
            WakeHurt();
            if (_waking != null && _waking.Holding)
            {
                // Nobody has woken yet: the past guard waits, and appears once there is somebody to see him.
                _guide.SetFade(0f);
                UpdateCamera(snap: true);
                return;
            }

            SamplePlayers();
            float deltaTime = Time.deltaTime;
            _progress.Tick(deltaTime, _samples);
            UpdateGuide(deltaTime);
            UpdateHint();
            UpdateCamera(snap: false);
            if (_progress.CompletedThisTick)
            {
                _joinManager.SetCheckpoint(_config.LandingCheckpoint, 0);
                Debug.Log("[Echo] Awakening: party through the arch.");
            }
        }

        void SamplePlayers()
        {
            _samples.Clear();
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null)
                {
                    continue;
                }

                int id = player.GetInstanceID();
                bool teleported = _teleports.TryGetValue(id, out int count) && count != player.TeleportCount;
                _teleports[id] = player.TeleportCount;
                bool moving = !GamePause.BlocksGameplayInput && player.InputSource != null && player.InputSource.Move.sqrMagnitude > 0.25f;
                _samples.Add(new PlayerSample(id, player.transform.position, teleported, moving));
            }
        }

        void UpdateGuide(float deltaTime)
        {
            AwakeningGuideLook look = _guide.Look;
            if (look == null)
            {
                return;
            }

            if (_progress.RepeatedThisTick)
            {
                // Reforms ahead of whoever is behind.
                _guide.SetFade(0f);
            }

            bool faint = _progress.Repeats > 0 || AnyoneCrossed();
            float shown = faint ? _config.FaintAlpha : 1f;
            switch (_progress.Mode)
            {
                case GuideMode.Waiting:
                    _guide.Pose(_progress.GuidePosition, _progress.GuideFacing, look.IdleState);
                    _guide.FadeTowards(1f, _config.FadeSpeed, deltaTime);
                    break;
                case GuideMode.Running:
                    _guide.Pose(_progress.GuidePosition, _progress.GuideFacing, look.JogState);
                    _guide.FadeTowards(shown, _config.FadeSpeed, deltaTime);
                    _moteTimer += deltaTime;
                    if (_moteTimer >= 0.11f)
                    {
                        _moteTimer = 0f;
                        Material debris = ShardBurst.DefaultMaterial;
                        if (debris != null)
                        {
                            Vector3 trailPos = _progress.GuidePosition - _progress.GuideFacing.normalized * 0.3f + Vector3.up * 0.85f;
                            ShardBurst.Spawn(debris, trailPos, Vector3.up, MemoryViolet, ClashGold, 2, 1.8f, 0.08f);
                        }
                    }

                    break;
                case GuideMode.Holding:
                    _guide.Pose(_progress.GuidePosition, _progress.GuideFacing, look.HoldState);
                    _guide.FadeTowards(shown, _config.FadeSpeed, deltaTime);
                    break;
                case GuideMode.Done:
                    // A second blade rings against theirs, then the memory cuts out.
                    if (_progress.CompletedThisTick)
                    {
                        _strikeTime = 0f;
                        _guide.Pose(_progress.GuidePosition, _progress.GuideFacing, look.StrikeState);
                        SoundPlayer.PlayCue(lib => lib.Parry, volume: 0.85f, pitchJitter: 0.02f, cooldown: 0.08f, worldPos: _progress.GuidePosition);
                        Material debris = ShardBurst.DefaultMaterial;
                        if (debris != null)
                        {
                            ShardBurst.Spawn(debris, _progress.GuidePosition + Vector3.up * 1.15f, Vector3.up, ClashGold, MemoryViolet, 18, 5.4f, 0.13f);
                        }
                    }

                    _strikeTime += deltaTime;
                    if (_strikeTime > 0.5f)
                    {
                        _guide.FadeTowards(0f, _config.FadeSpeed, deltaTime);
                    }

                    break;
            }
        }

        bool AnyoneCrossed()
        {
            foreach (PlayerSample sample in _samples)
            {
                if (_progress.HasCrossed(sample.Id))
                {
                    return true;
                }
            }

            return false;
        }

        void UpdateHint()
        {
            PlayerController trailing = _progress.HintVisible ? TrailingPlayer() : null;
            for (int i = 0; i < _moveSigns.Length; i++)
            {
                PlayerController player = i < _joinManager.Players.Count ? _joinManager.Players[i] : null;
                if (player == null || player != trailing && !_progress.NeedsKeys(player.GetInstanceID()))
                {
                    _moveSigns[i].Hide();
                    continue;
                }

                bool pad = UsesGamepad(player);
                _moveSigns[i].Show(SignAct.Move, player.transform.position + Vector3.up * 2.2f + Beside(player), !pad, pad);
                _moveSigns[i].Call(_joinManager.Players.Count > 1 ? player.Color : (Color?)null);
            }
        }

        /// <summary>Two who stand close together have their signs further apart, or keys and stick would read as one.</summary>
        Vector3 Beside(PlayerController player)
        {
            const float Apart = 3.4f;
            foreach (PlayerController other in _joinManager.Players)
            {
                float away = other != null ? player.transform.position.x - other.transform.position.x : 0f;
                if (other != null && other != player && Mathf.Abs(away) < Apart)
                {
                    float side = away != 0f ? Mathf.Sign(away) : player.PlayerIndex == 0 ? -1f : 1f;
                    return Vector3.right * (side * (Apart - Mathf.Abs(away)) * 0.5f);
                }
            }

            return Vector3.zero;
        }

        PlayerController TrailingPlayer()
        {
            PlayerController trailing = null;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && (trailing == null || player.transform.position.z < trailing.transform.position.z))
                {
                    trailing = player;
                }
            }

            return trailing;
        }

        /// <summary>Whether to show this player a pad's buttons: what they used last.</summary>
        public static bool UsesGamepad(PlayerController player)
        {
            return player != null && UI.HudCorner.OnPad(player.InputSource);
        }

        /// <summary>
        /// Something to see beside the party: the camera leans that way and comes as close as <paramref name="distance"/> (m; 0 for
        /// the usual distance). It still draws back for players who are far apart.
        /// </summary>
        public void Watch(Vector3 lean, float distance)
        {
            _watchLean = lean;
            _watchDistance = distance;
        }

        void UpdateCamera(bool snap)
        {
            if (_cameraRig == null || _joinManager.Players.Count == 0)
            {
                return;
            }

            Vector3 centre = Vector3.zero;
            int count = 0;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null)
                {
                    centre += player.transform.position;
                    count++;
                }
            }

            if (count == 0)
            {
                return;
            }

            centre /= count;
            if (!_openingBiasReady)
            {
                // Capture the opening framing bias once at spawn instead of subtracting live player position each frame:
                // Cinemachine applies CenterOffset undamped on top of a damped follow target, so subtracting live
                // player position made the camera move in the exact opposite direction of player input (PT-13).
                _openingBias = (_config.OpeningFocus - centre) * _config.OpeningFocusWeight;
                _openingBias.y = 0f;
                _openingBiasReady = true;
                _lastCentreZ = centre.z;
            }

            float fadeStart = _config.FocusFadeStartZ;
            float fadeEnd = Mathf.Max(_config.FocusFadeEndZ, fadeStart + 8f);
            float fade = Mathf.InverseLerp(fadeEnd, fadeStart, centre.z);
            Vector3 lean = _openingBias * fade + _watchLean;
            float distance = _watchDistance > 0f ? _watchDistance : _config.CameraDistance;
            Vector2 targetOffset = ScreenOffsetFor(lean);

            bool jumped = Mathf.Abs(centre.z - _lastCentreZ) > 4f;
            _lastCentreZ = centre.z;
            if (snap || jumped || Time.deltaTime <= 0f)
            {
                _smoothedCenterOffset = targetOffset;
                _centerOffsetVelocity = Vector2.zero;
                _distance = distance;
                _distanceVelocity = 0f;
            }
            else
            {
                _smoothedCenterOffset = Vector2.SmoothDamp(
                    _smoothedCenterOffset,
                    targetOffset,
                    ref _centerOffsetVelocity,
                    CenterOffsetSmoothTime);
                _distance = Mathf.SmoothDamp(_distance, distance, ref _distanceVelocity, CenterOffsetSmoothTime);
            }

            // While they gather out of the fog the camera is with them, not with the garden.
            float close = _waking != null ? _waking.Closeness : 0f;
            _cameraRig.SetSceneFraming(Mathf.Lerp(_distance, _config.WakingDistance, close), _smoothedCenterOffset * (1f - close));
        }

        /// <summary>
        /// Where the group must sit in the frame for the view's centre to be <paramref name="lean"/> away from it, in
        /// Cinemachine group-framing units (exact inverse of CinemachineGroupFraming.PerspectiveFraming).
        /// </summary>
        Vector2 ScreenOffsetFor(Vector3 lean)
        {
            Transform view = _cameraRig.transform;
            Camera camera = Camera.main;
            float aspect = camera != null ? camera.aspect : 16f / 9f;
            float halfFov = (camera != null ? camera.fieldOfView : 40f) * 0.5f * Mathf.Deg2Rad;
            float depth = Mathf.Max(1f, _config.CameraDistance);
            float x = -Vector3.Dot(lean, view.right) / (Mathf.Tan(halfFov * aspect) * depth);
            float y = -Vector3.Dot(lean, view.up) / (Mathf.Tan(halfFov) * depth);
            return new Vector2(Mathf.Clamp(x, -0.8f, 0.8f), Mathf.Clamp(y, -0.8f, 0.8f));
        }
    }
}
