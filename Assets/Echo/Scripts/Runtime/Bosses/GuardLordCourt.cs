using System.Collections.Generic;
using Echo.Audio;
using Echo.Combat;
using Echo.Level;
using Echo.Player;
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
    /// While her ward is up its bells swing and glow, one for each of them in that player's colour, and light runs from each to her.
    /// See <see cref="WardBells"/> for what breaks the ward and <see cref="WardLights"/> for how one sees it.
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

        [Tooltip("Once round the court: left, right, and those for a third and a fourth player.")]
        [SerializeField] StrikeBell[] _bells;

        [Tooltip("What the third and the fourth bell hang in: there only with as many players.")]
        [SerializeField] GameObject[] _stands = new GameObject[0];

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

        [Tooltip("The shared camera's group: while her ward is up its bells belong to it, so that they and everybody are in the picture.")]
        [SerializeField] CinemachineTargetGroup _group;

        [Tooltip("The camera draws back for them, and closes in again, in this time (s).")]
        [Min(0.05f)] [SerializeField] float _bellView = 0.9f;

        [Tooltip("Once disarmed, the way on opens after this long (s).")]
        [Min(0f)] [SerializeField] float _endTime = 2.2f;

        // The room a bell and its stand take in the picture (m).
        const float BellRadius = 1.6f;

        // Her own steps through the door: open while she is this near to it (m).
        const float DoorNear = 3.2f;

        // One chord out of the two notes there are: D, A, F sharp and the D above.
        static readonly float[] Pitches = { 1f, 1f, 1.26f, 1.335f };

        readonly List<BossTarget> _party = new List<BossTarget>();
        WardBells _quiet;
        WardLights _lights;
        float _stateTime;
        bool _warded;
        bool _burst;
        bool _tried;
        float _beat;
        float[] _bellsSeen;
        BossEntrance _entrance;

        public CourtState State { get; private set; }
        public GuardLord Lord => _lord;
        public SaltcoastCrownDrop CrownDrop => _crownDrop;
        public bool Closed => _barrier.activeSelf;
        public GuardLordDoor Door => _door;
        public WardBells Bells => _quiet;
        public int Wipes { get; private set; }

        /// <summary>Whether this bell (0 left, 1 right, 2 and 3 for a third and a fourth player) feeds a ward now.</summary>
        public bool Feeds(int bell) => _lord.IsWarded && !_quiet.IsSilent(bell);

        /// <summary>The bell with this number; <see cref="WardBells.BellOf"/> says which one waits for whom.</summary>
        public StrikeBell BellAt(int bell) => _bells[bell];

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
            var places = new Vector2[_bells.Length];
            for (int i = 0; i < _bells.Length; i++)
            {
                places[i] = new Vector2(_bells[i].transform.position.x, _bells[i].transform.position.z);
                _bells[i].IsEastBell = i % 2 == 1;
                _bells[i].Pitch = Pitches[i % Pitches.Length];
                _bells[i].Struck += OnStruck;
            }

            _quiet = new WardBells(_lord.Config, places);
            _lights = new WardLights(transform, _lord.Config, _halos, _lines, _beads, _beadSpeed);
            _bellsSeen = new float[_bells.Length];
            ShowStands();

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

            int struck = System.Array.IndexOf(_bells, bell), theirs = _quiet.BellOf(bell.LastStriker);
            switch (_quiet.Strike(struck, bell.LastStriker))
            {
                case WardStroke.NotTheirs:
                    // It flares in the colour it waits for, and so does the one that waits for them.
                    _lights.Flash(struck);
                    if (theirs >= 0)
                    {
                        _lights.Flash(theirs);
                    }

                    SoundPlayer.PlayCue(lib => lib.BellHollow, volume: 0.45f, pitchJitter: 0f, cooldown: 0.1f, worldPos: bell.transform.position, pitch: 1.3f);
                    break;
                case WardStroke.Silenced:
                    _lights.Flash(struck);
                    break;
                case WardStroke.Cracked:
                    for (int i = 0; i < _quiet.Count; i++)
                    {
                        _lights.Flash(i);
                    }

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
            PartyFight.Collect(_joinManager.Players, _party);
            _quiet.Stand(_party);
            if (_quiet.Tick(Time.deltaTime) && _warded)
            {
                Missed();
            }

            ShowStands();
            ShowBells();
            MoveDoor();
            KeepBellsInView(State == CourtState.Fighting && _lord.IsWarded);
            switch (State)
            {
                case CourtState.Waiting:
                    if (PartyFight.Anyone(_joinManager.Players, position => IsInside(position) && position.z >= _startZ))
                    {
                        Enter(CourtState.Fighting);
                        _barrier.SetActive(true);
                        PartyFight.BringEveryoneIn(_joinManager.Players, IsInside, _middle);
                        bool notices = _entrance != null && _entrance.IsToldInFull && _lord.Brain.Hidden;
                        if (!notices)
                        {
                            Come();
                        }

                        BossGround.NotifyFightStarted();
                        if (_entrance != null)
                        {
                            _entrance.Play("GUARD-LORD", _lord.transform, notices ? Come : (System.Action)null);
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
                        if (_entrance != null)
                        {
                            _entrance.Stop();
                        }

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

        void Come()
        {
            _lord.Begin();
            RingIn();
        }

        /// <summary>The way back is shut and both bells ring her out.</summary>
        void RingIn()
        {
            _burst = false;
            SoundPlayer.PlayCue(lib => lib.BellWest, volume: 0.9f, pitchJitter: 0f, cooldown: 0.04f, worldPos: _bells[0].transform.position);
            SoundPlayer.PlayCue(lib => lib.BellEast, volume: 0.9f, pitchJitter: 0f, cooldown: 0.04f, worldPos: _bells[1].transform.position);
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

        /// <summary>The light has come to a bell and nobody had struck it: it shatters there, in the colour of whoever was missed.</summary>
        void Missed()
        {
            for (int i = 0; i < _bells.Length; i++)
            {
                int whose = _quiet.Whose(i);
                if (!_quiet.WasLate(i) || whose < 0 || whose >= _joinManager.Players.Count)
                {
                    continue;
                }

                PlayerController late = _joinManager.Players[whose];
                _lights.Flash(i);
                ShardBurst.Spawn(ShardBurst.DefaultMaterial, _halos[i].position, Vector3.up, late.Color, Color.white, 14, 4.5f, 0.16f);
                SoundPlayer.PlayCue(lib => lib.BellHollow, volume: 0.8f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _bells[i].transform.position, duckAmbience: true);
            }
        }

        /// <summary>A bell for everybody who plays: the third and the fourth stand there only for them.</summary>
        void ShowStands()
        {
            for (int i = 0; i < _stands.Length; i++)
            {
                bool there = _joinManager.Players.Count > i + 2;
                if (_stands[i].activeSelf != there)
                {
                    _stands[i].SetActive(there);
                }
            }
        }

        void ShowBells()
        {
            // Struck together one half of the ward breaks for good. Alone each half is there while its bell feeds it.
            bool cracked = _quiet.Cracks > 0, joint = _quiet.Together || cracked;
            _lord.Feed(2f * (_lord.IsWarded ? _quiet.Feeding : 0) / _quiet.Count, joint || Feeds(0), joint ? !cracked : Feeds(1), cracked);
            bool rings = _lord.Brain.Phase == LordPhase.Entrance;
            bool tries = _lord.TriesBell;
            if (tries && !_tried)
            {
                // Heard from down on the path: somebody is up there.
                SoundPlayer.PlayCue(lib => lib.BellWest, volume: 0.4f, pitchJitter: 0.02f, cooldown: 0.5f, worldPos: _lord.transform.position);
            }

            _tried = tries;
            for (int i = 0; i < _bells.Length; i++)
            {
                Vector3 off = _bells[i].transform.position - _lord.transform.position;
                bool tried = tries && new Vector2(off.x, off.z).magnitude < 4.5f;
                _bells[i].Tolling = Feeds(i) || rings || tried;
            }

            // Between two rings of water, and not before the first: whoever strikes then has time to jump the next.
            GuardLordBrain brain = _lord.Brain;
            float beat = _lord.IsWarded && brain.WavesThisWard > 0 ? brain.WaveBeat / _lord.Config.BellBeat : -1f;
            if (_beat >= 0f && _beat < 1f && beat >= 1f && _quiet.Together && _quiet.Feeding == _quiet.Count)
            {
                SoundPlayer.PlayCue(lib => lib.BellWest, volume: 0.2f, pitchJitter: 0f, cooldown: 0.2f, worldPos: _lord.transform.position);
            }

            _beat = beat;
            _lights.Show(Time.deltaTime, _quiet, _lord.IsWarded, beat, _joinManager.Players);
        }

        /// <summary>Takes the bells that feed the ward into what the camera keeps in the picture, or lets go of them, without a jerk.</summary>
        void KeepBellsInView(bool wanted)
        {
            for (int i = 0; _group != null && i < _bells.Length; i++)
            {
                if (_bellsSeen[i] <= 0f && !(wanted && i < _quiet.Count))
                {
                    continue;
                }

                _bellsSeen[i] = Mathf.MoveTowards(_bellsSeen[i], wanted && i < _quiet.Count ? 1f : 0f, Time.deltaTime / _bellView);
                Transform bell = _bells[i].transform;
                int place = _group.FindMember(bell);
                if (_bellsSeen[i] <= 0f)
                {
                    _group.RemoveMember(bell);
                }
                else if (place < 0)
                {
                    _group.AddMember(bell, _bellsSeen[i], BellRadius);
                }
                else
                {
                    _group.Targets[place].Weight = Mathf.SmoothStep(0f, 1f, _bellsSeen[i]);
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
