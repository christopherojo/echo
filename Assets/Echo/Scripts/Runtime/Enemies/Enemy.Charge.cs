using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// Charging and guarding: a Ramkin's run and what ends it (a player, a wall, a drop), the snow it throws up, and the blows
    /// that stop on its horns, on a Wayguard's lance or on a Rimebell's closed bell.
    /// </summary>
    public sealed partial class Enemy
    {
        static readonly Color SparkColor = new Color(1f, 0.82f, 0.42f);
        static readonly Color HintColor = new Color(1f, 0.85f, 0.3f);

        // It looks this far ahead of its own radius, in time (s), from this height, and calls anything deeper than this a drop (m).
        const float LookAhead = 0.07f;
        const float EyeHeight = 1f;
        const float DeepestStep = 1.5f;

        /// <summary>After turning round it keeps going the new way at least this long (s).</summary>
        const float TurnBackTime = 0.8f;

        DustCloud _snow;
        float _snowDue;
        float _lastTurnBack = float.NegativeInfinity;

        bool WatchesItsStep => _melee != null && ((MeleeEnemyConfig)_config).WatchesItsStep;

        /// <summary>Whether a blow does nothing to it now: on a charging ram's horns, a raised lance or a closed bell.</summary>
        bool TurnsAway(in HitInfo hit, in HitMatchupResult matchup)
        {
            bool plunging = hit.Kind == AttackKind.AerialHeavy;
            // D48: Plunging Smash never bypasses any neutral anti-plunge guard.
            if (!plunging && matchup.PiercesFrontGuard)
            {
                return false;
            }

            if (_melee != null)
            {
                return _melee.Stops(new Vector2(hit.Direction.x, hit.Direction.z), plunging);
            }

            return plunging && _config is RangedEnemyConfig { ClosedTurnsSmashes: true }
                && (_ranged.State == RangedState.Idle || _ranged.State == RangedState.Reposition);
        }

        /// <summary>A blow that was turned away: sparks, and a word on what would work instead.</summary>
        void Deflect(in HitInfo hit)
        {
            bool charging = _melee != null && _melee.IsCharging;
            if (!charging)
            {
                _melee?.Catch();
                HookTheSmasher(hit);
                _reactionTake++;
                _hitStopTimer = hit.HitStop;
            }

            string answer = charging ? "from the side!" : _melee != null ? "from the ground!" : "when it opens!";
            Vector3 guard = transform.position + Vector3.up * (_characterController.height * (charging ? 0.7f : 1.05f)) + transform.forward * 0.5f;
            SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.85f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: guard);
            ShardBurst.Spawn(_debrisMaterial, guard, charging ? transform.forward : Vector3.up, SparkColor, Color.white, 12, 6f, 0.12f);
            FloatingText.Spawn(transform.position + Vector3.up * (_characterController.height + 0.9f), answer, HintColor);
            CameraShake.Add(0.2f);
        }

        /// <summary>The horns reach a player: they are thrown and the run ends there. Someone who rolls through it lets it run on.</summary>
        void Ram(PlayerController player, in MeleeAttack attack)
        {
            float before = player.Life.Health.Current;
            player.ReceiveHit(new IncomingHit(attack.Damage, transform.forward, attack.PlayerKnockbackSpeed, throws: true));
            if (player.Life.Health.Current < before)
            {
                _hitStopTimer = Mathf.Max(_hitStopTimer, _config.HitLandedStop);
                _melee.StopShort();
            }
        }

        /// <summary>Stops it short of a drop: a charge brakes, and one that was circling goes the other way.</summary>
        Vector2 MindTheStep(Vector2 velocity)
        {
            if (!WatchesItsStep || !IsAtADrop(velocity))
            {
                return velocity;
            }

            _melee.StopShort();
            TurnBack();
            return Vector2.zero;
        }

        /// <summary>That way there is no ground just ahead of it.</summary>
        bool IsAtADrop(Vector2 velocity)
        {
            if (velocity.sqrMagnitude < 0.01f || !_characterController.isGrounded)
            {
                return false;
            }

            var way = new Vector3(velocity.x, 0f, velocity.y);
            Vector3 eye = transform.position + Vector3.up * EyeHeight;
            Vector3 ahead = eye + way.normalized * _characterController.radius + way * LookAhead;
            return !Physics.Linecast(eye, ahead, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                && !Physics.Raycast(ahead, Vector3.down, EyeHeight + DeepestStep, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Something solid that is neither a player nor another enemy: a charge ends on it, a stroll turns round.</summary>
        void RunInto(Vector3 normal)
        {
            var way = new Vector3(_melee.Velocity.x, 0f, _melee.Velocity.y);
            if (Vector3.Dot(way.normalized, normal) > -0.5f)
            {
                return;
            }

            if (!_melee.IsCharging)
            {
                TurnBack();
                return;
            }

            _melee.ChargeBlocked();
            Vector3 horns = transform.position + transform.forward * (_characterController.radius + 0.3f) + Vector3.up * 0.8f;
            ShardBurst.Spawn(_debrisMaterial, horns, -transform.forward, ((MeleeEnemyConfig)_config).DustLight, ((MeleeEnemyConfig)_config).DustShade, 18, 6f, 0.18f);
            _snow?.Ring(transform.position, 1.6f, 24, 0.6f);
            FloatingText.Spawn(transform.position + Vector3.up * (_characterController.height + 0.9f), "DAZED!", HintColor);
            CameraShake.Add(0.4f);
        }

        void TurnBack()
        {
            if (Time.time >= _lastTurnBack + TurnBackTime)
            {
                _lastTurnBack = Time.time;
                _melee.CircleDirection = -_melee.CircleDirection;
            }
        }

        void CreateSnow()
        {
            if (_config is MeleeEnemyConfig { Charges: true } config && _debrisMaterial != null)
            {
                _snow = new DustCloud(transform, _debrisMaterial, config.DustLight, config.DustShade, 160);
            }
        }

        /// <summary>A hoof scrapes before the charge, the run leaves a wake, and the skid ploughs snow ahead of it.</summary>
        void StirSnow(float dt)
        {
            if (_snow == null)
            {
                return;
            }

            bool scraping = _melee.State == MeleeState.Windup;
            bool skidding = _melee.State == MeleeState.Recover && _melee.Velocity.sqrMagnitude > 0.5f;
            if (!scraping && !skidding && !_melee.IsCharging)
            {
                _snowDue = 0f;
                return;
            }

            Vector3 ahead = transform.forward, right = transform.right;
            for (_snowDue += dt * (scraping ? 26f : 95f); _snowDue >= 1f; _snowDue -= 1f)
            {
                Vector3 foot = transform.position + right * Random.Range(-0.35f, 0.35f) + ahead * (scraping ? 0.45f : skidding ? 0.6f : -0.2f);
                Vector3 thrown = ahead * (skidding ? Random.Range(0.3f, 1f) : -Random.Range(0.5f, 1.3f)) + right * Random.Range(-0.5f, 0.5f);
                _snow.Throw(foot, foot + thrown + Vector3.up * Random.Range(0.1f, 0.5f), scraping ? 0.3f : 0.5f, 0.6f);
            }
        }
    }
}
