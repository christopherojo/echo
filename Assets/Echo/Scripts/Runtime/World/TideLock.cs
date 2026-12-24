using Echo.Audio;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echo.World
{
    /// <summary>
    /// The twin-bell lock (test version): strike both bells so that they sound together and the gate sinks for good. Alone,
    /// an echo strikes the first bell again while the player strikes the second; two players each take one. While a bell
    /// sounds, its line on the floor runs out toward the gate and its dial glows. A miss costs nothing but the try.
    /// </summary>
    public sealed class TideLock : MonoBehaviour
    {
        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TideLockConfig _config;

        [Tooltip("Left, right.")]
        [SerializeField] StrikeBell[] _bells;

        [Tooltip("The dials over the gate: left, right.")]
        [SerializeField] Renderer[] _dials;

        [Tooltip("The lit part of each line, pivot at its gate end; shortens along its local Z as the ring runs out.")]
        [SerializeField] Transform[] _lines;

        [SerializeField] Transform _gate;
        [SerializeField] Collider _gateBlock;
        [SerializeField] Caption _message;

        PairedBells _logic;
        MaterialPropertyBlock _block;
        Vector3 _gateShut;
        float _sinceOpen;
        bool _playedChain;
        bool _playedLatch;

        public PairedBells Bells => _logic;

        /// <summary>The gate no longer blocks the way.</summary>
        public bool WayClear => !_gateBlock.enabled;

        public string Message => _message.Shown;

        void Awake()
        {
            _logic = new PairedBells(_config.RingTime);
            _block = new MaterialPropertyBlock();
            _gateShut = _gate.localPosition;
            for (int i = 0; i < _bells.Length; i++)
            {
                _bells[i].IsEastBell = i > 0;
                _bells[i].Struck += OnStruck;
            }

            Show();
        }

        void OnDestroy()
        {
            foreach (StrikeBell bell in _bells)
            {
                bell.Struck -= OnStruck;
            }
        }

        void OnStruck(StrikeBell bell)
        {
            _logic.Strike(System.Array.IndexOf(_bells, bell));
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (_logic.IsOpen)
            {
                if (!_playedChain)
                {
                    _playedChain = true;
                    SoundPlayer.PlayCue(lib => lib.Chain, volume: 0.9f, pitchJitter: 0f, cooldown: 0.04f, worldPos: _gate.position);
                }

                _sinceOpen += Time.deltaTime;
                float sunk = Mathf.Clamp01(_sinceOpen / _config.GateTime);
                _gate.localPosition = _gateShut + Vector3.down * (_config.GateDrop * Mathf.SmoothStep(0f, 1f, sunk));
                _gateBlock.enabled = sunk < _config.GateClearAt;
                if (!_playedLatch && sunk >= _config.GateClearAt)
                {
                    _playedLatch = true;
                    SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.9f, pitchJitter: 0f, cooldown: 0.04f, worldPos: _gate.position);
                }
            }
            else
            {
                _logic.Tick(Time.deltaTime);
            }

            string words = _logic.IsOpen || !AnyoneNear() ? "" : _logic.Misses >= _config.HintAfterMisses ? Hint() : "Ring both bells together";
            if (words != _message.Shown)
            {
                _message.Show(words);
            }

            Show();
        }

        bool AnyoneNear()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                Vector3 offset = player.transform.position - _gateBlock.transform.position;
                offset.y = 0f;
                if (!player.IsDead && offset.magnitude <= _config.HintRange)
                {
                    return true;
                }
            }

            return false;
        }

        string Hint()
        {
            if (_joinManager.Players.Count > 1)
            {
                return "Take a bell each and strike together";
            }

            bool pad = false;
            bool keyboard = false;
            foreach (InputDevice device in _joinManager.Players[0].InputSource.Devices)
            {
                pad |= device is Gamepad;
                keyboard |= device is Keyboard;
            }

            string button = pad && keyboard ? "E or RB" : pad ? "RB" : "E";
            return $"{button}, strike a bell, run to the other, and strike as your echo rings the first";
        }

        void Show()
        {
            for (int i = 0; i < PairedBells.Count; i++)
            {
                float sounding = _logic.Sounding(i);
                _lines[i].gameObject.SetActive(sounding > 0f);
                _lines[i].localScale = new Vector3(1f, 1f, Mathf.Max(0.001f, sounding));
                Color light = _config.Light;
                light.a = sounding > 0f ? Mathf.Lerp(0.2f, 0.5f, sounding) : 0f;
                _block.SetColor(FlashColorId, light);
                _dials[i].SetPropertyBlock(_block);
            }
        }
    }
}
