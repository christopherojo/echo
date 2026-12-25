using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Echo.Awakening
{
    /// <summary>
    /// Runs the Awakening opening: feeds the real players to <see cref="AwakeningProgress"/>, poses the past guard, leans
    /// the shared camera toward the opening shot, shows the movement hint and, once the whole party is through the arch,
    /// moves the checkpoint to the landing. A restart reloads the scene, which starts it all again; a join after the
    /// party is through never resets it.
    /// </summary>
    public sealed class AwakeningDirector : MonoBehaviour
    {
        [SerializeField] AwakeningConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] AwakeningGuide _guide;
        [SerializeField] SharedCameraRig _cameraRig;

        [Tooltip("Shows the movement hint. Optional.")]
        [SerializeField] Text _hint;

        static readonly Color ClashGold = new Color(1f, 0.85f, 0.4f);
        static readonly Color MemoryViolet = new Color(0.66f, 0.42f, 1f);

        readonly List<PlayerSample> _samples = new List<PlayerSample>(PlayerDeviceRoster.MaxPlayers);
        readonly Dictionary<int, int> _teleports = new Dictionary<int, int>();
        AwakeningProgress _progress;
        float _strikeTime;
        float _moteTimer;
        bool _openingBiasReady;
        Vector3 _openingBias;
        Vector2 _smoothedCenterOffset;
        Vector2 _centerOffsetVelocity;
        float _lastCentreZ;

        const float CenterOffsetSmoothTime = 0.75f;

        public AwakeningProgress Progress => _progress;
        public AwakeningGuide Guide => _guide;

        /// <summary>Developer flag: the party went through the arch.</summary>
        public bool IsComplete => _progress != null && _progress.IsComplete;

        void Awake()
        {
            _progress = new AwakeningProgress(_config);
            if (_cameraRig != null)
            {
                _cameraRig.transform.rotation = Quaternion.Euler(_config.CameraPitch, 0f, 0f);
            }

            if (_hint != null)
            {
                _hint.enabled = false;
            }
        }

        void Start()
        {
            // Readable at the edge of the seal from the first visible frame.
            _guide.Pose(_progress.GuidePosition, _progress.GuideFacing, _guide.Look != null ? _guide.Look.IdleState : null);
            _guide.SetFade(1f);
            UpdateCamera(snap: true);
        }

        void Update()
        {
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
            if (_hint == null)
            {
                return;
            }

            _hint.enabled = _progress.HintVisible;
            if (_progress.HintVisible)
            {
                _hint.text = UsesGamepad(TrailingPlayer()) ? "Left stick to move" : "W A S D to move";
            }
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

        /// <summary>True when the player plays on a gamepad only (player 1 starts with every device, keyboard included).</summary>
        public static bool UsesGamepad(PlayerController player)
        {
            if (player == null || player.InputSource == null)
            {
                return false;
            }

            bool keyboard = false;
            bool gamepad = false;
            foreach (InputDevice device in player.InputSource.Devices)
            {
                keyboard |= device is Keyboard;
                gamepad |= device is Gamepad;
            }

            // Player 1 starts with every device: show the gamepad hint only when there is no keyboard.
            return gamepad && !keyboard;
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
            Vector3 lean = _openingBias * fade;
            Vector2 targetOffset = ScreenOffsetFor(lean);

            bool jumped = Mathf.Abs(centre.z - _lastCentreZ) > 4f;
            _lastCentreZ = centre.z;
            if (snap || jumped || Time.deltaTime <= 0f)
            {
                _smoothedCenterOffset = targetOffset;
                _centerOffsetVelocity = Vector2.zero;
            }
            else
            {
                _smoothedCenterOffset = Vector2.SmoothDamp(
                    _smoothedCenterOffset,
                    targetOffset,
                    ref _centerOffsetVelocity,
                    CenterOffsetSmoothTime);
            }

            _cameraRig.SetSceneFraming(_config.CameraDistance, _smoothedCenterOffset);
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
