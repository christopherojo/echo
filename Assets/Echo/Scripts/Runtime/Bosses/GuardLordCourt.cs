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
    /// opens it and starts her over (players come back at the refuge outside). While her ward is up its two bells swing and
    /// glow, and light runs from each to her. A struck bell falls silent for a while: its light stops and its half of the
    /// ward is gone. Both silent break it. Disarming her ends the duel: she lives, and gives no shard.
    /// </summary>
    public sealed class GuardLordCourt : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] GuardLord _lord;

        [Tooltip("The court's floor: x min, z min, width, depth.")]
        [SerializeField] Rect _court;

        [Tooltip("The duel starts once a living player is past this Z.")]
        [SerializeField] float _startZ;

        [Tooltip("Where a partner is brought in beside.")]
        [SerializeField] Vector3 _middle;

        [Tooltip("Shuts the way back while the duel runs.")]
        [SerializeField] GameObject _barrier;

        [Tooltip("Left, right.")]
        [SerializeField] StrikeBell[] _bells;

        [Tooltip("The line on the floor from each bell to her, lit while the bell feeds her ward.")]
        [SerializeField] Transform[] _lines;

        [Tooltip("The glow round each bell while it feeds her ward.")]
        [SerializeField] Transform[] _halos;

        [Tooltip("Light running along the lines to her, the same number for each bell.")]
        [SerializeField] Transform[] _beads = new Transform[0];

        [Tooltip("How fast the light runs (m/s).")]
        [SerializeField] float _beadSpeed = 5f;

        [Tooltip("Off until the duel is over and the Crown Piece is collected: what lies behind the court.")]
        [SerializeField] GameObject _beyond;

        [Tooltip("Floating glowing Crown Piece dropped when Guard-lord is disarmed (PT-29).")]
        [SerializeField] SaltcoastCrownDrop _crownDrop;

        [SerializeField] Caption _words;
        [SerializeField] string _greeting = "";
        [SerializeField] string _wardHint = "The bells feed her ward. Silence them both!";
        [SerializeField] string _otherBellHint = "Now the other bell!";

        [Tooltip("How long her greeting stays (s).")]
        [Min(0f)] [SerializeField] float _greetingTime = 4f;

        [Tooltip("Once disarmed, the way on opens after this long (s).")]
        [Min(0f)] [SerializeField] float _endTime = 2.2f;

        PairedBells _quiet;
        float _stateTime;
        bool _greeted;
        bool _warded;
        BossEntrance _entrance;

        public CourtState State { get; private set; }
        public GuardLord Lord => _lord;
        public SaltcoastCrownDrop CrownDrop => _crownDrop;
        public bool Closed => _barrier.activeSelf;
        public string Words => _words.Shown;
        public int Wipes { get; private set; }

        /// <summary>Whether this bell (0 left, 1 right) feeds a ward now.</summary>
        public bool Feeds(int bell) => _lord.IsWarded && _quiet.Sounding(bell) <= 0f;

        void Awake()
        {
            _quiet = new PairedBells(_lord.Config.BellQuietTime);
            for (int i = 0; i < _bells.Length; i++)
            {
                _bells[i].IsEastBell = i > 0;
                _bells[i].Struck += OnStruck;
            }

            _barrier.SetActive(false);
            _beyond.SetActive(false);
        }

        void Start()
        {
            ShowBells(); // not in Awake: she may not be awake yet
            _entrance = BossEntrance.Ensure(gameObject, _joinManager, "GUARD-LORD", _lord != null ? _lord.transform : transform);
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
            // Without a ward they only ring.
            if (_lord.IsWarded && _quiet.Strike(System.Array.IndexOf(_bells, bell)))
            {
                _lord.SilenceBells();
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _stateTime += Time.deltaTime;
            if (_lord.IsWarded && !_warded)
            {
                _quiet = new PairedBells(_lord.Config.BellQuietTime);
            }

            _warded = _lord.IsWarded;
            _quiet.Tick(Time.deltaTime);
            ShowBells();
            switch (State)
            {
                case CourtState.Waiting:
                    if (PartyFight.Anyone(_joinManager.Players, position => IsInside(position) && position.z >= _startZ))
                    {
                        Enter(CourtState.Fighting);
                        _barrier.SetActive(true);
                        PartyFight.BringEveryoneIn(_joinManager.Players, IsInside, _middle);
                        _lord.Begin();
                        BossGround.NotifyFightStarted();
                        if (_entrance != null)
                        {
                            _entrance.Play("GUARD-LORD", _lord != null ? _lord.transform : transform);
                        }
                    }

                    break;

                case CourtState.Fighting:
                    if (_lord.IsDisarmed)
                    {
                        Enter(CourtState.Won);
                        _barrier.SetActive(false);
                        _words.Show("");
                        BossGround.NotifyFightEnded();
                        if (_crownDrop != null)
                        {
                            Vector3 dropAt = _lord.transform.position;
                            dropAt.x = Mathf.Clamp(dropAt.x, _court.xMin + 1.5f, _court.xMax - 1.5f);
                            dropAt.z = Mathf.Clamp(dropAt.z, _court.yMin + 1.5f, _court.yMax - 2.0f);
                            _crownDrop.DropAt(dropAt);
                        }
                    }
                    else if (PartyFight.EveryoneDown(_joinManager.Players))
                    {
                        Wipes++;
                        _lord.ResetFight();
                        _crownDrop?.ResetDrop();
                        _barrier.SetActive(false);
                        _words.Show("");
                        Enter(CourtState.Waiting);
                        BossGround.NotifyFightEnded();
                    }
                    else
                    {
                        PartyFight.BringEveryoneIn(_joinManager.Players, IsInside, _middle);
                        Speak();
                    }

                    break;

                case CourtState.Won:
                    bool crownReady = _crownDrop == null || _crownDrop.IsCollected;
                    if (_stateTime >= _endTime && crownReady)
                    {
                        _beyond.SetActive(true);
                    }

                    break;
            }
        }

        /// <summary>What to do about the ward while it is up; before that her greeting, once.</summary>
        void Speak()
        {
            bool greeting = !_greeted && _stateTime < _greetingTime;
            if (!greeting)
            {
                _greeted = true;
            }

            string wanted = _lord.IsWarded ? Feeds(0) && Feeds(1) ? _wardHint : _otherBellHint : greeting ? _greeting : "";
            if (_words.Shown != wanted)
            {
                _words.Show(wanted);
            }
        }

        void ShowBells()
        {
            _lord.Feed(Feeds(0), Feeds(1));
            int each = _beads.Length / _bells.Length;
            for (int i = 0; i < _bells.Length; i++)
            {
                bool feeds = Feeds(i);
                _bells[i].Tolling = feeds;
                _lines[i].gameObject.SetActive(feeds);
                _halos[i].gameObject.SetActive(feeds);
                _halos[i].localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Time.time * 7f + i));

                // A line's pivot is at her end; its length is where the strip starts.
                float length = Vector3.Distance(_lines[i].position, _halos[i].position);
                for (int k = 0; k < each; k++)
                {
                    Transform bead = _beads[i * each + k];
                    bead.gameObject.SetActive(feeds);
                    float along = Mathf.Repeat(Time.time * _beadSpeed / Mathf.Max(0.1f, length) + k / (float)each, 1f);
                    Vector3 from = _halos[i].position;
                    from.y = _lines[i].position.y;
                    bead.position = Vector3.Lerp(from, _lines[i].position, along) + Vector3.up * 0.1f;
                }
            }
        }

        void Enter(CourtState state)
        {
            State = state;
            _stateTime = 0f;
        }
    }
}
