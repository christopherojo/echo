using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Level;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Highmarch's great gate: two leaves that chains haul into the walls, heave by heave (<see cref="GatePull"/>), with dust
    /// from the sill and the lintel. Shaken while it is barred, it only shudders.
    /// </summary>
    public sealed class HeavyGate : MonoBehaviour, IStageWork
    {
        [SerializeField] HighmarchConfig _config;

        [Tooltip("The leaves with their chains; they slide apart along x.")]
        [SerializeField] Transform _left;
        [SerializeField] Transform _right;
        [SerializeField] Transform[] _chains = new Transform[0];

        [Tooltip("How far each goes (m).")]
        [SerializeField] float _travel = 2.75f;
        [SerializeField] Collider[] _blocks = new Collider[0];

        [Tooltip("The way is free once it is this far open.")]
        [Range(0f, 1f)] [SerializeField] float _clearAt = 0.6f;

        [Tooltip("The middle of the sill, and how high the lintel is above it.")]
        [SerializeField] Vector3 _sill;
        [SerializeField] float _height = 5.4f;
        [SerializeField] Material _debrisMaterial;

        static readonly Color Dust = new Color(0.86f, 0.88f, 0.95f);
        static readonly Color DustShade = new Color(0.6f, 0.62f, 0.74f);
        static readonly Color Chip = new Color(0.52f, 0.5f, 0.56f);

        const float RattleTime = 0.7f;

        GatePull _pull;
        DustCloud _dust;
        Vector3 _leftShut, _rightShut;
        Quaternion[] _hang;
        float _time;
        float _rattle;
        float _puff;
        int _heave = -1;

        /// <summary>The winch has been turned: it opens, or stands open.</summary>
        public bool IsOpen { get; private set; }
        public bool WayClear { get; private set; }

        /// <summary>0 shut, 1 wide open.</summary>
        public float Share { get; private set; }

        /// <summary>From the first tug to the thud at the end (s).</summary>
        public float Time => _pull.Time;

        public int Done => IsOpen ? 1 : 0;

        public void SetDone(int done)
        {
            IsOpen = WayClear = true;
            Share = 1f;
            _time = _pull.Time;
            foreach (Collider block in _blocks)
            {
                block.enabled = false;
            }
        }

        void Awake()
        {
            _pull = new GatePull(_config.GateSlack, _config.GateHeaves, _config.GateHeaveTime, _config.GateHeaveMoving);
            _leftShut = _left.localPosition;
            _rightShut = _right.localPosition;
            _hang = System.Array.ConvertAll(_chains, chain => chain.localRotation);
            _dust = new DustCloud(transform, _debrisMaterial, Dust, DustShade, 320);
        }

        public void Open()
        {
            if (!IsOpen)
            {
                IsOpen = true;
                SoundPlayer.PlayCue(lib => lib.Chain, volume: 1f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _sill);
                CameraShake.Add(0.3f);
            }
        }

        /// <summary>Somebody tries it while it is barred.</summary>
        public void Rattle()
        {
            if (!IsOpen && _rattle <= 0f)
            {
                _rattle = RattleTime;
                SoundPlayer.PlayCue(lib => lib.Chain, volume: 0.6f, pitchJitter: 0.05f, cooldown: 0.1f, worldPos: _sill);
                Trickle(6);
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = UnityEngine.Time.deltaTime;
            _rattle = Mathf.Max(0f, _rattle - dt);
            float shudder = 0.02f * Mathf.Sin(_rattle * 62f) * (_rattle / RattleTime);
            if (IsOpen && Share < 1f)
            {
                _time += dt;
                Share = _time >= _pull.Time ? 1f : _pull.Share(_time);
                int heave = _pull.Heave(_time);
                if (heave != _heave)
                {
                    _heave = heave;
                    Haul();
                }

                if (_pull.Moves(_time))
                {
                    Grind(dt);
                    shudder += 0.008f * Mathf.Sin(_time * 70f);
                }

                if (Share >= 1f)
                {
                    Thud();
                }

                if (!WayClear && Share >= _clearAt)
                {
                    WayClear = true;
                    foreach (Collider block in _blocks)
                    {
                        block.enabled = false;
                    }
                }
            }

            _left.localPosition = _leftShut + Vector3.left * (_travel * Share) + new Vector3(shudder, 0f, 0f);
            _right.localPosition = _rightShut + Vector3.right * (_travel * Share) + new Vector3(-shudder, 0f, 0f);

            // Slack they sag, taut they sing.
            float taut = IsOpen ? Mathf.Clamp01(_time / Mathf.Max(0.01f, _config.GateSlack)) : 0f;
            for (int i = 0; i < _chains.Length; i++)
            {
                float swing = IsOpen && Share < 1f ? 1.2f * Mathf.Sin(_time * 48f + i) : 0f;
                _chains[i].localRotation = _hang[i] * Quaternion.Euler(0f, 0f, (1f - taut) * (i % 2 == 0 ? 5f : -5f) + swing + shudder * 90f);
            }
        }

        void Haul()
        {
            SoundPlayer.PlayCue(lib => lib.Chain, volume: 0.9f, pitchJitter: 0.05f, cooldown: 0.1f, worldPos: _sill);
            SoundPlayer.PlayCue(lib => lib.StoneGrind, volume: 0.8f, pitchJitter: 0.06f, cooldown: 0.1f, worldPos: _sill);
            CameraShake.Add(_heave == 0 ? 0.5f : 0.32f);
            Trickle(_heave == 0 ? 26 : 12);
            _dust.Line(_sill + Vector3.left * 2.4f, _sill + Vector3.right * 2.4f, 0.9f, _heave == 0 ? 26 : 14, 0.6f);
            ShardBurst.Spawn(_debrisMaterial, _sill + Vector3.up * _height, Vector3.down, Chip, Dust, _heave == 0 ? 12 : 5, 2.5f, 0.16f);
        }

        /// <summary>Snow and grit that come off the lintel.</summary>
        void Trickle(int puffs)
        {
            for (int i = 0; i < puffs; i++)
            {
                Vector3 from = _sill + new Vector3(Random.Range(-2.5f, 2.5f), _height * Random.Range(0.85f, 1f), -0.2f);
                _dust.Throw(from, from + new Vector3(Random.Range(-0.2f, 0.2f), -Random.Range(1.6f, 4.2f), Random.Range(-0.6f, 0f)), Random.Range(0.18f, 0.4f), Random.Range(0.7f, 1.3f));
            }
        }

        /// <summary>The foot of each leaf ploughs the snow before it.</summary>
        void Grind(float dt)
        {
            _puff += dt;
            if (_puff < 0.05f)
            {
                return;
            }

            _puff = 0f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 edge = _sill + Vector3.right * (side * (_travel * Share + 0.2f));
                _dust.Throw(edge + Vector3.up * 0.1f, edge + new Vector3(side * Random.Range(0.3f, 1.2f), Random.Range(0.3f, 1f), Random.Range(-1f, 0.4f)), 0.42f, 0.8f);
            }
        }

        void Thud()
        {
            SoundPlayer.PlayCue(lib => lib.StoneSlam, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _sill);
            SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.8f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _sill);
            CameraShake.Add(0.7f);
            Trickle(18);
            for (int side = -1; side <= 1; side += 2)
            {
                _dust.Ring(_sill + Vector3.right * (side * 2.6f), 1.8f, 14, 0.6f);
            }
        }
    }
}
