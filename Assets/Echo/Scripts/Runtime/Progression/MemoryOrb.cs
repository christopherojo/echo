using System.Collections.Generic;
using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Progression
{
    /// <summary>
    /// A glowing piece of memory dropped by a beaten enemy that scatters briefly, then flies to the party and fills the
    /// shared level bar (D63).
    /// </summary>
    public sealed class MemoryOrb : MonoBehaviour
    {
        static readonly Color OrbColor = new Color(0.82f, 0.62f, 1f, 1f);
        static readonly Color LevelUpColor = new Color(1f, 0.88f, 0.42f, 1f);
        static Material _sharedMaterial;

        IReadOnlyList<PlayerController> _players;
        ProgressionConfig _config;
        int _value;
        int _preferredPlayer;
        Vector3 _velocity;
        float _age;
        bool _collected;

        /// <summary>Spawns glowing pieces of memory at <paramref name="origin"/> that fly to <paramref name="players"/>.</summary>
        /// <param name="share">Less than 1 where more foes come than for two (<see cref="Enemies.Enemy.MemoryShare"/>).</param>
        public static void SpawnBurst(Vector3 origin, float enemyMaxHealth, bool isBoss, IReadOnlyList<PlayerController> players, float share = 1f)
        {
            if (players == null || players.Count == 0)
            {
                return;
            }

            ProgressionConfig config = JourneyProgression.Current.Config;
            int total = config.MemoryForEnemy(enemyMaxHealth, isBoss, alone: !Difficulty.Together(players.Count), share);
            int count = isBoss
                ? Mathf.Max(config.MaxOrbs, 8)
                : Mathf.Clamp(Mathf.RoundToInt(total / 4f), config.MinOrbs, config.MaxOrbs);
            SpawnAmount(origin, total, players, count, isBoss ? 0.28f : 0.2f);
        }

        /// <summary>Spawns a specific amount of EXP memory orbs at <paramref name="origin"/> (e.g. +15 EXP from crates).</summary>
        public static void SpawnAmount(Vector3 origin, int totalMemory, IReadOnlyList<PlayerController> players, int orbCount = 3, float orbScale = 0.2f)
        {
            if (players == null || players.Count == 0 || totalMemory <= 0)
            {
                return;
            }

            ProgressionConfig config = JourneyProgression.Current.Config;
            int count = Mathf.Clamp(orbCount, 1, totalMemory);
            int baseShare = totalMemory / count;
            int remainder = totalMemory - baseShare * count;
            Material mat = OrbMaterial();

            for (int i = 0; i < count; i++)
            {
                int share = baseShare + (i < remainder ? 1 : 0);
                if (share <= 0)
                {
                    continue;
                }

                float angle = (Mathf.PI * 2f * i / count) + Random.Range(-0.35f, 0.35f);
                float outward = Random.Range(2.2f, 4.4f);
                Vector3 scatter = new Vector3(Mathf.Cos(angle) * outward, Random.Range(3.2f, 5.2f), Mathf.Sin(angle) * outward);

                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "Memory Orb";
                Destroy(go.GetComponent<Collider>());
                go.transform.position = origin + Vector3.up * 0.9f;
                go.transform.localScale = Vector3.one * orbScale;
                Renderer r = go.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;

                var orb = go.AddComponent<MemoryOrb>();
                orb._players = players;
                orb._config = config;
                orb._value = share;
                orb._preferredPlayer = i % players.Count;
                orb._velocity = scatter;
            }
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
            if (_age >= _config.OrbMaxLifetime)
            {
                Collect(null);
                return;
            }

            PlayerController target = ChooseTarget();
            if (target == null)
            {
                Collect(null);
                return;
            }

            Vector3 goal = target.transform.position + Vector3.up * 1.0f;
            if (_age < _config.OrbScatterTime)
            {
                _velocity.y -= 11f * dt;
                transform.position += _velocity * dt;
                if (transform.position.y < target.transform.position.y + 0.35f)
                {
                    Vector3 p = transform.position;
                    p.y = target.transform.position.y + 0.35f;
                    transform.position = p;
                    _velocity.y = Mathf.Abs(_velocity.y) * 0.3f;
                }
            }
            else
            {
                Vector3 toGoal = goal - transform.position;
                float dist = toGoal.magnitude;
                float pickup = _config.OrbPickupRadius;
                if (dist <= pickup)
                {
                    Collect(target);
                    return;
                }

                float speed = _config.OrbSeekSpeed * (1f + (_age - _config.OrbScatterTime) * 0.85f);
                Vector3 step = toGoal / dist * Mathf.Min(dist, speed * dt);
                transform.position += step;
            }
        }

        PlayerController ChooseTarget()
        {
            if (_players == null || _players.Count == 0)
            {
                return null;
            }

            if (_preferredPlayer < _players.Count)
            {
                PlayerController pref = _players[_preferredPlayer];
                if (pref != null && !pref.IsDead)
                {
                    return pref;
                }
            }

            PlayerController nearest = null;
            float bestSq = float.MaxValue;
            for (int i = 0; i < _players.Count; i++)
            {
                PlayerController p = _players[i];
                if (p == null || p.IsDead)
                {
                    continue;
                }

                float d = (p.transform.position - transform.position).sqrMagnitude;
                if (d < bestSq)
                {
                    bestSq = d;
                    nearest = p;
                }
            }

            return nearest;
        }

        void Collect(PlayerController receiver)
        {
            if (_collected)
            {
                return;
            }

            _collected = true;
            int gained = JourneyProgression.Current.AddMemory(_value);
            if (gained > 0 && receiver != null)
            {
                SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.9f, pitchJitter: 0f, cooldown: 0.08f, worldPos: receiver.transform.position);
                FloatingText.Spawn(receiver.transform.position + Vector3.up * 2.8f, JourneyProgression.Current.Level.ToString(), LevelUpColor, damage: false);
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
            _sharedMaterial = new Material(shader) { name = "MemoryOrbGlow" };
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
                _sharedMaterial.SetFloat("_Strength", 1.85f);
            }

            if (_sharedMaterial.HasProperty("_Alpha"))
            {
                _sharedMaterial.SetFloat("_Alpha", 0.92f);
            }

            return _sharedMaterial;
        }
    }
}
