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

    /// <summary>Snapshot of a living partner used when choosing a safe place for a returning player.</summary>
    public readonly struct RespawnPartner
    {
        public RespawnPartner(Vector3 position, Vector3 lastSafeGround, bool grounded, bool onMovingPlatform)
        {
            Position = position;
            LastSafeGround = lastSafeGround;
            Grounded = grounded;
            OnMovingPlatform = onMovingPlatform;
        }

        public Vector3 Position { get; }
        public Vector3 LastSafeGround { get; }
        public bool Grounded { get; }
        public bool OnMovingPlatform { get; }
    }

    /// <summary>
    /// Engine-independent player health, hit stun, death and respawn timing. Only a hit that lands while the player is
    /// committed (attacking, or recovering from a parry) staggers; a stagger is followed by a short protection window.
    /// Heavy body blows are the exception: they always throw the player, and being thrown into a wall lasts longer.
    /// </summary>
    public sealed class PlayerLife
    {
        static readonly Vector3[] SearchDirections =
        {
            Vector3.right,
            Vector3.left,
            Vector3.back,
            Vector3.forward,
            new Vector3(1f, 0f, -1f).normalized,
            new Vector3(-1f, 0f, -1f).normalized,
            new Vector3(1f, 0f, 1f).normalized,
            new Vector3(-1f, 0f, 1f).normalized,
        };

        const float TightOffsetShare = 0.55f;

        readonly PlayerVitalsConfig _config;
        float _stunTimer;
        float _protectionTimer;
        bool _thrown;
        bool _held;
        bool _returnNow;
        int _timesHelped;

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

        /// <summary>True when downed in co-op and waiting on a living partner to get them up (D63).</summary>
        public bool WaitingForPartner { get; private set; }

        /// <summary>How often a partner can still get them up, now or the next time they are down. A checkpoint starts it anew.</summary>
        public int HelpsLeft => Math.Max(0, _config.ReviveShares.Length - _timesHelped);

        /// <summary>Down for good: nobody can get them up before the next checkpoint, the end of a boss or a new try.</summary>
        public bool IsOut => IsDead && HelpsLeft == 0;

        /// <summary>What they would have the next time they are helped up (share of max health).</summary>
        public float NextReviveShare => _config.ReviveShares.Length == 0 ? _config.ReturnHealthFraction : _config.ReviveShares[Math.Min(_timesHelped, _config.ReviveShares.Length - 1)];

        /// <summary>A checkpoint, a beaten boss or a new try: they can be helped up as often as at the beginning.</summary>
        public void CountHelpsAnew() => _timesHelped = 0;

        /// <summary>True while a living partner is actively standing beside this fallen player.</summary>
        public bool IsBeingRevived { get; private set; }

        /// <summary>Partner revive progress from 0 to 1.</summary>
        public float ReviveProgress { get; private set; }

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

        /// <summary>
        /// Off the land or into deep water, the same everywhere. With a partner on their feet they go down and wait to be helped
        /// up; otherwise it costs a big share of their health, which may be the last of it.
        /// </summary>
        /// <param name="scale">Times what a fall costs somebody alone.</param>
        public HitResult FallOff(bool partnerStands, float scale)
        {
            return TakeFallDamage(partnerStands ? Health.Current : Health.Max * _config.FallShare * scale);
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
            _held = false;
            _returnNow = false;
            WaitingForPartner = false;
            IsBeingRevived = false;
            ReviveProgress = 0f;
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

            WaitingForPartner = false;
            IsBeingRevived = false;
            ReviveProgress = 0f;
            if (_returnNow)
            {
                return true;
            }

            if (_held)
            {
                return false;
            }

            RespawnTimeLeft = Mathf.Max(0f, RespawnTimeLeft - deltaTime);
            return RespawnTimeLeft <= 0f;
        }

        /// <summary>Everyone is down and the death page decides when they come back: no countdown until <see cref="ReturnNow"/>.</summary>
        public void HoldReturn()
        {
            _held = IsDead && !_returnNow;
        }

        /// <summary>"Try again" was chosen: the next tick brings the player back.</summary>
        public void ReturnNow()
        {
            if (!IsDead)
            {
                return;
            }

            _held = false;
            _returnNow = true;
            RespawnTimeLeft = 0f;
        }

        /// <summary>
        /// Advances partner revive while dead in co-op (D63). Returns true on the tick the fallen player gets back up.
        /// Leaving range or the reviving partner taking a hit resets progress to 0.
        /// </summary>
        public bool TickPartnerRevive(float deltaTime, bool partnerInRange, bool partnerInterrupted)
        {
            if (!IsDead)
            {
                WaitingForPartner = false;
                IsBeingRevived = false;
                ReviveProgress = 0f;
                return false;
            }

            if (IsOut)
            {
                WaitingForPartner = false;
                IsBeingRevived = false;
                ReviveProgress = 0f;
                return false;
            }

            WaitingForPartner = true;
            if (partnerInterrupted || !partnerInRange)
            {
                IsBeingRevived = false;
                ReviveProgress = 0f;
                return false;
            }

            IsBeingRevived = true;
            float duration = Mathf.Max(0.01f, _config.ReviveDuration);
            ReviveProgress = Mathf.Clamp01(ReviveProgress + deltaTime / duration);
            return ReviveProgress >= 1f;
        }

        /// <summary>Switches from waiting-for-partner to the timed checkpoint/auto respawn countdown.</summary>
        public void BeginAutoRespawn()
        {
            if (!IsDead)
            {
                return;
            }

            WaitingForPartner = false;
            IsBeingRevived = false;
            ReviveProgress = 0f;
            if (RespawnTimeLeft <= 0f && !_returnNow)
            {
                RespawnTimeLeft = _config.RespawnDelay;
            }
        }

        /// <summary>Brought back up in place by a partner: with half their health the first time, and with less each time after.</summary>
        public void Revive()
        {
            Health.Set(Health.Max * NextReviveShare);
            _timesHelped++;
            _stunTimer = 0f;
            _protectionTimer = _config.ReviveProtection;
            _thrown = false;
            _held = false;
            _returnNow = false;
            RespawnTimeLeft = 0f;
            WaitingForPartner = false;
            IsBeingRevived = false;
            ReviveProgress = 0f;
        }

        /// <summary>Back without help, with the configured share of max health.</summary>
        public void Respawn() => Respawn(_config.ReturnHealthFraction);

        /// <summary>Back without help, with this share of max health.</summary>
        public void Respawn(float share)
        {
            Health.Set(Health.Max * share);
            _stunTimer = 0f;
            _protectionTimer = _config.ReviveProtection; // somebody may be standing beside the checkpoint
            _thrown = false;
            _held = false;
            _returnNow = false;
            RespawnTimeLeft = 0f;
            WaitingForPartner = false;
            IsBeingRevived = false;
            ReviveProgress = 0f;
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

        /// <summary>
        /// Chooses a safe walkable respawn point: first around a grounded, static-ground living partner (full offset,
        /// then tighter offset, then their spot), then the partner's last safe ground, and finally the checkpoint.
        /// </summary>
        public static Vector3 ChooseRespawnPosition(
            IReadOnlyList<RespawnPartner> livingPartners,
            Vector3 spawnPoint,
            float offset,
            Func<Vector3, Vector3, Vector3?> tryAroundPartner,
            Func<Vector3, Vector3?> tryStanding)
        {
            if (livingPartners == null || livingPartners.Count == 0)
            {
                return spawnPoint;
            }

            if (tryAroundPartner == null)
            {
                throw new ArgumentNullException(nameof(tryAroundPartner));
            }

            if (tryStanding == null)
            {
                throw new ArgumentNullException(nameof(tryStanding));
            }

            for (int p = 0; p < livingPartners.Count; p++)
            {
                RespawnPartner partner = livingPartners[p];
                if (partner.Grounded && !partner.OnMovingPlatform)
                {
                    Vector3? around = TryAround(partner.Position, offset, tryAroundPartner);
                    if (around.HasValue)
                    {
                        return around.Value;
                    }
                }

                Vector3? lastSafe = TryStandingOrNear(partner.LastSafeGround, offset * TightOffsetShare, tryStanding);
                if (lastSafe.HasValue)
                {
                    return lastSafe.Value;
                }
            }

            return spawnPoint;
        }

        static Vector3? TryAround(Vector3 anchor, float offset, Func<Vector3, Vector3, Vector3?> tryAroundPartner)
        {
            if (offset > 0.01f)
            {
                for (int i = 0; i < SearchDirections.Length; i++)
                {
                    Vector3? found = tryAroundPartner(anchor + SearchDirections[i] * offset, anchor);
                    if (found.HasValue)
                    {
                        return found.Value;
                    }
                }

                float tight = offset * TightOffsetShare;
                for (int i = 0; i < SearchDirections.Length; i++)
                {
                    Vector3? found = tryAroundPartner(anchor + SearchDirections[i] * tight, anchor);
                    if (found.HasValue)
                    {
                        return found.Value;
                    }
                }
            }

            return tryAroundPartner(anchor, anchor);
        }

        static Vector3? TryStandingOrNear(Vector3 spot, float tightOffset, Func<Vector3, Vector3?> tryStanding)
        {
            Vector3? direct = tryStanding(spot);
            if (direct.HasValue)
            {
                return direct.Value;
            }

            if (tightOffset > 0.01f)
            {
                for (int i = 0; i < 4; i++)
                {
                    Vector3? near = tryStanding(spot + SearchDirections[i] * tightOffset);
                    if (near.HasValue)
                    {
                        return near.Value;
                    }
                }
            }

            return null;
        }
    }
}
