using Echo.Audio;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    public enum MillFightState
    {
        /// <summary>Open from the south; the north route is shut.</summary>
        Waiting,
        Fighting,

        /// <summary>The Hare is down; the shard waits at the court centre.</summary>
        Won,

        /// <summary>The shard is taken: the wheel settles and the north route is open.</summary>
        Done,
    }

    /// <summary>
    /// The mill court around the Mill Hare: walking in starts the fight and brings a partner who is behind in beside a
    /// player who is inside, so nobody is shut out; the way back closes while it runs. A wipe resets the Hare and opens
    /// the way back (players return to the checkpoint before the court). Defeat leaves one shared crown shard; taking it
    /// settles the wheel's afterimage and opens the north route. The won state lives in the scene, so retrying from a
    /// later checkpoint keeps it. (There is no save system yet: quitting loses it.)
    /// </summary>
    public sealed class MillHareArena : MonoBehaviour, IStageWork
    {
        [SerializeField] MillHare _hare;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Vector3 _centre = new Vector3(13f, 0f, 208f);

        [Tooltip("Walking this close to the centre (m) starts the fight.")]
        [SerializeField] float _startRadius = 7.8f;

        [Tooltip("The court's radius (m): anyone outside it while the fight runs is brought in.")]
        [SerializeField] float _courtRadius = 9.1f;

        [SerializeField] GameObject _southGate;
        [SerializeField] GameObject _northGate;
        [SerializeField] GameObject _shard;
        [SerializeField] Transform _wheelGhost;
        [SerializeField] Transform _wheel;

        [Tooltip("How long the wheel's afterimage takes to settle into the wheel (s).")]
        [SerializeField] float _settleTime = 1.5f;

        float _wonTime;
        float _settle;
        Vector3 _ghostStartPosition;
        Quaternion _ghostStartRotation;
        BossEntrance _entrance;

        public MillFightState State { get; private set; }
        public MillHare Hare => _hare;
        public GameObject Shard => _shard;
        public bool SouthClosed => _southGate != null && _southGate.activeSelf;
        public bool NorthOpen => _northGate == null || !_northGate.activeSelf;

        /// <summary>Crown shards taken here: 0 or 1, never more.</summary>
        public int ShardsTaken { get; private set; }

        public int Wipes { get; private set; }

        /// <summary>1: it is beaten, but its piece of the crown still lies there. 2: they have that too.</summary>
        public int Done => State == MillFightState.Done ? 2 : State == MillFightState.Won ? 1 : 0;

        public void SetDone(int done)
        {
            if (_hare != null)
            {
                _hare.gameObject.SetActive(false);
            }

            State = MillFightState.Won;
            _wonTime = 3600f;
            SetGates(south: false, north: true);
            if (done < 2)
            {
                return;
            }

            State = MillFightState.Done;
            ShardsTaken = 1;
            SetGates(south: false, north: false);
            if (_shard != null)
            {
                _shard.SetActive(false);
            }

            if (_wheelGhost != null)
            {
                _wheelGhost.gameObject.SetActive(false);
            }
        }

        void Awake()
        {
            if (_wheelGhost != null)
            {
                _ghostStartPosition = _wheelGhost.position;
                _ghostStartRotation = _wheelGhost.rotation;
            }

            SetGates(south: false, north: true);
            if (_shard != null)
            {
                Echo.World.CrownPieceView.Dress(_shard, 1);
                _shard.SetActive(false);
            }
        }

        void Start()
        {
            _entrance = BossEntrance.Ensure(gameObject, _joinManager, "MILL HARE", _hare != null ? _hare.transform : transform);
        }

        void Update()
        {
            if (GamePause.IsPaused || _hare == null)
            {
                return;
            }

            switch (State)
            {
                case MillFightState.Waiting:
                    if (PartyFight.Anyone(_joinManager.Players, position => IsWithin(position, _startRadius)))
                    {
                        State = MillFightState.Fighting;
                        PartyFight.BringEveryoneIn(_joinManager.Players, IsOnCourt, _centre);
                        SetGates(south: true, north: true);
                        bool notices = _entrance != null && _entrance.IsToldInFull;
                        if (!notices)
                        {
                            _hare.Begin();
                        }

                        BossGround.NotifyFightStarted();
                        if (_entrance != null)
                        {
                            _entrance.Play("MILL HARE", _hare.transform, notices ? _hare.Begin : (System.Action)null);
                        }
                    }

                    break;

                case MillFightState.Fighting:
                    if (_hare.IsDefeated)
                    {
                        State = MillFightState.Won;
                        _wonTime = 0f;
                        SetGates(south: false, north: true);
                        BossGround.NotifyFightEnded();
                    }
                    else if (PartyFight.EveryoneDown(_joinManager.Players))
                    {
                        Wipes++;
                        if (_entrance != null)
                        {
                            _entrance.Stop();
                        }

                        _hare.ResetFight();
                        BreakableCrate.MendAll(IsOnCourt);
                        SetGates(south: false, north: true);
                        State = MillFightState.Waiting;
                        BossGround.NotifyFightEnded();
                    }
                    else
                    {
                        // A partner who joins or drops back mid-fight is never stuck behind the closed gate.
                        PartyFight.BringEveryoneIn(_joinManager.Players, IsOnCourt, _centre);
                    }

                    break;

                case MillFightState.Won:
                    _wonTime += Time.deltaTime;
                    if (_shard != null)
                    {
                        bool show = _shard.activeSelf || (_wonTime >= _hare.Config.ShardDelay && !Echo.UI.BossVictoryOverlay.IsOnScreen);
                        _shard.SetActive(show);
                        if (show)
                        {
                            if (TakerOfShard() != null)
                            {
                                TakeShard();
                            }
                        }
                    }

                    break;

                case MillFightState.Done:
                    SettleWheel();
                    break;
            }
        }

        void TakeShard()
        {
            SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.95f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _shard.transform.position, duckAmbience: true);
            ShardsTaken = 1;
            PlayerController taker = TakerOfShard();
            if (taker != null)
            {
                StageStats.Current?.RecordCrownPiece(taker.PlayerIndex);
            }

            _shard.SetActive(false);
            SetGates(south: false, north: false);
            State = MillFightState.Done;
            _settle = 0f;
            Echo.UI.CrownProgressOverlay.ShowShardRecovered(1, "MILL HARE");
        }

        PlayerController TakerOfShard()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 offset = player.transform.position - _shard.transform.position;
                offset.y = 0f;
                if (offset.magnitude <= _hare.Config.ShardPickupRadius)
                {
                    return player;
                }
            }

            return null;
        }

        void SettleWheel()
        {
            if (_wheelGhost == null || !_wheelGhost.gameObject.activeSelf)
            {
                return;
            }

            _settle += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_settle / _settleTime));
            Vector3 to = _wheel != null ? _wheel.position : _ghostStartPosition;
            Quaternion toRotation = _wheel != null ? _wheel.rotation : _ghostStartRotation;
            _wheelGhost.SetPositionAndRotation(Vector3.Lerp(_ghostStartPosition, to, t), Quaternion.Slerp(_ghostStartRotation, toRotation, t));
            if (t >= 1f)
            {
                _wheelGhost.gameObject.SetActive(false);
            }
        }

        public bool WheelSettled => _wheelGhost == null || !_wheelGhost.gameObject.activeSelf;

        void SetGates(bool south, bool north)
        {
            if (_southGate != null)
            {
                _southGate.SetActive(south);
            }

            if (_northGate != null)
            {
                _northGate.SetActive(north);
            }
        }

        /// <summary>True when the position is on the court (within its radius).</summary>
        public bool IsOnCourt(Vector3 position) => IsWithin(position, _courtRadius);

        bool IsWithin(Vector3 position, float radius)
        {
            Vector3 offset = position - _centre;
            offset.y = 0f;
            return offset.magnitude <= radius;
        }
    }
}
