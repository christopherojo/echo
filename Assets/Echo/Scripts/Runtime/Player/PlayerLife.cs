using System;
using System.Collections.Generic;
using Echo.Combat;
using UnityEngine;

namespace Echo.Player
{
    public enum HitResult
    {
        Ignored,
        Hurt,
        Killed,
    }

    /// <summary>Engine-independent player health, hit stun, death and respawn timing.</summary>
    public sealed class PlayerLife
    {
        readonly PlayerVitalsConfig _config;
        float _stunTimer;

        public PlayerLife(PlayerVitalsConfig config)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            Health = new Health(config.MaxHealth);
        }

        public Health Health { get; }
        public bool IsDead => Health.IsDead;
        public bool IsStunned => !IsDead && _stunTimer > 0f;

        /// <summary>Seconds until respawn while dead; 0 otherwise.</summary>
        public float RespawnTimeLeft { get; private set; }

        public HitResult TakeHit(float damage)
        {
            if (IsDead)
            {
                return HitResult.Ignored;
            }

            if (Health.Damage(damage))
            {
                _stunTimer = 0f;
                RespawnTimeLeft = _config.RespawnDelay;
                return HitResult.Killed;
            }

            _stunTimer = _config.HitStunDuration;
            return HitResult.Hurt;
        }

        /// <summary>Advances stun and respawn timers. Returns true on the tick the player should respawn.</summary>
        public bool Tick(float deltaTime)
        {
            if (!IsDead)
            {
                _stunTimer = Mathf.Max(0f, _stunTimer - deltaTime);
                return false;
            }

            RespawnTimeLeft = Mathf.Max(0f, RespawnTimeLeft - deltaTime);
            return RespawnTimeLeft <= 0f;
        }

        public void Respawn()
        {
            Health.Restore();
            _stunTimer = 0f;
            RespawnTimeLeft = 0f;
        }

        /// <summary>
        /// Next to the first living partner if there is one (so co-op keeps going), else the spawn point.
        /// </summary>
        public static Vector3 ChooseRespawnPosition(IReadOnlyList<Vector3> livingPartners, Vector3 spawnPoint, float offset)
        {
            if (livingPartners == null || livingPartners.Count == 0)
            {
                return spawnPoint;
            }

            return livingPartners[0] + Vector3.right * offset;
        }
    }
}
