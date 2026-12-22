using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>The Bulwark's half of <see cref="Enemy"/>: its attacks, leap, wall detection and markers.</summary>
    public sealed partial class Enemy
    {
        static readonly Color StunnedTint = new Color(0.25f, 0.25f, 0.3f);
        const float MarkerHeight = 0.03f;

        bool _leaping;
        Vector3 _leapStart;
        Vector3 _leapLanding;
        BossState _lastBossState;

        void TickBoss(float dt, in EnemySenses senses)
        {
            _boss.Tick(dt, senses, Health.Fraction);
            var config = (BossConfig)_config;

            if (_boss.SummonThisTick)
            {
                SummonRequested?.Invoke(this, config.PhaseTwoSummons);
                FloatingText.Spawn(transform.position + Vector3.up * (_characterController.height + 1f), "ENRAGED", new Color(1f, 0.4f, 0.2f));
            }

            if (_boss.State == BossState.Stunned && _lastBossState == BossState.Charge)
            {
                FloatingText.Spawn(transform.position + Vector3.up * (_characterController.height + 1f), "STUNNED", new Color(1f, 0.85f, 0.3f));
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
                    if (_slamMarker != null)
                    {
                        // The marker is a child, so pin it to the landing spot as the body moves.
                        _slamMarker.transform.SetPositionAndRotation(_leapLanding + Vector3.up * MarkerHeight, Quaternion.identity);
                    }
                }
                else
                {
                    // Landed this tick, or its guard broke mid-air.
                    bool landed = _boss.SlamLandedThisTick;
                    FinishLeap();
                    if (landed)
                    {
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

            if (_chargeMarker != null)
            {
                _chargeMarker.SetActive(_boss.State == BossState.ChargeWindup);
            }

            if (_visual != null && !_animated)
            {
                // Placeholder: slumps forward while stunned.
                _visual.localRotation = Quaternion.Euler(_boss.IsStunned ? 25f : 0f, 0f, 0f);
            }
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
            if (_slamMarker != null)
            {
                _slamMarker.SetActive(true);
                _slamMarker.transform.SetPositionAndRotation(_leapLanding + Vector3.up * MarkerHeight, Quaternion.identity);
                _slamMarker.transform.localScale = new Vector3(config.SlamRadius * 2f, 0.02f, config.SlamRadius * 2f);
            }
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
            if (_slamMarker != null)
            {
                _slamMarker.SetActive(false);
            }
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
                player.ReceiveHit(new IncomingHit(config.SlamDamage, direction, config.SlamKnockback));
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
                player.ReceiveHit(new IncomingHit(damage, transform.forward, knockback, parryable, parryable ? OnParried : (System.Action)null));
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
            // A charge that runs into a wall or obstacle (not a player, enemy or the floor) stuns the boss.
            if (_boss == null || _boss.State != BossState.Charge || Mathf.Abs(hit.normal.y) > 0.5f)
            {
                return;
            }

            if (hit.collider.GetComponentInParent<PlayerController>() == null && hit.collider.GetComponentInParent<Enemy>() == null)
            {
                _boss.ChargeBlocked();
            }
        }

        void HideBossMarkers()
        {
            if (_slamMarker != null)
            {
                _slamMarker.SetActive(false);
            }

            if (_chargeMarker != null)
            {
                _chargeMarker.SetActive(false);
            }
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
