using Echo.Combat;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>The Rimebell's shot: a fan of shards, the middle one at whoever it is aiming at.</summary>
    public sealed partial class Enemy
    {
        // Aims at this height above a player's feet, no steeper than this, and as if they stood at least this far away.
        const float ChestHeight = 0.9f;
        const float SteepestShot = 25f;
        const float NearestAim = 3f;

        [Tooltip("Ranged with shards only: what it throws.")]
        [SerializeField] IceShard _shardPrefab;

        void ThrowShards()
        {
            var config = (RangedEnemyConfig)_config;
            Vector3 muzzle = MuzzlePosition;
            float drop = 0f;
            if (_target != null)
            {
                Vector3 to = _target.transform.position + Vector3.up * ChestHeight - muzzle;
                float level = Mathf.Max(NearestAim, new Vector2(to.x, to.z).magnitude);
                drop = Mathf.Clamp(-Mathf.Atan2(to.y, level) * Mathf.Rad2Deg, -SteepestShot, SteepestShot);
            }

            for (int i = 0; i < config.ShardCount; i++)
            {
                float aside = (i - (config.ShardCount - 1) * 0.5f) * config.ShardSpread;
                Quaternion way = transform.rotation * Quaternion.Euler(drop, aside, 0f);
                Instantiate(_shardPrefab, muzzle, way).Throw(config);
            }

            ShardBurst.Spawn(_debrisMaterial, muzzle, transform.forward, IceShard.Pale, IceShard.Blue, 10, 4f, 0.1f);
        }
    }
}
