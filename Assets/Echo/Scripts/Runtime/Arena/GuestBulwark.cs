using System.Collections.Generic;
using Echo.Enemies;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.Arena
{
    /// <summary>The Bulwark is an <see cref="Enemy"/> and needs somebody who looks after its bar and the Lungers it calls: in the old arena <see cref="WaveArena"/>, here this.</summary>
    public sealed class GuestBulwark : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Enemy _bulwark;

        [Tooltip("Whom it calls when half its strength is gone.")]
        [SerializeField] Enemy _helper;

        [Tooltip("How far beside it they come (m).")]
        [Min(0f)] [SerializeField] float _beside = 3f;
        [SerializeField] BossBar _bar;
        [SerializeField] Material _shards;

        readonly List<Enemy> _helpers = new List<Enemy>();
        bool _isFighting;

        public Transform Body => _bulwark.transform;
        public IReadOnlyList<Enemy> Helpers => _helpers;

        /// <summary>It bursts as it dies, and nothing of it is left.</summary>
        public bool IsBeaten => _bulwark == null || _bulwark.IsDead;

        /// <summary>Forms out of a puff of light, and goes for them as soon as it has.</summary>
        public void Arrive()
        {
            _bulwark.SummonRequested += Summon;
            _bulwark.GivesMemory = false;
            _bulwark.Initialize(_joinManager.Players, alert: true, pendingArrival: true);
            _bulwark.BeginArrival(_shards);
        }

        public void Begin()
        {
            _isFighting = true;
            _bar.SetMarks(new[] { ((BossConfig)_bulwark.Config).PhaseTwoHealthFraction });
            _bar.Show(_bulwark.Health.Fraction);
        }

        public void SendAway()
        {
            foreach (Enemy one in _helpers)
            {
                if (one != null)
                {
                    one.Dissolve(_shards);
                }
            }

            _helpers.Clear();
        }

        void Summon(Enemy boss, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 at = boss.transform.position + boss.transform.right * (i % 2 == 0 ? _beside : -_beside);
                Enemy one = Instantiate(_helper, at, boss.transform.rotation);
                one.name = _helper.name;
                one.GivesMemory = false;
                one.Initialize(_joinManager.Players, alert: true, pendingArrival: true);
                one.BeginArrival(_shards);
                _helpers.Add(one);
            }
        }

        void Update()
        {
            if (!_isFighting)
            {
                return;
            }

            _bar.Show(_bulwark != null ? _bulwark.Health.Fraction : 0f);
            if (IsBeaten)
            {
                _isFighting = false;
                SendAway();
            }
        }
    }
}
