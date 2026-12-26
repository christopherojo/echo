using System.Collections.Generic;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Deep water round a field: whoever goes in has fallen off the land (<see cref="PlayerController.FallOff(Vector3)"/>); the
    /// place they come back to is the last firm ground they stood on. Enemies drown.
    /// </summary>
    public sealed class DeepWater : MonoBehaviour
    {
        // Enemies are looked at this often (s).
        const float EnemyCheck = 0.3f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] SaltPansConfig _config;

        [Tooltip("Baskets are no firm ground (optional).")]
        [SerializeField] Ropeway _ropeway;

        [Tooltip("The low ground's height.")]
        [SerializeField] float _floor;

        readonly Dictionary<PlayerController, Vector3> _firm = new Dictionary<PlayerController, Vector3>();
        float _sinceCheck;

        /// <summary>How many it has taken.</summary>
        public int Falls { get; private set; }

        bool IsUnder(Vector3 at) => at.y < _floor - _config.DeepDepth;

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                if (player.IsDead)
                {
                    continue;
                }

                Vector3 at = player.transform.position;
                if (IsUnder(at))
                {
                    Falls++;
                    player.FallOff(_firm.TryGetValue(player, out Vector3 last) ? last : transform.position);
                }
                else if (player.IsGrounded && (_ropeway == null || !_ropeway.Rides(player)) && IsFirm(at, _config.FirmReach))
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
                    if (!enemy.IsDead && IsUnder(enemy.transform.position))
                    {
                        enemy.Drown();
                    }
                }
            }
        }

        /// <summary>There is ground on all sides of it, and none of it moves.</summary>
        public static bool IsFirm(Vector3 at, float reach)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 aside = Quaternion.Euler(0f, i * 90f + 45f, 0f) * Vector3.forward * reach;
                if (!Physics.Raycast(at + aside + Vector3.up * 0.6f, Vector3.down, out RaycastHit hit, 1.1f, Physics.AllLayers, QueryTriggerInteraction.Ignore) || hit.rigidbody != null)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
