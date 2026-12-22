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

        /// <summary>Took damage and was knocked off their feet by a heavy blow.</summary>
        Thrown,

        Killed,
    }

    /// <summary>
    /// Engine-independent player health, hit stun, death and respawn timing. Only a hit that lands while the player is
    /// committed (attacking, or recovering from a parry) staggers; a stagger is followed by a short protection window.
    /// Heavy body blows are the exception: they always throw the player, and being thrown into a wall lasts longer.
    /// </summary>
    public sealed class PlayerLife
    {
        readonly PlayerVitalsConfig _config;
        float _stunTimer;
        float _protectionTimer;
        bool _thrown;

        public PlayerLife(PlayerVitalsConfig config)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            Health = new Health(config.MaxHealth);
        }

        public Health Health { get; }
        public bool IsDead => Health.IsDead;
        public bool IsStunned => !IsDead && _stunTimer > 0f;

        /// <summary>Off their feet after a heavy blow, until the stun ends.</summary>
        public bool IsThrown => IsStunned && _thrown;

        /// <summary>Seconds of stun left.</summary>
        public float StunLeft => IsStunned ? _stunTimer : 0f;

        /// <summary>After a stagger: enemy hits miss until this runs out or the player attacks.</summary>
        public bool IsProtected => !IsDead && _protectionTimer > 0f;

        /// <summary>Seconds until respawn while dead; 0 otherwise.</summary>
        public float RespawnTimeLeft { get; private set; }

        /// <summary>
        /// An enemy hit. <paramref name="committed"/>: the player was mid-attack or recovering from a parry.
        /// <paramref name="throws"/>: a heavy blow that takes them off their feet either way.
        /// </summary>
        public HitResult TakeHit(float damage, bool committed, bool throws = false)
        {
            if (IsDead || IsProtected)
            {
                return HitResult.Ignored;
            }

            if (Damage(damage))
            {
                return HitResult.Killed;
            }

            if (throws)
            {
                _thrown = true;
                _stunTimer = _config.ThrownStunDuration;
                _protectionTimer = _config.ThrownStunDuration + _config.ThrownProtection;
                return HitResult.Thrown;
            }

            if (!committed)
            {
                return HitResult.Hurt;
            }

            _thrown = false;
            _stunTimer = _config.HitStunDuration;
            _protectionTimer = _config.StaggerProtection;
            return HitResult.Staggered;
        }

        /// <summary>Thrown into a wall: the stun starts over. Once per throw. Returns false if they weren't flying.</summary>
        public bool SlamIntoWall()
        {
            if (!IsThrown)
            {
                return false;
            }

            _stunTimer = _config.WallSlamStunDuration;
            _protectionTimer = _config.WallSlamStunDuration + _config.ThrownProtection;
            return true;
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
