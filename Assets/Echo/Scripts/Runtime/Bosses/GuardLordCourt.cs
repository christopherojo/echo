using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    public enum CourtState
    {
        Waiting,
        Fighting,
        Won,
    }

    /// <summary>
    /// The sea court round the Guard-lord: walking in starts the duel, brings a partner along and shuts the way back; a wipe
    /// opens it and starts her over (players come back at the refuge outside). Its two bells sound for a moment when struck;
    /// both at once break her ward. Disarming her ends it: she lives, and gives no shard.
    /// </summary>
    public sealed class GuardLordCourt : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] GuardLord _lord;

        [Tooltip("The court's floor: x min, z min, width, depth.")]
        [SerializeField] Rect _court;

        [Tooltip("The duel starts once a living player is past this Z.")]
        [SerializeField] float _startZ;

        [Tooltip("Shuts the way back while the duel runs.")]
        [SerializeField] GameObject _barrier;

        [Tooltip("Left, right.")]
        [SerializeField] StrikeBell[] _bells;

        [Tooltip("From each bell to her, lit while it sounds; pivot at her end, shortens along its local Z.")]
        [SerializeField] Transform[] _lines;

        [Tooltip("Off until the duel is over: what lies behind the court.")]
        [SerializeField] GameObject _beyond;

        [SerializeField] Caption _words;
        [SerializeField] string _greeting = "";
        [SerializeField] string _wardHint = "Ring both bells together";

        [Tooltip("How long her greeting stays (s).")]
        [Min(0f)] [SerializeField] float _greetingTime = 4f;

        [Tooltip("Once disarmed, the way on opens after this long (s).")]
        [Min(0f)] [SerializeField] float _endTime = 2.2f;

        PairedBells _paired;
        float _stateTime;
        bool _greeted;

        public CourtState State { get; private set; }
        public GuardLord Lord => _lord;
        public PairedBells Bells => _paired;
        public bool Closed => _barrier.activeSelf;
        public string Words => _words.Shown;
        public int Wipes { get; private set; }

        void Awake()
        {
            _paired = new PairedBells(_lord.Config.BellRingTime);
            foreach (StrikeBell bell in _bells)
            {
                bell.Struck += OnStruck;
            }

            _barrier.SetActive(false);
            _beyond.SetActive(false);
            ShowLines();
        }

        void OnDestroy()
        {
            foreach (StrikeBell bell in _bells)
            {
                bell.Struck -= OnStruck;
            }
        }

        bool IsInside(Vector3 position) => _court.Contains(new Vector2(position.x, position.z));

        void OnStruck(StrikeBell bell)
        {
            // Overlapping rings only mean something against the ward; otherwise they just sound.
            if (_paired.Strike(System.Array.IndexOf(_bells, bell)))
            {
                _lord.RingBells();
                _paired = new PairedBells(_lord.Config.BellRingTime);
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _stateTime += Time.deltaTime;
            _paired.Tick(Time.deltaTime);
            ShowLines();
            switch (State)
            {
                case CourtState.Waiting:
                    if (PartyFight.Anyone(_joinManager.Players, position => IsInside(position) && position.z >= _startZ))
                    {
                        Enter(CourtState.Fighting);
                        _barrier.SetActive(true);
                        PartyFight.BringEveryoneIn(_joinManager.Players, IsInside, _lord.transform.position + Vector3.back * 3f);
                        _lord.Begin();
                    }

                    break;

                case CourtState.Fighting:
                    if (_lord.IsDisarmed)
                    {
                        Enter(CourtState.Won);
                        _barrier.SetActive(false);
                        _words.Show("");
                    }
                    else if (PartyFight.EveryoneDown(_joinManager.Players))
                    {
                        Wipes++;
                        _lord.ResetFight();
                        _barrier.SetActive(false);
                        _words.Show("");
                        Enter(CourtState.Waiting);
                    }
                    else
                    {
                        PartyFight.BringEveryoneIn(_joinManager.Players, IsInside, _lord.transform.position + Vector3.back * 3f);
                        Speak();
                    }

                    break;

                case CourtState.Won:
                    if (_stateTime >= _endTime)
                    {
                        _beyond.SetActive(true);
                    }

                    break;
            }
        }

        /// <summary>The hint whenever the ward is up; before that her greeting, once.</summary>
        void Speak()
        {
            bool greeting = !_greeted && _stateTime < _greetingTime;
            if (!greeting)
            {
                _greeted = true;
            }

            string wanted = _lord.IsWarded ? _wardHint : greeting ? _greeting : "";
            if (_words.Shown != wanted)
            {
                _words.Show(wanted);
            }
        }

        void ShowLines()
        {
            for (int i = 0; i < _lines.Length; i++)
            {
                float sounding = _paired.Sounding(i);
                _lines[i].gameObject.SetActive(sounding > 0f);
                _lines[i].localScale = new Vector3(1f, 1f, Mathf.Max(0.001f, sounding));
            }
        }

        void Enter(CourtState state)
        {
            State = state;
            _stateTime = 0f;
        }
    }
}
