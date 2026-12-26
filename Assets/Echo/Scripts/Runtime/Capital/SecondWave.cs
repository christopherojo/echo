using System;
using System.Collections.Generic;
using Echo.Enemies;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>Calls the second group at a place of the capital (<see cref="SecondWaveRule"/>): foes of other regions than the first, up the way and not behind anybody.</summary>
    public sealed class SecondWave : MonoBehaviour, IStageWork
    {
        /// <summary>From here one sees them rise (m), and so much room they need for it, or their post would push them aside (m).</summary>
        const float Seen = 16f, Room = GuardArrival.MinAmbushClearance + 0.3f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] GuardPost _after;

        [Tooltip("Whoever else stands about there counts as well, once they have risen or been called.")]
        [SerializeField] GuardPost[] _beside = Array.Empty<GuardPost>();

        [Tooltip("On call, and only for two players.")]
        [SerializeField] GuardPost[] _second = Array.Empty<GuardPost>();

        [Tooltip("Where the feet of the second group will be: as many as there are of them.")]
        [SerializeField] Vector3[] _places = Array.Empty<Vector3>();

        SecondWaveRule _rule;
        int _teleports;

        void Awake()
        {
            _rule = new SecondWaveRule(_places.Length);
        }

        /// <summary>They have come, or there is nobody any more after whom they would.</summary>
        public int Done => _rule.Sent || _after.Cleared ? 1 : 0;

        public void SetDone(int done) => _rule.Finish();

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            bool arrived = _after.isActiveAndEnabled && _after.Arrived;
            int others = 0;
            foreach (GuardPost post in _beside)
            {
                others += post.Arrived || post.IsCalled ? Standing(post) : 0;
            }

            if (_rule.Tick(Time.deltaTime, arrived, Standing(_after) + _after.ReserveCount, others, Difficulty.Together(_joinManager.Players.Count), Unhurt(), Open()))
            {
                foreach (GuardPost post in _second)
                {
                    post.CallAgain();
                }
            }
        }

        static int Standing(GuardPost post)
        {
            int count = 0;
            IReadOnlyList<Enemy> guards = post.Alive;
            for (int i = 0; i < guards.Count; i++)
            {
                count += guards[i] != null && !guards[i].IsDead ? 1 : 0;
            }

            return count;
        }

        bool Unhurt()
        {
            bool up = true;
            int teleports = 0;
            foreach (PlayerController player in _joinManager.Players)
            {
                up &= !player.IsDead;
                teleports += player.TeleportCount;
            }

            up &= teleports == _teleports;
            _teleports = teleports;
            return up;
        }

        bool Open()
        {
            bool near = false;
            foreach (PlayerController player in _joinManager.Players)
            {
                foreach (Vector3 place in _places)
                {
                    Vector3 off = player.transform.position - place;
                    off.y = 0f;
                    if (off.sqrMagnitude < Room * Room)
                    {
                        return false;
                    }

                    near |= off.sqrMagnitude < Seen * Seen;
                }
            }

            return near;
        }
    }
}
