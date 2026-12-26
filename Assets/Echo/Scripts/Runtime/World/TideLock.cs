using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The twin-bell lock: strike both bells so that they sound together and the gate sinks for good. Alone, an echo strikes
    /// the first bell again while the player strikes the second. While two play, a violet dial comes out under each golden one:
    /// each bell has to sound from a blade and from an echo at once, so both bring an echo in time (<see cref="BellVoices"/>).
    /// Nothing says so in words: a voice lights its dial and a line that runs out toward the gate, and the gate shakes harder
    /// and gives further the more of them sound (<see cref="GateShudder"/>). A miss costs nothing but the try.
    /// </summary>
    public sealed class TideLock : MonoBehaviour, IStageWork
    {
        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color Dust = new Color(0.86f, 0.8f, 0.72f);
        const float ComeOut = 0.45f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TideLockConfig _config;

        [Tooltip("Left, right.")]
        [SerializeField] StrikeBell[] _bells;

        [Tooltip("The dials over the gate: left, right.")]
        [SerializeField] Renderer[] _dials;

        [Tooltip("The lit part of each line, pivot at its gate end; shortens along its local Z as the ring runs out.")]
        [SerializeField] Transform[] _lines;

        [Tooltip("The echoes' dials, there while two play: left, right.")]
        [SerializeField] Renderer[] _echoDials;

        [Tooltip("The echoes' lines, beside the others.")]
        [SerializeField] Transform[] _echoLines;

        [SerializeField] Transform _gate;
        [SerializeField] Collider _gateBlock;

        BellVoices _logic;
        GateShudder _shudder;
        MaterialPropertyBlock _block;
        Vector3 _gateShut;
        Vector3[] _dialSizes;
        float _shown;
        float _sinceOpen;
        bool _playedChain;
        bool _playedLatch;

        public BellVoices Bells => _logic;

        /// <summary>How hard the gate shakes now (0 to 1).</summary>
        public float Shaking => _logic.IsOpen ? 0f : _shudder.Strength;

        /// <summary>The gate no longer blocks the way.</summary>
        public bool WayClear => !_gateBlock.enabled;

        void Awake()
        {
            _logic = new BellVoices(_config.RingTime, _config.RingTimeTogether);
            _shudder = new GateShudder(_config.ShakeWidth, _config.ShakeDrop, _config.ShakeTime);
            _block = new MaterialPropertyBlock();
            _gateShut = _gate.localPosition;
            for (int i = 0; i < _bells.Length; i++)
            {
                _bells[i].IsEastBell = i > 0;
                _bells[i].Struck += OnStruck;
            }

            _dialSizes = System.Array.ConvertAll(_echoDials, dial => dial.transform.localScale);
            foreach (Transform line in _echoLines)
            {
                _block.Clear();
                _block.SetColor(BaseColorId, new Color(0.66f, 0.36f, 1f));
                foreach (Renderer strip in line.GetComponentsInChildren<Renderer>(true))
                {
                    strip.SetPropertyBlock(_block);
                }
            }

            _block.Clear();
            Show();
        }

        public int Done => _logic.IsOpen ? 1 : 0;

        public void SetDone(int done)
        {
            _logic.Finish();
            _playedChain = _playedLatch = true;
            _sinceOpen = _config.GateTime;
            _gate.localPosition = _gateShut + Vector3.down * _config.GateDrop;
            _gateBlock.enabled = false;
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
            if (_logic.IsOpen)
            {
                return;
            }

            // Whoever joined or left on this very frame counts already.
            _logic.Together = _joinManager.Players.Count > 1;
            bool opened = _logic.Strike(System.Array.IndexOf(_bells, bell), bell.LastWasEcho);
            float share = _logic.Share;
            if (!opened)
            {
                _shudder.Knock(share);
                SoundPlayer.PlayCue(lib => lib.Chain, volume: 0.25f + 0.55f * share, pitchJitter: 0.05f, cooldown: 0.04f, worldPos: _gate.position);
            }

            CameraShake.Add(0.08f + 0.3f * share * share);
            Material debris = ShardBurst.DefaultMaterial;
            if (debris != null)
            {
                // Grit from over the gate, more of it the nearer they are.
                ShardBurst.Spawn(debris, _gateBlock.bounds.center + new Vector3(0f, 1.6f, -0.5f), Vector3.back + Vector3.down * 0.4f, Dust, Color.white,
                    Mathf.RoundToInt(4f + 22f * share), 1.4f + 2.2f * share, 0.09f);
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (_logic.IsOpen)
            {
                Sink();
            }
            else
            {
                bool together = _joinManager.Players.Count > 1;
                if (together && !_logic.Together)
                {
                    SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.6f, pitchJitter: 0f, cooldown: 0.04f, worldPos: _gate.position);
                }

                _logic.Together = together;
                _logic.Tick(Time.deltaTime);
                _shudder.Tick(Time.deltaTime, _logic.Share);
                _gate.localPosition = _gateShut + _shudder.Offset;
            }

            _shown = Mathf.MoveTowards(_shown, _logic.Together ? 1f : 0f, Time.deltaTime / ComeOut);
            Show();
        }

        void Sink()
        {
            if (!_playedChain)
            {
                _playedChain = true;
                // From where the bells had already brought it.
                _gateShut = _gate.localPosition;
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

        void Show()
        {
            for (int i = 0; i < BellVoices.Bells; i++)
            {
                Light(_dials[i], _lines[i], _logic.Sounding(i), _config.Light, 0f);

                // Dimly violet while it waits, so that it tells whose blow it is for.
                Light(_echoDials[i], _echoLines[i], _logic.Sounding(i, echo: true), _config.EchoLight, 0.16f);
                _echoDials[i].gameObject.SetActive(_shown > 0f);
                _echoDials[i].transform.localScale = _dialSizes[i] * Mathf.SmoothStep(0f, 1f, _shown);
            }
        }

        void Light(Renderer dial, Transform line, float sounding, Color light, float waiting)
        {
            line.gameObject.SetActive(sounding > 0f);
            line.localScale = new Vector3(1f, 1f, Mathf.Max(0.001f, sounding));
            light.a = sounding > 0f ? Mathf.Lerp(0.2f, 0.5f, sounding) : waiting;
            _block.SetColor(FlashColorId, light);
            dial.SetPropertyBlock(_block);
        }
    }
}
