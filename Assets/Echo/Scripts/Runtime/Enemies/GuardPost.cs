using System;
using System.Collections.Generic;
using Echo.Bosses;
using Echo.Combat;
using Echo.Session;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// Enemies that stand somewhere from the start and only fight whoever comes near, instead of appearing in waves. Some of them
    /// may be there only while two or more play. After a wipe they are all back in their places, unless the party had already
    /// beaten every one of them. A post on call is empty until something calls it, and then goes for the party.
    /// </summary>
    public sealed class GuardPost : MonoBehaviour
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

        [Tooltip("With this, those who are called rise out of a burst of violet shards, in plain sight. Without, they are placed where nobody looks.")]
        [SerializeField] Material _shards;

        [Tooltip("Distance at which a waiting group arrives visibly from shards ahead of the party (m).")]
        [SerializeField, Min(1f)] float _arriveRange = GuardArrival.DefaultArriveRange;

        readonly List<Enemy> _alive = new List<Enemy>();
        readonly List<Enemy> _extra = new List<Enemy>();
        readonly List<Vector3> _livingPlayers = new List<Vector3>(4);
        bool _called;
        bool _arrived;
        bool _dismissedForBoss;
        bool _forTwoPosted;
        bool _wiped;

        /// <summary>The guards still standing.</summary>
        public IReadOnlyList<Enemy> Alive => _alive;

        /// <summary>True once this group has visibly arrived.</summary>
        public bool Arrived => _arrived;

        /// <summary>Every guard has been beaten, for good.</summary>
        public bool Cleared { get; private set; }

        /// <summary>Raised once, when the last guard falls.</summary>
        public event Action Emptied;

        bool Together => _joinManager.Players.Count > 1;

        void OnEnable()
        {
            BossGround.FightStarted += OnBossFightStarted;
        }

        void OnDisable()
        {
            BossGround.FightStarted -= OnBossFightStarted;
        }

        void Start()
        {
            if (!_onCall)
            {
                _arrived = false;
                SetUp(pendingArrival: true);
            }
        }

        /// <summary>Brings the guards of a post on call, once. They know where the party is.</summary>
        public void Call()
        {
            if (_onCall && !_called && !Cleared && !_dismissedForBoss)
            {
                _called = true;
                _arrived = true;
                SetUp(pendingArrival: false);
            }
        }

        void OnBossFightStarted()
        {
            if (Cleared || _dismissedForBoss || _alive.Count == 0)
            {
                return;
            }

            _dismissedForBoss = true;
            Dissolve(_alive);
            _extra.Clear();
        }

        void SetUp(bool pendingArrival)
        {
            if (pendingArrival)
            {
                CollectLivingPlayers();
                if (GuardArrival.ShouldArrive(_livingPlayers, _places, _arriveRange))
                {
                    _arrived = true;
                    pendingArrival = false;
                }
            }

            Post(0, _prefabs.Length - _forTwo, pendingArrival);
            _forTwoPosted = Together;
            if (_forTwoPosted)
            {
                Post(_prefabs.Length - _forTwo, _prefabs.Length, pendingArrival);
            }
        }

        void Post(int from, int to, bool pendingArrival)
        {
            CollectLivingPlayers();
            for (int i = from; i < to; i++)
            {
                Vector3 spot = _onCall
                    ? GuardArrival.PickSafeSpot(_places[i], transform.position, _livingPlayers, GuardArrival.MinAmbushClearance)
                    : _places[i];
                Enemy guard = Instantiate(_prefabs[i], spot, Quaternion.Euler(0f, _yaws[i], 0f));
                guard.name = _prefabs[i].name;
                guard.Initialize(_joinManager.Players, alert: _onCall, pendingArrival: pendingArrival);
                if (!pendingArrival)
                {
                    guard.BeginArrival(_shards);
                }

                _alive.Add(guard);
                if (i >= _prefabs.Length - _forTwo)
                {
                    _extra.Add(guard);
                }
            }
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
            if (_alive.Count == 0)
            {
                Cleared = true;
                Emptied?.Invoke();
                return;
            }

            if (PartyFight.EveryoneDown(_joinManager.Players))
            {
                _wiped = true;
            }
            else if (_wiped)
            {
                _wiped = false;
                Dismiss(_alive);
                _extra.Clear();
                _called = false;
                _arrived = false;
                if (!_onCall)
                {
                    SetUp(pendingArrival: true);
                }
            }
            else
            {
                if (_forTwo > 0 && _forTwoPosted != Together && (!_arrived || Unseen()))
                {
                    _forTwoPosted = Together;
                    if (_forTwoPosted)
                    {
                        Post(_prefabs.Length - _forTwo, _prefabs.Length, pendingArrival: !_arrived);
                    }
                    else
                    {
                        _alive.RemoveAll(_extra.Contains);
                        Dismiss(_extra);
                    }
                }

                if (!_arrived)
                {
                    CollectLivingPlayers();
                    if (GuardArrival.ShouldArrive(_livingPlayers, _places, _arriveRange))
                    {
                        _arrived = true;
                        for (int i = 0; i < _alive.Count; i++)
                        {
                            _alive[i].BeginArrival(_shards);
                        }
                    }
                }
            }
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
