using System.Collections.Generic;
using Echo.Audio;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>The Bulwark's half of <see cref="Enemy"/>: its attacks, leap, wall detection and the dust they raise.</summary>
    public sealed partial class Enemy
    {
        static readonly Color StunnedTint = new Color(0.25f, 0.25f, 0.3f);

        bool _leaping;
        Vector3 _leapStart;
        Vector3 _leapLanding;
        BossState _lastBossState;
        DustCloud _dust;
        bool _swept;
        readonly BossPrey _turnsOfMany = new BossPrey();
        readonly List<BossTarget> _party = new List<BossTarget>();
        PlayerController _oneOfMany;
        int _pickedAfter = -1;

        void TickBoss(float dt, in EnemySenses senses)
        {
            int players = _players != null ? _players.Count : 0;
            if (senses.HasTarget && _boss.State == BossState.Idle)
            {
                // It has seen somebody: the fight begins, or begins again.
                _boss.Begin(System.Environment.TickCount, players);
                float most = BossNumbers.Health(_config.MaxHealth, 0f, players);
                Health.SetMax(most, most - Health.Max);
            }

            _boss.Standing = _standing;
            dt = BossNumbers.Clock(dt, _boss.CurrentWindup);
            _boss.Tick(dt, _standing > 2 && senses.HasTarget ? OfMany() : senses, Health.Fraction);
            var config = (BossConfig)_config;

            if (_boss.SummonThisTick)
            {
                SummonRequested?.Invoke(this, config.PhaseTwoSummons + BossHerd.OneMore(players));
            }

            if (_boss.State != _lastBossState)
            {
                if (_boss.State == BossState.Sweep)
                {
                    SoundPlayer.PlayCue(lib => lib.SoldierSweep, volume: 0.9f, pitchJitter: 0.02f, cooldown: 0.06f, worldPos: transform.position);
                }
                else if (_boss.State == BossState.Charge)
                {
                    SoundPlayer.PlayCue(lib => lib.EchoRush, volume: 0.9f, pitchJitter: 0.02f, cooldown: 0.06f, worldPos: transform.position);
                }
                else if (_boss.State == BossState.Stunned && _lastBossState == BossState.Charge)
                {
                    SoundPlayer.PlayCue(lib => lib.PlateClose, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.06f, worldPos: transform.position);
                }
            }

            _lastBossState = _boss.State;

            if (_boss.LeapStartedThisTick)
            {
                StartLeap(config);
            }

            Vector2 facing = _boss.Facing;
            transform.rotation = Quaternion.LookRotation(new Vector3(facing.x, 0f, facing.y), Vector3.up);

            if (_leaping)
            {
                if (_boss.State == BossState.SlamLeap)
                {
                    float t = _boss.LeapProgress;
                    transform.position = Vector3.Lerp(_leapStart, _leapLanding, t) + Vector3.up * (config.SlamLeapHeight * 4f * t * (1f - t));
                    _dust?.Gust(_leapLanding, config.SlamRadius, t, dt);
                }
                else
                {
                    // Landed this tick, or its guard broke mid-air.
                    bool landed = _boss.SlamLandedThisTick;
                    FinishLeap();
                    if (landed)
                    {
                        SoundPlayer.PlayCue(lib => lib.PlateClose, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.06f, worldPos: _leapLanding);
                        _dust?.Ring(_leapLanding, config.SlamRadius, 60, 0.95f);
                        CameraShake.Add(0.7f);
                        SlamImpact(config);
                    }
                }
            }
            else
            {
                Vector2 velocity = _boss.Velocity;
                _verticalSpeed = _characterController.isGrounded ? -2f : _verticalSpeed - Gravity * dt;
                _characterController.Move(new Vector3(velocity.x, _verticalSpeed, velocity.y) * dt);
            }

            if (_boss.SweepLiveThisTick)
            {
                HitPlayersInBox(config.SweepHitboxCenter, config.SweepHitboxSize, config.SweepDamage, config.SweepKnockback, parryable: true);
            }

            if (_boss.ChargeLiveThisTick)
            {
                HitPlayersInBox(config.ChargeHitboxCenter, config.ChargeHitboxSize, config.ChargeDamage, config.ChargeKnockback, parryable: false);
            }

            StirDust(config, dt);

            if (_visual != null && !_animated)
            {
                // Placeholder: slumps forward while stunned.
                _visual.localRotation = Quaternion.Euler(_boss.IsStunned ? 25f : 0f, 0f, 0f);
            }
        }

        /// <summary>
        /// With three or four on their feet it doesn't stay with whoever is nearest. After each attack it goes for whoever helps somebody up,
        /// else for whoever it has left alone longest: with its leap and its charge it gets to them anywhere.
        /// </summary>
        EnemySenses OfMany()
        {
            bool between = _boss.State == BossState.Idle || _boss.State == BossState.Chase || _boss.State == BossState.Recover;
            if (_oneOfMany == null || _oneOfMany.IsDead || between && _pickedAfter != _boss.AttackId)
            {
                PartyFight.Collect(_players, _party);
                Vector3 at = transform.position;
                if (!BossPrey.Helps(_party, out int id) && _turnsOfMany.LeftAlone(_party, new Vector2(at.x, at.z), out BossTarget next))
                {
                    id = next.Id;
                }

                _oneOfMany = _players[id];
                _turnsOfMany.Had(id);
                _pickedAfter = _boss.AttackId;
            }

            _target = _oneOfMany;
            Vector3 offset = _target.transform.position - transform.position;
            return new EnemySenses(true, new Vector2(offset.x, offset.z));
        }

        void StartLeap(BossConfig config)
        {
            _leapStart = transform.position;
            Vector2 offset = _boss.SlamOffset;
            _leapLanding = _leapStart + new Vector3(offset.x, 0f, offset.y);
            if (LandingBlocked(_leapLanding))
            {
                _leapLanding = _leapStart;
            }

            _leaping = true;
            _characterController.enabled = false;
        }

        void FinishLeap()
        {
            if (!_leaping)
            {
                return;
            }

            _leaping = false;
            Vector3 position = transform.position;
            position.y = _leapLanding.y;
            if (_boss != null && _boss.SlamLandedThisTick)
            {
                position = _leapLanding;
            }

            transform.position = position;
            _characterController.enabled = true;
        }

        bool LandingBlocked(Vector3 landing)
        {
            float radius = _characterController.radius;
            Vector3 bottom = landing + Vector3.up * (radius + 0.15f);
            Vector3 top = landing + Vector3.up * (_characterController.height - radius);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, _overlaps, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider other = _overlaps[i];
                if (other.GetComponentInParent<PlayerController>() == null && other.GetComponentInParent<Enemy>() == null)
                {
                    return true;
                }
            }

            return false;
        }

        void SlamImpact(BossConfig config)
        {
            NewAttack(_boss.AttackId);
            int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 0.5f, config.SlamRadius, _overlaps,
                Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var player = _overlaps[i].GetComponentInParent<PlayerController>();
                if (player == null || player.IsDead || !_hitThisAttack.Add(player))
                {
                    continue;
                }

                Vector3 away = player.transform.position - transform.position;
                away.y = 0f;
                Vector3 direction = away.sqrMagnitude > 1e-4f ? away.normalized : transform.forward;
                player.ReceiveHit(new IncomingHit(BossNumbers.Dealt(config.SlamDamage), direction, config.SlamKnockback));
            }
        }

        void HitPlayersInBox(Vector3 localCenter, Vector3 size, float damage, float knockback, bool parryable)
        {
            NewAttack(_boss.AttackId);
            Vector3 center = transform.TransformPoint(localCenter);
            int count = Physics.OverlapBoxNonAlloc(center, size * 0.5f, _overlaps, transform.rotation, Physics.AllLayers,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var player = _overlaps[i].GetComponentInParent<PlayerController>();
                if (player == null || player.IsDead || !_hitThisAttack.Add(player))
                {
                    continue;
                }

                _hitStopTimer = Mathf.Max(_hitStopTimer, _config.HitLandedStop);
                player.ReceiveHit(new IncomingHit(BossNumbers.Dealt(damage), transform.forward, knockback, parryable, parryable ? OnParried : (System.Action)null));
            }
        }

        void NewAttack(int attackId)
        {
            if (attackId != _lastAttackId)
            {
                _lastAttackId = attackId;
                _hitThisAttack.Clear();
            }
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (_pip != null)
            {
                PipRunsInto(hit);
                return;
            }

            // A charge that runs into a wall or obstacle (not a player, enemy or the floor) stuns the boss.
            bool minds = _boss != null ? _boss.State == BossState.Charge : WatchesItsStep;
            if (!minds || Mathf.Abs(hit.normal.y) > 0.5f
                || hit.collider.GetComponentInParent<PlayerController>() != null || hit.collider.GetComponentInParent<Enemy>() != null)
            {
                return;
            }

            if (_boss != null)
            {
                _boss.ChargeBlocked();
            }
            else
            {
                RunInto(hit.normal);
            }
        }

        void CreateBossDust()
        {
            if (_boss != null && _debrisMaterial != null)
            {
                _dust = new DustCloud(null, _debrisMaterial, new Color(0.92f, 0.87f, 0.8f), new Color(0.66f, 0.6f, 0.56f));
            }
        }

        /// <summary>Its weight on the ground: feet that scrape before a charge, the trail of the charge, the maul's sweep (D49).</summary>
        void StirDust(BossConfig config, float dt)
        {
            if (_dust == null)
            {
                return;
            }

            Vector3 feet = transform.position;
            Vector3 ahead = transform.forward, right = transform.right;
            if (_boss.State == BossState.ChargeWindup && UnityEngine.Random.value < dt * 24f)
            {
                Vector3 foot = feet + right * UnityEngine.Random.Range(-0.6f, 0.6f);
                _dust.Throw(foot, foot - ahead * UnityEngine.Random.Range(1f, 2.2f) + Vector3.up * 0.2f, 0.6f, 0.6f);
            }
            else if (_boss.State == BossState.Charge)
            {
                float half = config.ChargeHitboxSize.x * 0.5f;
                for (int i = 0; i < 3; i++)
                {
                    Vector3 at = feet + right * UnityEngine.Random.Range(-half, half);
                    _dust.Throw(at, at - ahead * UnityEngine.Random.Range(0.2f, 0.9f) + Vector3.up * UnityEngine.Random.Range(0.1f, 0.4f), 0.75f, 0.8f);
                }
            }
            else if (_boss.State == BossState.Sweep && !_swept)
            {
                float reach = config.SweepHitboxCenter.z + config.SweepHitboxSize.z * 0.5f;
                _dust.Fan(feet, ahead, Mathf.Min(85f, Mathf.Atan2(config.SweepHitboxSize.x * 0.5f, reach) * Mathf.Rad2Deg), reach, 40, 0.75f);
            }

            _swept = _boss.State == BossState.Sweep;
        }

        Color BossFlash()
        {
            if (_boss.IsStunned)
            {
                return new Color(StunnedTint.r, StunnedTint.g, StunnedTint.b, 0.3f);
            }

            if (_boss.IsTelegraphing)
            {
                return Tint(ToonSwingTint, 0.25f * _boss.WindupProgress);
            }

            return new Color(1f, 1f, 1f, 0f);
        }

        Color BossColor()
        {
            if (_boss.IsStunned)
            {
                return Color.Lerp(_baseColor, StunnedTint, 0.5f);
            }

            if (_boss.IsTelegraphing)
            {
                float progress = _boss.WindupProgress;
                return Color.Lerp(_baseColor, TelegraphColor, 0.3f + 0.7f * progress);
            }

            return _baseColor;
        }
    }
}
