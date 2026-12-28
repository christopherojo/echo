using Echo.Audio;
using System.Collections.Generic;
using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// One slow shard of a Rimebell's fan. It flies straight, breaks on the first player it hurts, on a parry and on anything
    /// solid, and passes through someone who is rolling.
    /// </summary>
    public sealed class IceShard : MonoBehaviour
    {
        public static readonly Color Pale = new Color(0.93f, 0.97f, 1f);
        public static readonly Color Blue = new Color(0.45f, 0.7f, 0.93f);

        /// <summary>It turns about its length this fast (degrees per second).</summary>
        const float Spin = 260f;

        [Tooltip("The shard itself, which spins about its length.")]
        [SerializeField] Transform _model;

        [Tooltip("Toon material with vertex colour: the chips it breaks into.")]
        [SerializeField] Material _debrisMaterial;

        readonly Collider[] _overlaps = new Collider[24];
        readonly HashSet<PlayerController> _met = new HashSet<PlayerController>();
        RangedEnemyConfig _config;
        float _flown;

        /// <summary>Sends it the way it points.</summary>
        public void Throw(RangedEnemyConfig config)
        {
            _config = config;
        }

        void Update()
        {
            float step = _config.ShardSpeed * Time.deltaTime;
            if (step <= 0f)
            {
                return;
            }

            LaserBeam.Reach(transform.position, transform.forward, step + _config.ShardRadius, out bool solid);
            transform.position += transform.forward * step;
            _flown += step;
            _model.Rotate(Vector3.forward, Spin * Time.deltaTime, Space.Self);
            if (StrikePlayer() || solid || _flown >= _config.ShardRange)
            {
                Break();
            }
        }

        /// <returns>True if it hurt someone or was parried.</returns>
        bool StrikePlayer()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, _config.ShardRadius, _overlaps, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var player = _overlaps[i].GetComponentInParent<PlayerController>();
                if (player == null || player.IsDead || !_met.Add(player))
                {
                    continue;
                }

                bool parried = false;
                float before = player.Life.Health.Current;
                Vector3 push = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
                player.ReceiveHit(new IncomingHit(_config.LaserDamage, push, _config.PlayerKnockbackSpeed, parryable: true, parried: () => parried = true));
                if (parried || player.Life.Health.Current < before)
                {
                    return true;
                }
            }

            return false;
        }

        void Break()
        {
            SoundPlayer.PlayCue(lib => lib.SeedImpact, volume: 0.6f, pitchJitter: 0.1f, cooldown: 0.05f, worldPos: transform.position, rank: SoundRank.Small, pitch: 1.4f);
            ShardBurst.Spawn(_debrisMaterial, transform.position, -transform.forward, Pale, Blue, 9, 3.5f, 0.13f);
            Destroy(gameObject);
        }
    }
}
