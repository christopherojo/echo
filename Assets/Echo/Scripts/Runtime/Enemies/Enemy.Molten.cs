using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>What Ashforge's foes leave on the floor: the Cinderfin's wake, the Slagtoad's lobs, and what runs out of it when it dies.</summary>
    public sealed partial class Enemy
    {
        /// <summary>A toad reaches a second player this much further off than it would begin a throw for (m).</summary>
        const float LobReach = 4f;

        /// <summary>Its pot has tipped over this long after it died (s).</summary>
        const float SpillAfter = 0.35f;

        [Tooltip("Burning foes only: the metal on the floor, and the glow of a lump in the air.")]
        [SerializeField] Material _molten;
        [SerializeField] Material _moltenGlow;

        Vector3 _wakeLast;
        bool _wakes;
        bool _spilt;

        /// <summary>A run leaves a patch behind it for every so many metres.</summary>
        void LeaveWake()
        {
            if (_molten == null || !(_config is MeleeEnemyConfig { WakeRadius: > 0f } config))
            {
                return;
            }

            if (!_melee.IsCharging)
            {
                _wakes = false;
                return;
            }

            Vector3 at = transform.position;
            if (_wakes && (at - _wakeLast).sqrMagnitude < config.WakeSpacing * config.WakeSpacing)
            {
                return;
            }

            _wakes = true;
            _wakeLast = at;
            MoltenPool.Spawn(_molten, at - transform.forward * 0.5f, config.WakeRadius, config.WakeTime, config.WakeDamage, _players);
        }

        /// <summary>A lump for its target, and one for each other player near enough.</summary>
        void Lob()
        {
            var config = (RangedEnemyConfig)_config;
            Vector3 from = MuzzlePosition;
            foreach (PlayerController player in _players)
            {
                if (player == null || player.IsDead
                    || player != _target && (player.transform.position - transform.position).magnitude > config.PreferredMaxDistance + LobReach)
                {
                    continue;
                }

                Vector3 lead = player.Velocity * (config.LobTime * config.LobLead);
                lead.y = 0f;
                SlagLump.Throw(_molten, _moltenGlow, _debrisMaterial, from, player.transform.position + lead, config, _players);
            }

            ShardBurst.Spawn(_debrisMaterial, from, Vector3.up, SlagLump.Bright, SlagLump.Dull, 12, 5f, 0.12f);
            CameraShake.Add(0.12f);
        }

        void SpillOut()
        {
            if (!_spilt && _deathTimer >= SpillAfter && _molten != null && _config is RangedEnemyConfig { Lobs: true } config)
            {
                _spilt = true;
                MoltenPool.Spawn(_molten, transform.position, config.SpillRadius, config.PoolTime, config.PoolDamage, _players);
            }
        }
    }
}
