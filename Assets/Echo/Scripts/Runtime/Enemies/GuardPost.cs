using System;
using System.Collections.Generic;
using Echo.Bosses;
using Echo.Combat;
using Echo.Level;
using Echo.Session;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// Enemies that arrive visibly from shards when the party nears, stagger large 2P groups into mixed-archetype
    /// waves so players have room to move (Issue 5 / D62), and dissolve when a boss fight starts (Issue 4). A new try and Continue
    /// bring back everybody, also those beaten before the checkpoint (N230): they rise once the party is on its way and has given
    /// them room. Only those a story called and who were beaten before the checkpoint stay away.
    /// </summary>
    public sealed class GuardPost : MonoBehaviour, IStageWork
    {
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("One entry per guard: what stands there, where its feet are, and which way it faces (degrees, 0 is north).")]
        [SerializeField] Enemy[] _prefabs = Array.Empty<Enemy>();
        [SerializeField] Vector3[] _places = Array.Empty<Vector3>();
        [SerializeField] float[] _yaws = Array.Empty<float>();

        [Tooltip("The last so many of them are there only while two or more play.")]
        [SerializeField, Min(0)] int _forTwo;

        [Tooltip("When someone joins or leaves, those come and go only while every player is this far from their places (m).")]
        [SerializeField, Min(0f)] float _unseenFrom = 20f;

        [Tooltip("Empty until it is called.")]
        [SerializeField] bool _onCall;

        [Tooltip("With this, their places are on a floor that moves: they go up and down with it.")]
        [SerializeField] Transform _floor;

        [Tooltip("With this, those who are called rise out of a burst of violet shards, in plain sight. Without, they are placed where nobody looks.")]
        [SerializeField] Material _shards;

        [Tooltip("Distance at which a waiting group arrives visibly from shards ahead of the party (m).")]
        [SerializeField, Min(1f)] float _arriveRange = GuardArrival.DefaultArriveRange;

        [Tooltip("Max simultaneous active guards in 2P before extra guards wait in staggered reinforcement waves (Issue 5).")]
        [SerializeField, Min(1)] int _maxActiveTogether = GuardWavePlan.DefaultMaxActiveTogether;

        [Tooltip("Caps total 2P extra guards fielded by this post across all waves so fights stay readable (Issue 5).")]
        [SerializeField, Min(1)] int _maxExtrasTogether = GuardWavePlan.DefaultMaxExtrasTogether;

        // How near a guard of another group has to be to somebody to count as one of the fight (m), and how much room a
        // group that had to wait needs before it rises (m).
        const float FightRange = 14f, RoomToRise = 3f, TimeToNotice = 5f;

        // After a new try: so far has somebody to be from where they came back, and so much room those who come again wait for (m).
        const float OnTheWay = 4f, RoomAfterReturn = 6f;

        // They don't wait for room longer than this; then they rise at places of theirs where nobody stands (s). And so long
        // after somebody joined their extra foes come, if nobody has fallen by then (s).
        const float Patience = 2.5f, Breath = 3f;

        /// <summary>In <see cref="Done"/>, over the two bits that tell how far the post is: whose memory has been given.</summary>
        const int GivenFrom = 2, MostGiven = 29;

        static readonly List<GuardPost> s_posts = new List<GuardPost>();

        readonly List<Enemy> _alive = new List<Enemy>();
        readonly List<Vector3> _livingPlayers = new List<Vector3>(4);
        readonly List<Vector3> _spots = new List<Vector3>();
        readonly List<Vector3> _taken = new List<Vector3>();
        readonly List<int> _order = new List<int>();
        float _share = 1f;
        int _nextIndex;
        int _activeCap;
        bool _called;
        bool _arrived;
        bool _heldBack;
        bool _comesNext;
        float _arrivedAt = float.NegativeInfinity;
        float _crowdedSince = float.NegativeInfinity;
        float _latecomersAt = float.NegativeInfinity;
        bool _dismissedForBoss;
        int _postedFor;
        int _given;
        bool _wiped;
        bool _returned;
        bool _comesBack;
        bool _calledOverAndOver;
        bool _clearedAtCheckpoint;
        bool _forGood;
        bool _emptied;

        /// <summary>The guards still standing.</summary>
        public IReadOnlyList<Enemy> Alive => _alive;

        /// <summary>True once this group has visibly arrived.</summary>
        public bool Arrived => _arrived;

        /// <summary>A story has called those on call here, and they haven't gone away since with a lost try.</summary>
        public bool IsCalled => _called;

        /// <summary>Total guards this post plans to field across its opening wave and staggered reserves.</summary>
        public int PlannedCount => _order.Count;

        /// <summary>Guards waiting in reserve to rise once some of the active group have fallen.</summary>
        public int ReserveCount => Math.Max(0, _order.Count - _nextIndex);

        /// <summary>Every guard has been beaten. A new try brings them back.</summary>
        public bool Cleared { get; private set; }

        /// <summary>Raised once, when the last guard falls.</summary>
        public event Action Emptied;

        bool Together => Difficulty.Together(_joinManager.Players.Count);

        /// <summary>For how many the fight is meant (<see cref="Difficulty"/>).</summary>
        int Fighters => Difficulty.Fighters(_joinManager.Players.Count);
        float EffectiveArriveRange => Mathf.Min(_arriveRange, GuardArrival.DefaultArriveRange);

        /// <summary>So many of them come even when one plays alone.</summary>
        int ForOne => Math.Max(0, _prefabs.Length - _forTwo);

        Vector3 _floorRest, _floorMoved;

        /// <summary>How far the ground they stand on has moved (a lift, a wagon).</summary>
        Vector3 Moved => _floor != null ? _floor.position - _floorRest : Vector3.zero;

        void Awake()
        {
            _floorRest = _floor != null ? _floor.position : Vector3.zero;
        }

        void OnEnable()
        {
            s_posts.Add(this);
            BossGround.FightStarted += OnBossFightStarted;
            PartyReturn.Saved += Remember;
            PartyReturn.WentBack += GoBack;
        }

        void OnDisable()
        {
            s_posts.Remove(this);
            BossGround.FightStarted -= OnBossFightStarted;
            PartyReturn.Saved -= Remember;
            PartyReturn.WentBack -= GoBack;
        }

        void Remember()
        {
            _clearedAtCheckpoint = Cleared;
        }

        /// <summary>
        /// The party tries again (N230). Everybody who stands here comes back, whenever they were beaten. Those a story called come back
        /// if they weren't beaten before the last checkpoint, as soon as the party is near; whoever is called over and over waits for that.
        /// </summary>
        void GoBack()
        {
            _returned = true;
            if (_forGood || _onCall && !_called && !Cleared || _onCall && Cleared && _clearedAtCheckpoint && !_calledOverAndOver)
            {
                return;
            }

            _comesBack = _onCall && !_calledOverAndOver && !_dismissedForBoss;
            _called = _onCall;
            Cleared = false;
            _wiped = true;
        }

        void Start()
        {
            // Continue puts the party at a checkpoint, and nobody rises at their feet there.
            _returned |= _joinManager.CameBackTo != null;
            if (!_onCall && !Cleared)
            {
                _arrived = false;
                SetUp(pendingArrival: true);
            }
        }

        /// <summary>
        /// 1: nobody will stand here any more. 2: they have been called, and somebody still has to beat them. 0: they stand here when the
        /// party comes, beaten before or not. Over that, one bit for each guard who has given their memory.
        /// </summary>
        public int Done => (_forGood ? 1 : !_onCall || _calledOverAndOver ? 0 : Cleared ? 1 : _called ? 2 : 0) | _given << GivenFrom;

        /// <summary>Nobody stands here any more, and nobody is called; or those who were called wait until the party comes.</summary>
        public void SetDone(int done)
        {
            _given = done >> GivenFrom;
            switch (done & 3)
            {
                case 0:
                    // Whoever waits here already was put there before it was known who has given their memory.
                    if (_given != 0 && _alive.Count > 0)
                    {
                        Dismiss(_alive);
                        SetUp(pendingArrival: true);
                    }

                    return;
                case 2:
                    if (isActiveAndEnabled && _onCall)
                    {
                        _called = _returned = true;
                        _arrived = false;
                        SetUp(pendingArrival: true);
                    }

                    return;
            }

            Dismiss(_alive);
            _nextIndex = _order.Count;
            _called = _arrived = true;
            Cleared = _emptied = _clearedAtCheckpoint = _forGood = true;
        }

        /// <summary>
        /// Brings the guards of a post on call, once. They know where the party is. With two they wait as well while another group
        /// is still at it. A post that is switched off has none.
        /// </summary>
        public void Call()
        {
            if (isActiveAndEnabled && _onCall && !_called && !Cleared && !_dismissedForBoss)
            {
                CollectLivingPlayers();
                _called = true;
                _wiped = _returned = false;
                _arrived = GuardWavePlan.MayJoin(OthersFighting(), Together);
                _heldBack = _comesNext = !_arrived;
                SetUp(pendingArrival: !_arrived);
            }
        }

        /// <summary>
        /// A group on call that has been beaten comes once more; one that is still there stays as it is. Whoever calls this way does so
        /// again after a lost try, when their part of the stage has begun anew.
        /// </summary>
        public void CallAgain()
        {
            _calledOverAndOver = true;
            if (_onCall && Cleared && !_forGood)
            {
                Cleared = false;
                _called = false;
            }

            Call();
        }

        void OnBossFightStarted()
        {
            if (Cleared || _dismissedForBoss || (_alive.Count == 0 && ReserveCount == 0))
            {
                return;
            }

            _dismissedForBoss = true;
            Dissolve(_alive);
            _nextIndex = _order.Count;
        }

        void SetUp(bool pendingArrival)
        {
            if (pendingArrival)
            {
                CollectLivingPlayers();
                if (MayArrive())
                {
                    _arrived = true;
                    pendingArrival = false;
                }
            }

            _order.Clear();
            _nextIndex = 0;
            _latecomersAt = float.NegativeInfinity;
            _floorMoved = Moved;
            Plan(_order);

            int initial = Math.Min(_activeCap, _order.Count);
            SpawnFromOrder(initial, alertOverride: _onCall, pendingArrival: pendingArrival, isReinforcement: false);
        }

        /// <summary>Who comes, and in which order, for as many as the fight is meant for now.</summary>
        void Plan(List<int> order)
        {
            _postedFor = Fighters;
            int soloCount = ForOne;
            string[] kinds = new string[_prefabs.Length];
            for (int i = 0; i < _prefabs.Length; i++)
            {
                kinds[i] = _prefabs[i] != null ? _prefabs[i].name : "";
            }

            order.AddRange(GuardWavePlan.OrderForMix(kinds, soloCount, _forTwo, Together, _maxActiveTogether, _maxExtrasTogether));
            _activeCap = GuardWavePlan.ActiveCap(soloCount, order.Count, Together, _maxActiveTogether);
            // Only now: they come after the fallen, and no more stand at a time than for two, or one more for three and four.
            int forTwo = order.Count;
            GuardReserve.Add(order, _prefabs.Length, _joinManager.Players.Count);
            _share = Difficulty.ShareOf(forTwo, order.Count);
            _activeCap = Math.Min(order.Count, _activeCap + GuardWavePlan.RoomForMany(_joinManager.Players.Count, _activeCap));
        }

        /// <summary>
        /// Somebody joined or left, or the difficulty was changed. Those who wait unseen, or stand far off and whole, are put there anew.
        /// In the middle of a fight whoever stands goes on, and only those behind them change (N232).
        /// </summary>
        void CountAnew()
        {
            if (!_arrived || _alive.Count == _nextIndex && Unseen())
            {
                Dismiss(_alive);
                SetUp(pendingArrival: !_arrived);
                return;
            }

            var plan = new List<int>();
            Plan(plan);
            GuardWavePlan.GoOnWith(_order, _nextIndex, plan);
            _latecomersAt = Time.time + Breath;
        }

        void SpawnFromOrder(int count, bool alertOverride, bool pendingArrival, bool isReinforcement)
        {
            CollectLivingPlayers();
            CollectPlaces();
            for (int n = 0; n < count && _nextIndex < _order.Count; n++)
            {
                int nth = _nextIndex, i = _order[_nextIndex++];
                Vector3 at = _spots[i];
                if (!pendingArrival)
                {
                    at = GuardArrival.PickPlace(at, _spots, _taken, _livingPlayers, isReinforcement || _onCall ? GuardArrival.MinAmbushClearance : RoomToRise);
                    _taken.Add(at);
                }

                Enemy guard = Instantiate(_prefabs[i], at, Quaternion.Euler(0f, _yaws[i], 0f));
                guard.name = _prefabs[i].name;
                guard.Initialize(_joinManager.Players, alert: alertOverride, pendingArrival: pendingArrival);
                Watch(guard, nth);
                if (!pendingArrival)
                {
                    guard.BeginArrival(_shards);
                }

                _alive.Add(guard);
            }
        }

        /// <summary>Everybody gives their memory once in a stage: those who come back after a lost try have none left to give.</summary>
        /// <param name="nth">Where they stand in the order: from the third fighter on two may come to the same place, one after the other.</param>
        void Watch(Enemy guard, int nth)
        {
            int own = 1 << Math.Min(nth, MostGiven - 1);
            guard.MemoryShare = _share;
            guard.GivesMemory = (_given & own) == 0;
            guard.Died += _ => _given |= own;
        }

        /// <summary>The places of this post where they are now, and those where one of its guards stands.</summary>
        void CollectPlaces()
        {
            _spots.Clear();
            foreach (Vector3 place in _places)
            {
                _spots.Add(place + Moved);
            }

            _taken.Clear();
            foreach (Enemy guard in _alive)
            {
                if (guard != null && !guard.IsDead)
                {
                    _taken.Add(guard.transform.position);
                }
            }
        }

        /// <summary>Those who waited out of sight rise, each at their place unless somebody stands there.</summary>
        void Rise()
        {
            CollectPlaces();
            _taken.Clear();
            foreach (Enemy guard in _alive)
            {
                if (guard == null || guard.IsDead)
                {
                    continue;
                }

                if (guard.IsPendingArrival)
                {
                    guard.transform.position = GuardArrival.PickPlace(guard.transform.position + Moved - _floorMoved, _spots, _taken, _livingPlayers, RoomToRise);
                }

                _taken.Add(guard.transform.position);
                guard.BeginArrival(_shards);
            }
        }

        /// <summary>The party stands again after everyone was down: from the beginning.</summary>
        void BeginAnew()
        {
            _wiped = _dismissedForBoss = false;
            Dismiss(_alive);
            _order.Clear();
            _nextIndex = 0;
            _arrived = _heldBack = _comesNext = false;
            _crowdedSince = float.NegativeInfinity;
            _returned = true;
            _called = _onCall && _comesBack;
            _comesBack = false;
            if (!_onCall || _called)
            {
                SetUp(pendingArrival: true);
            }
        }

        void Update()
        {
            if (Cleared || _onCall && !_called || GamePause.IsPaused)
            {
                return;
            }

            if (PartyFight.EveryoneDown(_joinManager.Players))
            {
                _wiped = true;
                return;
            }

            if (_wiped)
            {
                BeginAnew();
                return;
            }

            if (_dismissedForBoss)
            {
                return;
            }

            _alive.RemoveAll(guard => guard == null || guard.IsDead);
            bool others = _postedFor != Fighters && (_forTwo > 0 || Math.Max(_postedFor, Fighters) > 2);
            if (others || Time.time < _latecomersAt && _alive.Count == _nextIndex && Unseen())
            {
                CountAnew();
            }

            if (_arrived)
            {
                int reinforce = _alive.Count > 0 && Time.time < _latecomersAt ? 0 : GuardWavePlan.ReinforcementsToSpawn(_alive.Count, ReserveCount, _activeCap, GuardWavePlan.FallenFirst(Difficulty.Pressure(_joinManager.Players.Count)));
                if (reinforce > 0 && Together)
                {
                    CollectLivingPlayers();
                    reinforce = GuardWavePlan.RoomLeft(reinforce, _alive.Count, OthersFighting(), _activeCap, true);
                }

                if (reinforce > 0)
                {
                    SpawnFromOrder(reinforce, alertOverride: true, pendingArrival: false, isReinforcement: true);
                }
            }

            if (_alive.Count == 0 && ReserveCount == 0)
            {
                Cleared = true;
                if (!_emptied)
                {
                    _emptied = true;
                    Emptied?.Invoke();
                }

                return;
            }

            if (!_arrived)
            {
                CollectLivingPlayers();
                if (MayArrive())
                {
                    _arrived = true;
                    Rise();
                }
            }
        }

        /// <summary>
        /// Somebody is near enough, and no other group is still at it. One that had to wait, or that comes back after a lost try, gives
        /// the party a little time to make room, and doesn't rise at anybody's feet.
        /// </summary>
        bool MayArrive()
        {
            // The place of one who only comes for two wakes nobody while one plays alone: it may lie far ahead of the others'.
            int comes = Together ? _places.Length : ForOne;

            // Those who were called and had to wait come as soon as it is their turn, however far away the party is.
            if (!_comesNext && !GuardArrival.ShouldArrive(_livingPlayers, _places, EffectiveArriveRange, comes: comes))
            {
                _heldBack = false;
                _crowdedSince = float.NegativeInfinity;
                return false;
            }

            if (_returned && !PartyFight.Anyone(_joinManager.Players, at => (at - _joinManager.SpawnPosition).sqrMagnitude > OnTheWay * OnTheWay))
            {
                return false;
            }

            if (!GuardWavePlan.MayJoin(OthersFighting(), Together))
            {
                _heldBack = true;
                _crowdedSince = float.NegativeInfinity;
                return false;
            }

            if ((_heldBack || _returned) && GuardArrival.ShouldArrive(_livingPlayers, _places, _returned ? RoomAfterReturn : RoomToRise, comes: comes))
            {
                if (float.IsNegativeInfinity(_crowdedSince))
                {
                    _crowdedSince = Time.time;
                }

                // Whoever goes on standing there must not keep them away for good (N232).
                if (Time.time - _crowdedSince < Patience)
                {
                    return false;
                }
            }

            _heldBack = _comesNext = _returned = false;
            _crowdedSince = float.NegativeInfinity;
            _arrivedAt = Time.time;
            return true;
        }

        /// <summary>Guards of other groups who are up and near one of the living players.</summary>
        int OthersFighting()
        {
            int count = 0;
            foreach (GuardPost post in s_posts)
            {
                if (post == this || !post._arrived)
                {
                    continue;
                }

                // A group that stands about and has seen nobody holds no other up; one that has just risen may yet see them.
                bool justCame = Time.time - post._arrivedAt < TimeToNotice;

                foreach (Enemy guard in post._alive)
                {
                    if (guard != null && !guard.IsDead && (justCame || guard.IsRoused) && IsNearAnyone(guard.transform.position))
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        bool IsNearAnyone(Vector3 at)
        {
            foreach (Vector3 player in _livingPlayers)
            {
                if ((player - at).sqrMagnitude < FightRange * FightRange)
                {
                    return true;
                }
            }

            return false;
        }

        void CollectLivingPlayers()
        {
            _livingPlayers.Clear();
            IReadOnlyList<Player.PlayerController> players = _joinManager.Players;
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i] != null && !players[i].IsDead)
                {
                    _livingPlayers.Add(players[i].transform.position);
                }
            }
        }

        void Dissolve(List<Enemy> guards)
        {
            foreach (Enemy guard in guards)
            {
                if (guard != null)
                {
                    guard.Dissolve(_shards);
                }
            }

            guards.Clear();
        }

        static void Dismiss(List<Enemy> guards)
        {
            foreach (Enemy guard in guards)
            {
                if (guard != null)
                {
                    Destroy(guard.gameObject);
                }
            }

            guards.Clear();
        }

        bool Unseen()
        {
            foreach (Vector3 place in _places)
            {
                if (PartyFight.Anyone(_joinManager.Players, at => (at - place).sqrMagnitude < _unseenFrom * _unseenFrom))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
