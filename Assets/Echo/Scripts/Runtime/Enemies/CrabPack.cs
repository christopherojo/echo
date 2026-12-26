using System.Collections.Generic;
using Echo.Arena;
using Echo.Bosses;
using Echo.Session;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// Makes the quay crabs of one fight work together while two play (<see cref="CrabPackPlan"/>), with the spitter that comes
    /// with them on whoever they leave alone. For one player the spitter stays away and each crab fights for itself.
    /// </summary>
    [DefaultExecutionOrder(50)] // After the arena, so that a spitter that isn't wanted is never seen.
    public sealed class CrabPack : MonoBehaviour
    {
        [SerializeField] CrabPackConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] WaveArena _arena;

        readonly List<PackCrab> _crabs = new List<PackCrab>();
        readonly List<BossTarget> _players = new List<BossTarget>();
        readonly HashSet<Enemy> _seen = new HashSet<Enemy>();
        CrabPackPlan _plan;

        public CrabPackPlan Plan => _plan;

        /// <summary>Crabs that others have heaved back on their feet, for tests and tuning.</summary>
        public int Raised { get; private set; }

        void Awake() => _plan = new CrabPackPlan(_config);

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            IReadOnlyList<Enemy> alive = _arena.Alive;
            _crabs.Clear();
            _seen.RemoveWhere(enemy => enemy == null);
            for (int i = 0; i < alive.Count; i++)
            {
                Enemy enemy = alive[i];
                if (enemy == null || enemy.IsDead)
                {
                    continue;
                }

                bool isNew = _seen.Add(enemy);
                if (enemy.IsShelled)
                {
                    Vector3 at = enemy.transform.position;
                    _crabs.Add(new PackCrab(enemy.GetInstanceID(), new Vector2(at.x, at.z), enemy.IsTipped, enemy.TippedLeft, enemy.IsFree));
                }
                else if (isNew && !Difficulty.Together(_joinManager.Players.Count))
                {
                    enemy.gameObject.SetActive(false);
                    Destroy(enemy.gameObject);
                }
            }

            PartyFight.Collect(_joinManager.Players, _players);
            foreach (PackOrder order in _plan.Tick(Time.deltaTime, _crabs, _players))
            {
                Crab(order.Crab).Order(_joinManager.Players[order.Player], order.Paired ? _config.PincerSpacing : 0f, order.Place, order.Haste);
            }

            if (_plan.Pincer)
            {
                LookAfterTheOther(alive);
            }

            if (_plan.Calls.HasValue)
            {
                Crab(_plan.Calls.Value).CallOut();
            }

            if (_plan.Raised.HasValue)
            {
                Raised++;
                Crab(_plan.Raised.Value).HeaveUp();
            }
        }

        /// <summary>The spitter aims at whoever the crabs aren't after, so nobody has three on them.</summary>
        void LookAfterTheOther(IReadOnlyList<Enemy> alive)
        {
            foreach (BossTarget player in _players)
            {
                if (!player.Alive || player.Id == _plan.Victim)
                {
                    continue;
                }

                foreach (Enemy enemy in alive)
                {
                    if (enemy != null && !enemy.IsDead && !enemy.IsShelled)
                    {
                        enemy.Order(_joinManager.Players[player.Id]);
                    }
                }

                return;
            }
        }

        Enemy Crab(int id)
        {
            foreach (Enemy enemy in _arena.Alive)
            {
                if (enemy != null && enemy.GetInstanceID() == id)
                {
                    return enemy;
                }
            }

            return null;
        }
    }
}
