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
    /// waves so players have room to move (Issue 5 / D62), dissolve when a boss fight starts (Issue 4), and reset
    /// after a wipe unless already cleared.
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

        static readonly List<GuardPost> s_posts = new List<GuardPost>();

        readonly List<Enemy> _alive = new List<Enemy>();
        readonly List<Enemy> _extra = new List<Enemy>();
        readonly List<Vector3> _livingPlayers = new List<Vector3>(4);
        readonly List<int> _order = new List<int>();
        int _nextIndex;
        int _activeCap;
        bool _called;
        bool _arrived;
        bool _heldBack;
        bool _comesNext;
        float _arrivedAt = float.NegativeInfinity;
        bool _dismissedForBoss;
        bool _forTwoPosted;
        bool _wiped;
        bool _clearedAtCheckpoint;
        bool _emptied;

        /// <summary>The guards still standing.</summary>
        public IReadOnlyList<Enemy> Alive => _alive;

        /// <summary>True once this group has visibly arrived.</summary>
        public bool Arrived => _arrived;

        /// <summary>Total guards this post plans to field across its opening wave and staggered reserves.</summary>
        public int PlannedCount => _order.Count;

        /// <summary>Guards waiting in reserve to rise once some of the active group have fallen.</summary>
        public int ReserveCount => Math.Max(0, _order.Count - _nextIndex);

        /// <summary>Every guard has been beaten, for good.</summary>
        public bool Cleared { get; private set; }

        /// <summary>Raised once, when the last guard falls.</summary>
        public event Action Emptied;

        bool Together => _joinManager.Players.Count > 1;
        float EffectiveArriveRange => Mathf.Min(_arriveRange, GuardArrival.DefaultArriveRange);

        Vector3 _floorRest;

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

        /// <summary>The party tries again: beaten since the last checkpoint is not beaten. Those a story calls come only once.</summary>
        void GoBack()
        {
            if (Cleared && !_clearedAtCheckpoint && !_onCall)
            {
                Cleared = false;
                _wiped = true;
            }
        }

        void Start()
        {
            if (!_onCall && !Cleared)
            {
                _arrived = false;
                SetUp(pendingArrival: true);
            }
        }

        /// <summary>1: every guard is beaten. 2: they have been called, and somebody still has to beat them.</summary>
        public int Done => Cleared ? 1 : _onCall && _called ? 2 : 0;

        /// <summary>Nobody stands here any more, and nobody is called; or those who were called wait until the party comes.</summary>
        public void SetDone(int done)
        {
            if (done == 2)
            {
                if (isActiveAndEnabled && _onCall)
                {
                    _called = true;
                    _arrived = false;
                    SetUp(pendingArrival: true);
                }

                return;
            }

            Dismiss(_alive);
            _extra.Clear();
            _nextIndex = _order.Count;
            _called = _arrived = true;
            Cleared = _emptied = _clearedAtCheckpoint = true;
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
                _arrived = GuardWavePlan.MayJoin(OthersFighting(), Together);
                _heldBack = _comesNext = !_arrived;
                SetUp(pendingArrival: !_arrived);
            }
        }

        /// <summary>A group on call that has been beaten comes once more; one that is still there stays as it is.</summary>
        public void CallAgain()
        {
            if (_onCall && Cleared)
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
            _extra.Clear();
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
            _forTwoPosted = Together;

            int soloCount = Math.Max(0, _prefabs.Length - _forTwo);
            string[] kinds = new string[_prefabs.Length];
            for (int i = 0; i < _prefabs.Length; i++)
            {
                kinds[i] = _prefabs[i] != null ? _prefabs[i].name : "";
            }

            int[] plan = GuardWavePlan.OrderForMix(kinds, soloCount, _forTwo, _forTwoPosted, _maxActiveTogether, _maxExtrasTogether);
            _order.AddRange(plan);
            _activeCap = GuardWavePlan.ActiveCap(soloCount, _order.Count, _forTwoPosted, _maxActiveTogether);

            int initial = Math.Min(_activeCap, _order.Count);
            SpawnFromOrder(initial, alertOverride: _onCall, pendingArrival: pendingArrival, isReinforcement: false);
        }

        void SpawnFromOrder(int count, bool alertOverride, bool pendingArrival, bool isReinforcement)
        {
            CollectLivingPlayers();
            int soloCount = Math.Max(0, _prefabs.Length - _forTwo);
            for (int n = 0; n < count && _nextIndex < _order.Count; n++)
            {
                int i = _order[_nextIndex++];
                Vector3 at = _places[i] + (_floor != null ? _floor.position - _floorRest : Vector3.zero);
                if (isReinforcement)
                {
                    at = SafeReinforcementSpot(at);
                }
                else if (_onCall)
                {
                    at = GuardArrival.PickSafeSpot(at, transform.position, _livingPlayers, GuardArrival.MinAmbushClearance);
                }

                Enemy guard = Instantiate(_prefabs[i], at, Quaternion.Euler(0f, _yaws[i], 0f));
                guard.name = _prefabs[i].name;
                guard.Initialize(_joinManager.Players, alert: alertOverride, pendingArrival: pendingArrival);
                if (!pendingArrival)
                {
                    guard.BeginArrival(_shards);
                }

                _alive.Add(guard);
                if (i >= soloCount)
                {
                    _extra.Add(guard);
                }
            }
        }

        Vector3 SafeReinforcementSpot(Vector3 preferred)
        {
            const float minClearSq = 3.2f * 3.2f;
            if (!PartyFight.Anyone(_joinManager.Players, at => (at - preferred).sqrMagnitude < minClearSq))
            {
                return preferred;
            }

            Vector3 best = preferred;
            float bestMinDistSq = -1f;
            for (int i = 0; i < _places.Length; i++)
            {
                Vector3 candidate = _places[i];
                float nearestSq = float.MaxValue;
                foreach (var player in _joinManager.Players)
                {
                    if (player != null && !player.IsDead)
                    {
                        float d = (player.transform.position - candidate).sqrMagnitude;
                        if (d < nearestSq)
                        {
                            nearestSq = d;
                        }
                    }
                }

                if (nearestSq > bestMinDistSq)
                {
                    bestMinDistSq = nearestSq;
                    best = candidate;
                }
            }

            return GuardArrival.PickSafeSpot(best, transform.position, _livingPlayers, GuardArrival.MinAmbushClearance);
        }

        void Update()
        {
            if (Cleared || _onCall && !_called || GamePause.IsPaused)
            {
                return;
            }

            if (_dismissedForBoss)
            {
                if (PartyFight.EveryoneDown(_joinManager.Players))
                {
                    _wiped = true;
                }
                else if (_wiped)
                {
                    _wiped = false;
                    _dismissedForBoss = false;
                    _called = false;
                    _arrived = false;
                    if (!_onCall)
                    {
                        SetUp(pendingArrival: true);
                    }
                }

                return;
            }

            _alive.RemoveAll(guard => guard == null || guard.IsDead);

            if (PartyFight.EveryoneDown(_joinManager.Players))
            {
                _wiped = true;
                return;
            }

            if (_wiped)
            {
                _wiped = false;
                Dismiss(_alive);
                _extra.Clear();
                _called = _comesNext = false;
                _arrived = false;
                if (!_onCall)
                {
                    SetUp(pendingArrival: true);
                }

                return;
            }

            if (_arrived)
            {
                int reinforce = GuardWavePlan.ReinforcementsToSpawn(_alive.Count, ReserveCount, _activeCap);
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

            if (_forTwo > 0 && _forTwoPosted != Together && (!_arrived || Unseen()))
            {
                _forTwoPosted = Together;
                bool keepPending = !_arrived;
                Dismiss(_alive);
                _extra.Clear();
                SetUp(pendingArrival: keepPending);
            }

            if (!_arrived)
            {
                CollectLivingPlayers();
                if (MayArrive())
                {
                    _arrived = true;
                    for (int i = 0; i < _alive.Count; i++)
                    {
                        _alive[i].BeginArrival(_shards);
                    }
                }
            }
        }

        /// <summary>Somebody is near enough, and no other group is still at it. One that had to wait doesn't rise at anybody's feet.</summary>
        bool MayArrive()
        {
            // Those who were called and had to wait come as soon as it is their turn, however far away the party is.
            if (!_comesNext && !GuardArrival.ShouldArrive(_livingPlayers, _places, EffectiveArriveRange))
            {
                _heldBack = false;
                return false;
            }

            if (!GuardWavePlan.MayJoin(OthersFighting(), Together))
            {
                _heldBack = true;
                return false;
            }

            if (_heldBack && GuardArrival.ShouldArrive(_livingPlayers, _places, RoomToRise))
            {
                return false;
            }

            _heldBack = _comesNext = false;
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
