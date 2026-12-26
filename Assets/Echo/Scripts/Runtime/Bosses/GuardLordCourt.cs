using Echo.Audio;
using Echo.Level;
using Echo.Session;
using Echo.World;
using Unity.Cinemachine;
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
    /// The sea court round the Guard-lord. From afar she is seen walking her rounds; as somebody comes near she goes in
    /// through the north door. Walking in starts the duel, brings a partner along and shuts the way back; the bells ring and
    /// she bursts out. A wipe opens the way back and she is behind her door again (players come back at the refuge outside).
    /// While her ward is up its two bells swing and glow, and light runs from each to her. A struck bell falls silent: its
    /// half of the ward is gone, and its light creeps back toward her. See <see cref="WardBells"/> for what breaks the ward.
    /// Disarming her ends the duel: she lives, gives no shard, and her door stands open.
    /// </summary>
    public sealed class GuardLordCourt : MonoBehaviour, IStageWork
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

        [SerializeField] GuardLordDoor _door;

        [Tooltip("The shared camera's group: while her ward is up both bells belong to it, so that they and everybody are in the picture.")]
        [SerializeField] CinemachineTargetGroup _group;

        [Tooltip("The camera draws back for them, and closes in again, in this time (s).")]
        [Min(0.05f)] [SerializeField] float _bellView = 0.9f;

        [Tooltip("Once disarmed, the way on opens after this long (s).")]
        [Min(0f)] [SerializeField] float _endTime = 2.2f;

        // The room a bell and its stand take in the picture (m).
        const float BellRadius = 1.6f;

        // Her own steps through the door: open while she is this near to it (m).
        const float DoorNear = 3.2f;

        WardBells _quiet;
        float _stateTime;
        bool _warded;
        bool _burst;
        bool _tried;
        float _bellsSeen;
        BossEntrance _entrance;

        public CourtState State { get; private set; }
        public GuardLord Lord => _lord;
        public SaltcoastCrownDrop CrownDrop => _crownDrop;
        public bool Closed => _barrier.activeSelf;
        public GuardLordDoor Door => _door;
        public WardBells Bells => _quiet;
        public int Wipes { get; private set; }

        /// <summary>Whether this bell (0 left, 1 right) feeds a ward now.</summary>
        public bool Feeds(int bell) => _lord.IsWarded && !_quiet.IsSilent(bell);

        /// <summary>1: she is beaten, but the piece of the crown still lies there. 2: that is taken too.</summary>
        public int Done => State != CourtState.Won ? 0 : _crownDrop != null && !_crownDrop.IsCollected ? 1 : 2;

        public void SetDone(int done)
        {
            Enter(CourtState.Won);
            _stateTime = _endTime;
            _barrier.SetActive(false);
            _lord.BeGone();
            _door.StandOpen();
            _beyond.SetActive(done >= 2);
            _door.Light(done >= 2);
            if (done < 2)
            {
                _crownDrop.LeftAt(_middle);
            }
        }

        void Awake()
        {
            _quiet = new WardBells(_lord.Config);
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
            if (!_lord.IsWarded)
            {
                return;
            }

            switch (_quiet.Strike(System.Array.IndexOf(_bells, bell), bell.LastStriker))
            {
                case WardStroke.Cracked:
                    _lord.CrackWard();
                    break;
                case WardStroke.Broken:
                    _lord.SilenceBells();
                    break;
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
                _quiet.Reset();
            }

            _warded = _lord.IsWarded;
            _quiet.Together = _lord.Together;
            _quiet.Tick(Time.deltaTime);
            ShowBells();
            MoveDoor();
            ShowBothBells(State == CourtState.Fighting && _lord.IsWarded);
            switch (State)
            {
                case CourtState.Waiting:
                    if (PartyFight.Anyone(_joinManager.Players, position => IsInside(position) && position.z >= _startZ))
                    {
                        Enter(CourtState.Fighting);
                        _barrier.SetActive(true);
                        PartyFight.BringEveryoneIn(_joinManager.Players, IsInside, _middle);
                        _lord.Begin();
                        RingIn();
                        BossGround.NotifyFightStarted();
                        if (_entrance != null)
                        {
                            _entrance.Play("GUARD-LORD", _lord != null ? _lord.transform : transform);
                        }
                    }
                    else
                    {
                        // A little further off she is out on her rounds again, so she doesn't turn back at every step.
                        float range = _lord.Config.HeedRange + (_lord.Brain.Phase == LordPhase.Waiting ? 0f : 6f);
                        _lord.Heed(PartyFight.Anyone(_joinManager.Players, position => (position - _middle).sqrMagnitude < range * range));
                    }

                    break;

                case CourtState.Fighting:
                    if (_lord.IsDisarmed)
                    {
                        Enter(CourtState.Won);
                        _barrier.SetActive(false);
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
                        BreakableCrate.MendAll(IsInside);
                        _crownDrop?.ResetDrop();
                        _barrier.SetActive(false);
                        Enter(CourtState.Waiting);
                        BossGround.NotifyFightEnded();
                    }
                    else
                    {
                        PartyFight.BringEveryoneIn(_joinManager.Players, IsInside, _middle);
                    }

                    break;

                case CourtState.Won:
                    bool crownReady = _crownDrop == null || _crownDrop.IsCollected;
                    if (_stateTime >= _endTime && crownReady)
                    {
                        _beyond.SetActive(true);
                        _door.Light(true);
                    }

                    break;
            }
        }

        /// <summary>The way back is shut and both bells ring her out.</summary>
        void RingIn()
        {
            _burst = false;
            SoundPlayer.PlayCue(lib => lib.BellWest, volume: 0.9f, pitchJitter: 0f, cooldown: 0.04f, worldPos: _bells[0].transform.position);
            SoundPlayer.PlayCue(lib => lib.BellEast, volume: 0.9f, pitchJitter: 0f, cooldown: 0.04f, worldPos: _bells[_bells.Length - 1].transform.position);
            if (_lord.Brain.Phase == LordPhase.Entrance)
            {
                _door.Rattle(_lord.Config.EntranceWait);
            }
        }

        /// <summary>Open while she goes in or out, burst open for the duel, shut in it, open for good after it.</summary>
        void MoveDoor()
        {
            GuardLordBrain brain = _lord.Brain;
            if (State == CourtState.Won)
            {
                _door.Swing(true);
            }
            else if (brain.Phase == LordPhase.Entrance)
            {
                if (!brain.Hidden && !_burst)
                {
                    _burst = true;
                    _door.Burst();
                }
            }
            else
            {
                Vector3 off = _lord.transform.position - _door.transform.position;
                _door.Swing((brain.Phase == LordPhase.Leaving || brain.Phase == LordPhase.Waiting) && new Vector2(off.x, off.z).magnitude < DoorNear);
            }
        }

        void ShowBells()
        {
            _lord.Feed(Feeds(0), Feeds(1), _quiet.Cracks > 0);
            bool rings = _lord.Brain.Phase == LordPhase.Entrance;
            bool tries = _lord.TriesBell;
            if (tries && !_tried)
            {
                // Heard from down on the path: somebody is up there.
                SoundPlayer.PlayCue(lib => lib.BellWest, volume: 0.4f, pitchJitter: 0.02f, cooldown: 0.5f, worldPos: _lord.transform.position);
            }

            _tried = tries;
            int each = _beads.Length / _bells.Length;
            for (int i = 0; i < _bells.Length; i++)
            {
                bool feeds = Feeds(i);
                Vector3 off = _bells[i].transform.position - _lord.transform.position;
                bool tried = tries && new Vector2(off.x, off.z).magnitude < 4.5f;
                _bells[i].Tolling = feeds || rings || tried;
                _lines[i].gameObject.SetActive(feeds);
                _halos[i].gameObject.SetActive(feeds);
                _halos[i].localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Time.time * 7f + i));

                // A line's pivot is at her end; its length is where the strip starts.
                float length = Vector3.Distance(_lines[i].position, _halos[i].position);
                for (int k = 0; k < each; k++)
                {
                    Transform bead = _beads[i * each + k];
                    // Silent: the light creeps back from the bell toward her, and once it is there the bell feeds her again.
                    bead.gameObject.SetActive(_lord.IsWarded);
                    float along = feeds ? Mathf.Repeat(Time.time * _beadSpeed / Mathf.Max(0.1f, length) + k / (float)each, 1f)
                        : _quiet.Back(i) * (k + 1f) / each;
                    Vector3 from = _halos[i].position;
                    from.y = _lines[i].position.y;
                    bead.position = Vector3.Lerp(from, _lines[i].position, along) + Vector3.up * 0.1f;
                }
            }
        }

        /// <summary>Takes both bells into what the camera keeps in the picture, or lets go of them, without a jerk.</summary>
        void ShowBothBells(bool wanted)
        {
            if (_group == null || !wanted && _bellsSeen <= 0f)
            {
                return;
            }

            _bellsSeen = Mathf.MoveTowards(_bellsSeen, wanted ? 1f : 0f, Time.deltaTime / _bellView);
            foreach (StrikeBell bell in _bells)
            {
                int place = _group.FindMember(bell.transform);
                if (_bellsSeen <= 0f)
                {
                    _group.RemoveMember(bell.transform);
                }
                else if (place < 0)
                {
                    _group.AddMember(bell.transform, _bellsSeen, BellRadius);
                }
                else
                {
                    _group.Targets[place].Weight = Mathf.SmoothStep(0f, 1f, _bellsSeen);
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
