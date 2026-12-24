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

        [Tooltip("Max simultaneous active guards in 2P before extra guards wait in staggered reinforcement waves (Issue 5).")]
        [SerializeField, Min(1)] int _maxActiveTogether = GuardWavePlan.DefaultMaxActiveTogether;

        [Tooltip("Caps total 2P extra guards fielded by this post across all waves so fights stay readable (Issue 5).")]
        [SerializeField, Min(1)] int _maxExtrasTogether = GuardWavePlan.DefaultMaxExtrasTogether;

        static readonly Color MemoryColor = new Color(0.62f, 0.4f, 1f);

        readonly List<Enemy> _alive = new List<Enemy>();
        readonly List<Enemy> _extra = new List<Enemy>();
        readonly List<int> _order = new List<int>();
        int _nextIndex;
        int _activeCap;
        bool _called;
        bool _forTwoPosted;
        bool _wiped;

        /// <summary>The guards still standing.</summary>
        public IReadOnlyList<Enemy> Alive => _alive;

        /// <summary>Total guards this post plans to field across its opening wave and staggered reserves.</summary>
        public int PlannedCount => _order.Count;

        /// <summary>Guards waiting in reserve to rise once some of the active group have fallen.</summary>
        public int ReserveCount => Math.Max(0, _order.Count - _nextIndex);

        /// <summary>Every guard has been beaten, for good.</summary>
        public bool Cleared { get; private set; }

        /// <summary>Raised once, when the last guard falls.</summary>
        public event Action Emptied;

        bool Together => _joinManager.Players.Count > 1;

        void Start()
        {
            if (!_onCall)
            {
                SetUp();
            }
        }

        /// <summary>Brings the guards of a post on call, once. They know where the party is.</summary>
        public void Call()
        {
            if (_onCall && !_called && !Cleared)
            {
                _called = true;
                SetUp();
            }
        }

        void SetUp()
        {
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
            SpawnFromOrder(initial, alertOverride: _onCall, forceShards: false);
        }

        void SpawnFromOrder(int count, bool alertOverride, bool forceShards)
        {
            int soloCount = Math.Max(0, _prefabs.Length - _forTwo);
            for (int n = 0; n < count && _nextIndex < _order.Count; n++)
            {
                int i = _order[_nextIndex++];
                Vector3 at = _places[i];
                if (forceShards)
                {
                    at = SafeReinforcementSpot(at);
                }

                Enemy guard = Instantiate(_prefabs[i], at, Quaternion.Euler(0f, _yaws[i], 0f));
                guard.name = _prefabs[i].name;
                guard.Initialize(_joinManager.Players, alert: alertOverride);
                if (_shards != null && (_onCall || forceShards))
                {
                    ShardBurst.Spawn(_shards, at + Vector3.up * 0.9f, Vector3.up, MemoryColor, Color.white, 22, 5f, 0.2f);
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
            // If a player is standing right on the reserve slot, pick the furthest authored slot from the party instead.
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

            return best;
        }

        void Update()
        {
            if (Cleared || _onCall && !_called || GamePause.IsPaused)
            {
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
                _called = false;
                if (!_onCall)
                {
                    SetUp();
                }

                return;
            }

            int reinforce = GuardWavePlan.ReinforcementsToSpawn(_alive.Count, ReserveCount, _activeCap);
            if (reinforce > 0)
            {
                SpawnFromOrder(reinforce, alertOverride: true, forceShards: true);
            }

            if (_alive.Count == 0 && ReserveCount == 0)
            {
                Cleared = true;
                Emptied?.Invoke();
                return;
            }

            if (_forTwo > 0 && _forTwoPosted != Together && Unseen())
            {
                _forTwoPosted = Together;
                Dismiss(_alive);
                _extra.Clear();
                SetUp();
            }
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
