using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>A slow, straight shot. Hits the first living player or solid object in its path; passes through enemies.</summary>
    public sealed class EnemyProjectile : MonoBehaviour
    {
        readonly RaycastHit[] _hits = new RaycastHit[8];
        Vector3 _velocity;
        RangedEnemyConfig _config;
        float _age;

        public static EnemyProjectile Spawn(Vector3 position, Vector3 direction, RangedEnemyConfig config, Material material)
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "Enemy Projectile";
            Object.Destroy(sphere.GetComponent<Collider>());
            if (material != null)
            {
                sphere.GetComponent<Renderer>().sharedMaterial = material;
            }

            sphere.transform.position = position;
            sphere.transform.localScale = Vector3.one * (config.ProjectileRadius * 2f);
            var projectile = sphere.AddComponent<EnemyProjectile>();
            projectile._velocity = direction * config.ProjectileSpeed;
            projectile._config = config;
            return projectile;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age >= _config.ProjectileLifetime)
            {
                Destroy(gameObject);
                return;
            }

            float distance = _velocity.magnitude * dt;
            if (distance <= 0f)
            {
                return;
            }

            Vector3 direction = _velocity.normalized;
            int count = Physics.SphereCastNonAlloc(transform.position, _config.ProjectileRadius, direction, _hits, distance,
                Physics.AllLayers, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            Collider blocker = null;
            for (int i = 0; i < count; i++)
            {
                Collider hitCollider = _hits[i].collider;
                if (hitCollider.GetComponentInParent<Enemy>() != null)
                {
                    continue;
                }

                var player = hitCollider.GetComponentInParent<PlayerController>();
                if (player != null && player.IsDead)
                {
                    continue;
                }

                if (_hits[i].distance < nearest)
                {
                    nearest = _hits[i].distance;
                    blocker = hitCollider;
                }
            }

            if (blocker != null)
            {
                var player = blocker.GetComponentInParent<PlayerController>();
                if (player != null)
                {
                    player.ReceiveHit(new IncomingHit(_config.ProjectileDamage, direction, _config.PlayerKnockbackSpeed, parryable: true));
                }

                Destroy(gameObject);
                return;
            }

            transform.position += direction * distance;
        }
    }
}
