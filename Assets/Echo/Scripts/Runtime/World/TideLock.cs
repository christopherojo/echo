using System.Collections.Generic;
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
    /// the first bell again while the player strikes the second. From two on there is a bell for each, in the colour of a cloak, and
    /// it answers only to whoever wears it: it has to sound from their blade and from their echo at once, so that everybody brings an
    /// echo in time (<see cref="BellVoices"/>). For three and four more bells come up out of the floor (<see cref="LockBell"/>).
    /// Nothing says so in words: over each bell hang a sword and an echo's diamond that light up as those blows strike
    /// (<see cref="BlowMark"/>), each lights its dial and a line that runs out toward the gate, and the gate shakes harder
    /// and gives further the more of them sound (<see cref="GateShudder"/>). A miss costs nothing but the try.
    /// </summary>
    public sealed class TideLock : MonoBehaviour, IStageWork, IRiddle
    {
        static readonly Color Dust = new Color(0.86f, 0.8f, 0.72f);

        /// <summary>The bells' notes make one chord: a third, a fifth and an octave over the first.</summary>
        const float Third = 1.26f, Fourth = 1.335f;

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

        [Tooltip("Those that come up for three and four: the third of three, then the third and the fourth of four.")]
        [SerializeField] LockBell[] _moreBells = new LockBell[0];

        [SerializeField] Transform _gate;
        [SerializeField] Collider _gateBlock;

        /// <summary>Who has which bell, in the order they joined. Somebody alone has them all.</summary>
        readonly List<PlayerController> _owners = new List<PlayerController>();
        readonly List<LockBell> _all = new List<LockBell>();

        /// <summary>For somebody alone: the bell their echo is to strike, which is the one they struck themself last.</summary>
        int _echoBell;

        BellVoices _logic;
        GateShudder _shudder;
        MaterialPropertyBlock _block;
        Vector3 _gateShut;
        float _sinceOpen;
        bool _playedChain;
        bool _playedLatch;

        public BellVoices Bells => _logic;

        /// <summary>How hard the gate shakes now (0 to 1).</summary>
        public float Shaking => _logic.IsOpen ? 0f : _shudder.Strength;

        /// <summary>The bell that belongs to this one of them, or null while they are anybody's.</summary>
        public StrikeBell BellOf(PlayerController player)
        {
            int voice = _logic.HasOwners ? _owners.IndexOf(player) : -1;
            LockBell bell = _all.Find(one => voice >= 0 && VoiceOf(one) == voice);
            return bell?.Bell;
        }

        /// <summary>The bell itself with all that it shows.</summary>
        public LockBell ShownAt(StrikeBell bell) => _all.Find(one => one.Bell == bell);

        /// <summary>The gate no longer blocks the way.</summary>
        public bool WayClear => !_gateBlock.enabled;

        void Awake()
        {
            _logic = new BellVoices(_config.RingTime, _config.RingTimeTogether, _config.RingTimeMany);
            _shudder = new GateShudder(_config.ShakeWidth, _config.ShakeDrop, _config.ShakeTime);
            _block = new MaterialPropertyBlock();
            _gateShut = _gate.localPosition;
            for (int i = 0; i < _bells.Length; i++)
            {
                _all.Add(new LockBell(_bells[i], _dials[i], _lines[i], _echoDials[i], _echoLines[i]));
            }

            _all.AddRange(_moreBells);
            for (int i = 0; i < _all.Count; i++)
            {
                bool isLast = i == _bells.Length + 2;
                _all[i].Prepare(i == 1 || isLast, isLast ? Fourth : i < _bells.Length ? 1f : Third);
                _all[i].Bell.Struck += OnStruck;
            }

            Show(0f);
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

        public bool IsSolved => _logic.IsOpen;
        public Vector3 Place => _gate.position;

        /// <summary>All of its bells count as rung, and the gate sinks.</summary>
        public void Solve()
        {
            if (!_logic.IsOpen)
            {
                _logic.Finish();
                SoundPlayer.PlayCue(lib => lib.BellWest, volume: 0.95f, pitchJitter: 0f, cooldown: 0.04f, worldPos: _bells[0].transform.position, duckAmbience: true);
                CameraShake.Add(0.38f);
            }
        }

        void OnDestroy()
        {
            foreach (LockBell bell in _all)
            {
                if (bell.Bell != null)
                {
                    bell.Bell.Struck -= OnStruck;
                }
            }
        }

        /// <summary>
        /// How many there are, and whose bell is whose. Whoever has no controller in their hands isn't waited for.
        /// </summary>
        int Count()
        {
            _owners.Clear();
            int most = _moreBells.Length < BellVoices.MostBells - 1 ? BellVoices.Bells : BellVoices.MostBells;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (_owners.Count < most && player.InputSource.Devices.Count > 0)
                {
                    _owners.Add(player);
                }
            }

            return _owners.Count;
        }

        /// <summary>Which of the voices a bell has: the first two always, the others only when there are so many. -1: it isn't wanted.</summary>
        int VoiceOf(LockBell bell)
        {
            int at = _all.IndexOf(bell), more = at - _bells.Length;
            if (more < 0)
            {
                return at;
            }

            // The third of three hangs in the middle. For four there are two others instead, one to each side.
            bool isMiddle = more == 0;
            return isMiddle == (_logic.Hanging == 3) && _logic.Hanging > BellVoices.Bells ? isMiddle ? 2 : more + 1 : -1;
        }

        PlayerController OwnerOf(int voice) =>
            voice < 0 || _owners.Count == 0 ? null : !_logic.HasOwners ? _owners[0] : voice < _owners.Count ? _owners[voice] : null;

        void OnStruck(StrikeBell bell)
        {
            if (_logic.IsOpen)
            {
                return;
            }

            // Whoever joined or left on this very frame counts already.
            _logic.Players = Count();
            LockBell struck = _all.Find(one => one.Bell == bell);
            int voice = VoiceOf(struck), by = _owners.FindIndex(one => one.PlayerIndex == bell.LastStriker);
            if (voice < 0)
            {
                return;
            }

            if (!_logic.AnswersTo(voice, by))
            {
                struck.Refuse(OwnerOf(voice));
                return;
            }

            if (!_logic.Together && !bell.LastWasEcho && _logic.Lit == 0)
            {
                _echoBell = voice;
            }

            bool opened = _logic.Strike(voice, bell.LastWasEcho, by);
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
                int players = Count();
                if (players > Mathf.Max(1, _logic.Players))
                {
                    SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.6f, pitchJitter: 0f, cooldown: 0.04f, worldPos: _gate.position);
                }

                _logic.Players = players;
                _logic.Tick(Time.deltaTime);
                _shudder.Tick(Time.deltaTime, _logic.Share);
                _gate.localPosition = _gateShut + _shudder.Offset;
            }

            Show(Time.deltaTime);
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

        void Show(float deltaTime)
        {
            foreach (LockBell bell in _all)
            {
                int voice = VoiceOf(bell);
                bell.Show(deltaTime, _logic, voice, OwnerOf(voice), voice == _echoBell, _joinManager.Players, _config, _block);
            }
        }
    }
}
