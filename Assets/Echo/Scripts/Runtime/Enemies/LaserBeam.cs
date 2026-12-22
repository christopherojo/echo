using System.Collections.Generic;
using Echo.Combat;
using Echo.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Enemies
{
    /// <summary>
    /// The shooter's laser: one straight beam, whole at once, from the muzzle to the first solid thing. While it is live
    /// it hits every player in it once; then it thins and is gone. A parry stops it at the player who parried.
    /// </summary>
    public sealed class LaserBeam : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        static readonly Color[] Colors = { new Color(0.5f, 0.2f, 1f), new Color(0.66f, 0.32f, 1f), new Color(1f, 0.93f, 1f) };
        static readonly float[] Widths = { 1.9f, 1.15f, 0.55f };
        static readonly float[] Alphas = { 0.3f, 0.9f, 1f };

        /// <summary>The beam reaches its end this fast (s).</summary>
        const float ReachTime = 0.03f;

        readonly Transform[] _layers = new Transform[3];
        readonly Collider[] _overlaps = new Collider[16];
        readonly HashSet<PlayerController> _hit = new HashSet<PlayerController>();
        readonly List<PlayerController> _inside = new List<PlayerController>();
        RangedEnemyConfig _config;
        Material _glow;
        Vector3 _origin;
        Vector3 _direction;
        float _length;
        float _age;

        public float Length => _length;

        public static LaserBeam Spawn(Vector3 origin, Vector3 direction, RangedEnemyConfig config, Material glow, Material debris)
        {
            var beam = new GameObject("Laser Beam").AddComponent<LaserBeam>();
            beam._config = config;
            beam._glow = glow;
            beam._origin = origin;
            beam._direction = direction.normalized;
            beam._length = Reach(origin, beam._direction, config.LaserRange, out bool solid);
            beam.Build();
            if (solid)
            {
                Vector3 end = origin + beam._direction * beam._length;
                StarFlash.Spawn(glow, end - beam._direction * 0.1f, 0.8f, 0.3f);
                ShardBurst.Spawn(debris, end, -beam._direction, Colors[1], Colors[2], 10, 5f, 0.14f);
            }

            beam.Strike();
            beam.Draw();
            return beam;
        }

        /// <summary>How far a beam from here gets before something solid stops it. Players and enemies don't.</summary>
        public static float Reach(Vector3 origin, Vector3 direction, float range, out bool solid)
        {
            float nearest = range;
            solid = false;
            foreach (RaycastHit hit in Physics.RaycastAll(origin, direction, range, Physics.AllLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance < nearest && hit.collider.GetComponentInParent<Enemy>() == null
                    && hit.collider.GetComponentInParent<PlayerController>() == null)
                {
                    nearest = hit.distance;
                    solid = true;
                }
            }

            return nearest;
        }

        void Build()
        {
            transform.SetPositionAndRotation(_origin, Quaternion.LookRotation(_direction));
            var block = new MaterialPropertyBlock();
            for (int i = 0; i < _layers.Length; i++)
            {
                GameObject layer = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                layer.GetComponent<Collider>().enabled = false;
                Destroy(layer.GetComponent<Collider>());
                layer.name = "Layer " + i;
                layer.transform.SetParent(transform, false);
                layer.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var layerRenderer = layer.GetComponent<MeshRenderer>();
                layerRenderer.sharedMaterial = _glow;
                layerRenderer.shadowCastingMode = ShadowCastingMode.Off;
                layerRenderer.receiveShadows = false;
                layerRenderer.sortingOrder = i;
                block.SetColor(BaseColorId, Colors[i]);
                block.SetFloat(AlphaId, Alphas[i]);
                layerRenderer.SetPropertyBlock(block);
                _layers[i] = layer.transform;
            }
        }

        void Update()
        {
            _age += Time.deltaTime;
            if (_age >= _config.LaserActiveTime + _config.LaserFadeTime)
            {
                Destroy(gameObject);
                return;
            }

            if (_age <= _config.LaserActiveTime && Time.deltaTime > 0f)
            {
                Strike();
            }

            Draw();
        }

        /// <summary>Nearest first, so a player who parries covers whoever stands behind them.</summary>
        void Strike()
        {
            int count = Physics.OverlapCapsuleNonAlloc(_origin, _origin + _direction * _length, _config.LaserRadius, _overlaps,
                Physics.AllLayers, QueryTriggerInteraction.Ignore);
            _inside.Clear();
            for (int i = 0; i < count; i++)
            {
                var player = _overlaps[i].GetComponentInParent<PlayerController>();
                if (player != null && !player.IsDead && !_hit.Contains(player) && !_inside.Contains(player))
                {
                    _inside.Add(player);
                }
            }

            _inside.Sort((a, b) => Along(a).CompareTo(Along(b)));
            foreach (PlayerController player in _inside)
            {
                _hit.Add(player);
                bool blocked = false;
                player.ReceiveHit(new IncomingHit(_config.LaserDamage, _direction, _config.PlayerKnockbackSpeed, parryable: true,
                    parried: () => blocked = true));
                if (blocked)
                {
                    _length = Mathf.Clamp(Along(player) - player.BodyRadius, 0.2f, _length);
                    StarFlash.Spawn(_glow, _origin + _direction * _length, 1.1f, 0.3f);
                    break;
                }
            }
        }

        float Along(PlayerController player) => Vector3.Dot(player.transform.position - _origin, _direction);

        void Draw()
        {
            float reach = _length * Mathf.Clamp01((_age + 0.01f) / ReachTime);
            // Bursts out wide, settles, then thins to nothing.
            float width = _age < _config.LaserActiveTime
                ? Mathf.Lerp(1.5f, 1f, _age / Mathf.Max(0.01f, _config.LaserActiveTime))
                : Mathf.Pow(1f - Mathf.Clamp01((_age - _config.LaserActiveTime) / Mathf.Max(0.01f, _config.LaserFadeTime)), 2f);
            for (int i = 0; i < _layers.Length; i++)
            {
                float across = _config.LaserRadius * 2f * Widths[i] * width;
                _layers[i].localPosition = new Vector3(0f, 0f, reach * 0.5f);
                _layers[i].localScale = new Vector3(across, reach * 0.5f, across);
            }
        }
    }
}
