using System;
using System.Collections.Generic;
using Echo.Combat;
using UnityEngine;

namespace Echo.Player
{
    public enum HitResult
    {
        /// <summary>Dead, or protected after a stagger: nothing happened.</summary>
        Ignored,

        /// <summary>Took damage but kept control.</summary>
        Hurt,

        /// <summary>Took damage and lost control (hit mid-attack).</summary>
        Staggered,

        Killed,
    }

    /// <summary>
    /// Engine-independent player health, hit stun, death and respawn timing. Only a hit that lands while the player is
    /// committed (attacking, or recovering from a parry) staggers; a stagger is followed by a short protection window.
    /// </summary>
    public sealed class PlayerLife
    {
        readonly PlayerVitalsConfig _config;
        float _stunTimer;
        float _protectionTimer;

        public PlayerLife(PlayerVitalsConfig config)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            Health = new Health(config.MaxHealth);
        }

        public Health Health { get; }
        public bool IsDead => Health.IsDead;
        public bool IsStunned => !IsDead && _stunTimer > 0f;

        /// <summary>After a stagger: enemy hits miss until this runs out or the player attacks.</summary>
        public bool IsProtected => !IsDead && _protectionTimer > 0f;

        /// <summary>Seconds until respawn while dead; 0 otherwise.</summary>
        public float RespawnTimeLeft { get; private set; }

        /// <summary>An enemy hit. <paramref name="committed"/>: the player was mid-attack or recovering from a parry.</summary>
        public HitResult TakeHit(float damage, bool committed)
        {
            if (IsDead || IsProtected)
            {
                return HitResult.Ignored;
            }

            if (Damage(damage))
            {
                return HitResult.Killed;
            }

            if (!committed)
            {
                return HitResult.Hurt;
            }

            _stunTimer = _config.HitStunDuration;
            _protectionTimer = _config.StaggerProtection;
            return HitResult.Staggered;
        }

        /// <summary>Falling into a pit: always applies, never staggers.</summary>
        public HitResult TakeFallDamage(float damage)
        {
            if (IsDead)
            {
                return HitResult.Ignored;
            }

            return Damage(damage) ? HitResult.Killed : HitResult.Hurt;
        }

        /// <summary>The player attacked: the post-stagger protection is for escaping, not for trading hits.</summary>
        public void EndProtection()
        {
            _protectionTimer = 0f;
        }

        bool Damage(float damage)
        {
            if (!Health.Damage(damage))
            {
                return false;
            }

            _stunTimer = 0f;
            _protectionTimer = 0f;
            RespawnTimeLeft = _config.RespawnDelay;
            return true;
        }

        /// <summary>Advances stun and respawn timers. Returns true on the tick the player should respawn.</summary>
        public bool Tick(float deltaTime)
        {
            if (!IsDead)
            {
                _stunTimer = Mathf.Max(0f, _stunTimer - deltaTime);
                _protectionTimer = Mathf.Max(0f, _protectionTimer - deltaTime);
                return false;
            }

            RespawnTimeLeft = Mathf.Max(0f, RespawnTimeLeft - deltaTime);
            return RespawnTimeLeft <= 0f;
        }

        public void Respawn()
        {
            Health.Restore();
            _stunTimer = 0f;
            _protectionTimer = 0f;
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
