using System;
using System.Collections.Generic;
using Echo.Session;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// Spawns the arena's enemies at their points and brings each back a while after it dies, so there is always
    /// something to fight while tuning.
    /// </summary>
    public sealed class EnemySpawner : MonoBehaviour
    {
        [Serializable]
        public sealed class SpawnEntry
        {
            public Enemy Prefab;
            public Transform Point;
        }

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] SpawnEntry[] _entries = Array.Empty<SpawnEntry>();

        readonly List<Enemy> _alive = new List<Enemy>();
        float[] _respawnTimers;

        public IReadOnlyList<Enemy> Alive => _alive;

        void Start()
        {
            _respawnTimers = new float[_entries.Length];
            for (int i = 0; i < _entries.Length; i++)
            {
                _respawnTimers[i] = -1f;
                SpawnEntryAt(i);
            }
        }

        void Update()
        {
            // Enemies removed some other way than dying (e.g. destroyed by a test or tool) are forgotten.
            _alive.RemoveAll(enemy => enemy == null);
            for (int i = 0; i < _respawnTimers.Length; i++)
            {
                if (_respawnTimers[i] < 0f)
                {
                    continue;
                }

                _respawnTimers[i] -= Time.deltaTime;
                if (_respawnTimers[i] <= 0f)
                {
                    _respawnTimers[i] = -1f;
                    SpawnEntryAt(i);
                }
            }
        }

        void SpawnEntryAt(int index)
        {
            SpawnEntry entry = _entries[index];
            if (entry.Prefab == null || entry.Point == null)
            {
                return;
            }

            Enemy enemy = Instantiate(entry.Prefab, entry.Point.position, entry.Point.rotation);
            enemy.name = entry.Prefab.name;
            enemy.Initialize(_joinManager.Players);
            enemy.Died += dead =>
            {
                _alive.Remove(dead);
                _respawnTimers[index] = Mathf.Max(0.001f, dead.Config.RespawnDelay);
            };
            _alive.Add(enemy);
        }
    }
}
