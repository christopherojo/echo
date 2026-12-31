using System.Collections.Generic;
using Echo.Audio;
using Echo.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Combat
{
    /// <summary>
    /// Glowing emerald-gold healing mote dropped by defeated enemies. Arcs softly to the ground and magnetically pulls
    /// toward nearby wounded players to restore a quick burst of health. Heavy/elite enemies always drop at least one
    /// and may also spawn a <see cref="FlaskPickup"/> crystal.
    /// </summary>
    public sealed class HealthOrb : MonoBehaviour
    {
        static readonly Color OrbColor = new Color(0.42f, 0.96f, 0.62f, 1f);
        static Material _sharedMaterial;

        const float ScatterTime = 0.36f;
        const float MagnetRange = 9f;
        const float SeekSpeed = 11.5f;
        const float PickupRadius = 1.05f;
        const float MaxLifetime = 14f;

        IReadOnlyList<PlayerController> _players;
        float _healAmount;
        float _groundY;
        Vector3 _velocity;
        float _age;
        bool _collected;

        /// <summary>Rolls and spawns health orbs (and optional flask crystals) from a fallen enemy.</summary>
        public static void SpawnFromEnemy(
            Vector3 origin,
            float enemyMaxHealth,
            bool isBoss,
            bool hasShellOrElite,
            IReadOnlyList<PlayerController> players)
        {
            if (players == null || players.Count == 0)
            {
                return;
            }

            EchoFlaskConfig config = EchoFlaskLink.Load();
            bool isHeavy = hasShellOrElite || enemyMaxHealth >= config.HeavyEnemyHealthThreshold;
            float share = Menus.SettingsService.Current.HealthShare;

            float worstHealth = 1f;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController p = players[i];
                if (p != null && !p.IsDead)
                {
                    worstHealth = Mathf.Min(worstHealth, p.Life.Health.Fraction);
                }
            }

            // Below, not at: a chance of 0 is never.
            if (Random.value < config.HealthOrbChance(worstHealth, isHeavy, isBoss, share))
            {
                int count = isBoss ? 2 : 1;
                for (int i = 0; i < count; i++)
                {
                    SpawnOrb(origin, config.HealthOrbHeal, players, i, count);
                }
            }

            if (isBoss || Random.value < config.FlaskChance(isHeavy, isBoss, share))
            {
                FlaskPickup.Spawn(origin, players, once: isBoss);
            }
        }

        /// <summary>Spawns one glowing healing orb directly at <paramref name="origin"/> (e.g. from breakable crates).</summary>
        public static void SpawnSingle(Vector3 origin, float healAmount, IReadOnlyList<PlayerController> players)
        {
            if (players == null || players.Count == 0 || healAmount <= 0f)
            {
                return;
            }

            SpawnOrb(origin, healAmount, players, 0, 1);
        }

        static void SpawnOrb(Vector3 origin, float healAmount, IReadOnlyList<PlayerController> players, int index, int count)
        {
            float angle = (Mathf.PI * 2f * index / Mathf.Max(1, count)) + Random.Range(-0.55f, 0.55f);
            float outward = Random.Range(1.4f, 2.8f);
            Vector3 scatter = new Vector3(Mathf.Cos(angle) * outward, Random.Range(2.8f, 4.2f), Mathf.Sin(angle) * outward);

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Health Orb";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = origin + Vector3.up * 0.85f;
            go.transform.localScale = Vector3.one * 0.24f;

            Renderer r = go.GetComponent<Renderer>();
            r.sharedMaterial = OrbMaterial();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;

            var orb = go.AddComponent<HealthOrb>();
            orb._players = players;
            orb._healAmount = healAmount;
            orb._groundY = origin.y + 0.45f;
            orb._velocity = scatter;
        }

        void Update()
        {
            if (_collected)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            _age += dt;
            if (_age >= MaxLifetime)
            {
                Destroy(gameObject);
                return;
            }

            if (_age < ScatterTime)
            {
                AdvanceScatter(dt);
                return;
            }

            PlayerController target = FindWoundedPlayer();
            if (target == null)
            {
                // Settle softly and bob until someone needs healing.
                AdvanceScatter(dt);
                float bob = Mathf.Sin(_age * 4f) * 0.08f;
                Vector3 p = transform.position;
                if (p.y <= _groundY + 0.16f)
                {
                    p.y = _groundY + 0.12f + bob;
                    transform.position = p;
                }

                float pulse = 0.24f + 0.03f * Mathf.Sin(_age * 6f);
                transform.localScale = Vector3.one * pulse;
                return;
            }

            Vector3 goal = target.transform.position + Vector3.up * 1.0f;
            Vector3 toGoal = goal - transform.position;
            float dist = toGoal.magnitude;
            if (dist <= PickupRadius)
            {
                Collect(target);
                return;
            }

            float speed = SeekSpeed * (1f + (_age - ScatterTime) * 0.4f);
            transform.position += toGoal / dist * Mathf.Min(dist, speed * dt);
        }

        void AdvanceScatter(float dt)
        {
            _velocity.y -= 10.5f * dt;
            _velocity.x = Mathf.MoveTowards(_velocity.x, 0f, 3.2f * dt);
            _velocity.z = Mathf.MoveTowards(_velocity.z, 0f, 3.2f * dt);
            transform.position += _velocity * dt;
            if (transform.position.y < _groundY)
            {
                Vector3 p = transform.position;
                p.y = _groundY;
                transform.position = p;
                _velocity.y = Mathf.Abs(_velocity.y) > 0.7f ? Mathf.Abs(_velocity.y) * 0.35f : 0f;
            }
        }

        PlayerController FindWoundedPlayer()
        {
            if (_players == null)
            {
                return null;
            }

            PlayerController best = null;
            float bestSq = MagnetRange * MagnetRange;
            for (int i = 0; i < _players.Count; i++)
            {
                PlayerController p = _players[i];
                if (p == null || p.IsDead || p.Life.Health.Fraction >= 0.999f)
                {
                    continue;
                }

                float d = (p.transform.position - transform.position).sqrMagnitude;
                if (d <= bestSq)
                {
                    bestSq = d;
                    best = p;
                }
            }

            return best;
        }

        void Collect(PlayerController receiver)
        {
            if (_collected)
            {
                return;
            }

            _collected = true;
            float healed = receiver.ReceiveHeal(_healAmount);
            if (healed > 0f)
            {
                SoundPlayer.PlayCue(lib => lib.HealthMote, volume: 0.52f, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: receiver.transform.position);
            }

            Destroy(gameObject);
        }

        static Material OrbMaterial()
        {
            if (_sharedMaterial != null)
            {
                return _sharedMaterial;
            }

            Shader shader = Shader.Find("Echo/Glow") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            _sharedMaterial = new Material(shader) { name = "HealthOrbGlow" };
            if (_sharedMaterial.HasProperty("_BaseColor"))
            {
                _sharedMaterial.SetColor("_BaseColor", OrbColor);
            }
            else
            {
                _sharedMaterial.color = OrbColor;
            }

            if (_sharedMaterial.HasProperty("_Strength"))
            {
                _sharedMaterial.SetFloat("_Strength", 1.75f);
            }

            if (_sharedMaterial.HasProperty("_Alpha"))
            {
                _sharedMaterial.SetFloat("_Alpha", 0.94f);
            }

            return _sharedMaterial;
        }
    }
}
