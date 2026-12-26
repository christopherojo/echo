using System.Linq;
using Echo.Audio;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// A gate that opens when all its seals are broken, in any order. A broken seal shakes the whole stage, and its light flies
    /// over to the gate and into its lamp there; the camera looks after it once nobody is being fought. Whoever stands before
    /// the shut gate sees sparks leave the dark lamps for the seals that are still whole.
    /// </summary>
    public sealed class SealedGate : MonoBehaviour, IStageWork
    {
        // Sparks set out from the dark lamps this often (s), and take so long (s).
        const float AskEvery = 4.5f, AskFlight = 1.7f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] SaltPansConfig _config;
        [SerializeField] Seal[] _seals = new Seal[0];

        [Tooltip("One light over the gate for each seal, lit once it is broken.")]
        [SerializeField] GameObject[] _lights = new GameObject[0];

        [SerializeField] LiftGate _gate;

        [Tooltip("In front of the gate: x min, z min, width, depth.")]
        [SerializeField] Rect _before;

        [Tooltip("What the camera looks at when a lamp lights.")]
        [SerializeField] Vector3 _lookAt;
        [SerializeField] Material _glow;
        [SerializeField] Material _sparks;

        readonly Collider[] _near = new Collider[64];
        bool[] _sent;
        int _lit;
        float _look;
        float _untilAsk;

        public int Broken { get; private set; }
        public int Total => _seals.Length;
        public bool IsOpen => Broken == _seals.Length;

        /// <summary>Lamps that burn: a little behind <see cref="Broken"/>, as each light has to get here.</summary>
        public int Lit => _lit;

        void Awake()
        {
            _sent = new bool[_seals.Length];
        }

        /// <summary>One bit for each broken seal.</summary>
        public int Done
        {
            get
            {
                int broken = 0;
                for (int i = 0; i < _sent.Length; i++)
                {
                    broken |= _sent[i] ? 1 << i : 0;
                }

                return broken;
            }
        }

        public void SetDone(int done)
        {
            for (int i = 0; i < _seals.Length; i++)
            {
                if ((done & 1 << i) != 0 && !_sent[i])
                {
                    _sent[i] = true;
                    _lights[i].SetActive(true);
                    _lit++;
                }
            }

            Broken = _lit;
            if (IsOpen)
            {
                _gate.SetDone(1);
            }
        }

        void Start()
        {
            foreach (GameObject lamp in _lights)
            {
                lamp.SetActive(false);
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            Broken = _seals.Count(seal => seal.IsDone);
            for (int i = 0; i < _seals.Length; i++)
            {
                if (_seals[i].IsDone && !_sent[i])
                {
                    _sent[i] = true;
                    Break(i);
                }
            }

            Look();
            Ask();
        }

        void Break(int seal)
        {
            Vector3 from = _seals[seal].Heart;
            CameraShake.Add(0.85f);
            SoundPlayer.PlayCue(lib => lib.WardOpen, volume: 0.95f, pitchJitter: 0f, cooldown: 0.1f, worldPos: from);
            ShardBurst.Spawn(_sparks, from, Vector3.up, new Color(1f, 0.86f, 0.42f), Color.white, 30, 8f, 0.24f);
            _look = _config.LookWaits;
            SealFlight.Send(transform, _glow, from, _lights[seal].transform.position, _config.SealFlight, 0.7f, () => Arrive(seal));
        }

        void Arrive(int seal)
        {
            _lights[seal].SetActive(true);
            _lit++;
            Vector3 at = _lights[seal].transform.position;
            ShardBurst.Spawn(_sparks, at, Vector3.back + Vector3.up, new Color(1f, 0.86f, 0.42f), Color.white, 24, 7f, 0.22f);
            SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.9f, pitchJitter: 0f, cooldown: 0.08f, worldPos: at);
            CameraShake.Add(0.4f);
            if (_lit == _seals.Length)
            {
                CameraShake.Add(0.9f);
                _gate.Open();
            }
        }

        /// <summary>The camera goes over once, when nobody is in danger; it doesn't wait for that for ever.</summary>
        void Look()
        {
            if (_look <= 0f)
            {
                return;
            }

            _look -= Time.deltaTime;
            if (Calm())
            {
                _look = 0f;
                MechanismCameraFocus.Play(this, _lookAt, _config.GateLook + (IsOpen ? 1.4f : 0f), focusWeight: 9f);
            }
        }

        bool Calm()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                int count = Physics.OverlapSphereNonAlloc(player.transform.position, _config.LookClear, _near, Physics.AllLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    var enemy = _near[i].GetComponentInParent<Enemy>();
                    if (enemy != null && !enemy.IsDead && enemy.IsRoused)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        void Ask()
        {
            _untilAsk -= Time.deltaTime;
            if (IsOpen || _untilAsk > 0f || !PartyFight.Anyone(_joinManager.Players, at => _before.Contains(new Vector2(at.x, at.z))))
            {
                return;
            }

            _untilAsk = AskEvery;
            for (int i = 0; i < _seals.Length; i++)
            {
                if (!_sent[i])
                {
                    SealFlight.Send(transform, _glow, _lights[i].transform.position, _seals[i].Heart, AskFlight, 0.32f);
                }
            }
        }
    }
}
