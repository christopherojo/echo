using System;
using System.Collections.Generic;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Valley
{
    /// <summary>
    /// The deep under the bridge, and the valley's waters: whoever ends up there is put back, hurt, on the last firm ground they
    /// stood on. Enemies are gone.
    /// </summary>
    public sealed class ValleyDeep : MonoBehaviour
    {
        // Enemies are looked at this often (s).
        const float EnemyCheck = 0.3f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] ValleyConfig _config;

        [Tooltip("Lower than this is water, wherever it is (height).")]
        [SerializeField] float _water = -6.2f;

        [Tooltip("Ground nobody comes back from by themself: two opposite corners of each place.")]
        [SerializeField] Vector3[] _from = Array.Empty<Vector3>();
        [SerializeField] Vector3[] _to = Array.Empty<Vector3>();

        readonly Dictionary<PlayerController, Vector3> _firm = new Dictionary<PlayerController, Vector3>();
        float _sinceCheck;

        /// <summary>How many it has taken.</summary>
        public int Falls { get; private set; }

        public bool IsDeep(Vector3 at)
        {
            if (at.y < _water)
            {
                return true;
            }

            for (int i = 0; i < _from.Length; i++)
            {
                Vector3 a = _from[i], b = _to[i];
                if (at.x > a.x && at.x < b.x && at.z > a.z && at.z < b.z && at.y > a.y && at.y < b.y)
                {
                    return true;
                }
            }

            return false;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float damage = _config.DeepDamage * (_joinManager.Players.Count < 2 ? _config.AloneDamage : 1f);
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player.IsDead)
                {
                    continue;
                }

                Vector3 at = player.transform.position;
                if (IsDeep(at))
                {
                    Falls++;
                    player.CarryTo(_firm.TryGetValue(player, out Vector3 last) ? last : transform.position, damage);
                }
                else if (player.IsGrounded && DeepWater.IsFirm(at, _config.FirmReach))
                {
                    _firm[player] = at;
                }
            }

            _sinceCheck += Time.deltaTime;
            if (_sinceCheck >= EnemyCheck)
            {
                _sinceCheck = 0f;
                foreach (Enemy enemy in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
                {
                    if (!enemy.IsDead && IsDeep(enemy.transform.position))
                    {
                        enemy.Drown();
                    }
                }
            }
        }
    }
}
