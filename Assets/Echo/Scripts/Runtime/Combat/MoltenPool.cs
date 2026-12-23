using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Combat
{
    /// <summary>Molten metal lying on the floor. It burns whoever stands in it until it has cooled.</summary>
    public sealed class MoltenPool : MonoBehaviour
    {
        const int Corners = 22;
        const float SpreadTime = 0.18f, CoolTime = 0.6f;

        /// <summary>It bites the same player again after this long (s).</summary>
        const float Again = 0.7f;

        /// <summary>Just above paving; feet higher than this over it are clear of it (m).</summary>
        const float Lift = 0.06f, Clear = 0.5f;

        static Mesh _shape;

        /// <summary>When each player was last bitten, by whichever pool: several lying over each other are one fire.</summary>
        static readonly Dictionary<PlayerController, float> Bitten = new Dictionary<PlayerController, float>();

        Transform _floor;
        Vector3 _place;
        IReadOnlyList<PlayerController> _players;
        float _radius;
        float _time;
        float _damage;
        float _age;
        bool _cooling;

        /// <summary>Burning now, and how far from its middle (m).</summary>
        public bool Burns => _age >= SpreadTime * 0.5f && !_cooling;
        public float Radius => _radius;

        /// <param name="time">How long it burns (s); infinity until <see cref="Cool"/>.</param>
        public static MoltenPool Spawn(Material molten, Vector3 at, float radius, float time, float damage, IReadOnlyList<PlayerController> players)
        {
            var pool = new GameObject("Molten Pool").AddComponent<MoltenPool>();
            pool.transform.SetPositionAndRotation(at + Vector3.up * Lift, Quaternion.Euler(0f, Random.value * 360f, 0f));
            pool.gameObject.AddComponent<MeshFilter>().sharedMesh = Shape();
            var renderer = pool.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = molten;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            // What lies on a moving floor goes with it.
            if (Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, out RaycastHit under, 1.2f, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                && !under.collider.gameObject.isStatic && !(under.collider is CharacterController))
            {
                pool._floor = under.collider.transform;
                pool._place = pool._floor.InverseTransformPoint(pool.transform.position);
            }

            pool._players = players;
            pool._radius = radius;
            pool._time = time;
            pool._damage = damage;
            pool.transform.localScale = Vector3.zero;
            return pool;
        }

        /// <summary>It turns solid and is gone.</summary>
        public void Cool()
        {
            if (!_cooling)
            {
                _cooling = true;
                _age = 0f;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => Bitten.Clear();

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (_floor != null)
            {
                transform.position = _floor.TransformPoint(_place);
            }

            _age += Time.deltaTime;
            if (_cooling)
            {
                float left = Mathf.Max(0f, 1f - _age / CoolTime);
                transform.localScale = new Vector3(left, 1f, left) * _radius;
                if (left <= 0f)
                {
                    Destroy(gameObject);
                }

                return;
            }

            float open = Mathf.SmoothStep(0f, 1f, _age / SpreadTime);
            transform.localScale = new Vector3(open * _radius, 1f, open * _radius);
            if (_age >= _time)
            {
                Cool();
                return;
            }

            foreach (PlayerController player in _players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 off = player.transform.position - transform.position;
                float above = off.y;
                off.y = 0f;
                if (Mathf.Abs(above) > Clear || off.magnitude > _radius * open * 0.92f || Bitten.TryGetValue(player, out float at) && Time.time < at + Again)
                {
                    continue;
                }

                Bitten[player] = Time.time;
                player.ReceiveHit(new IncomingHit(_damage, off.sqrMagnitude > 0.01f ? off.normalized : Vector3.back, 4.5f));
            }
        }

        /// <summary>A flat blot, one metre from middle to edge; its rim is already dark (red), its middle runs (green).</summary>
        static Mesh Shape()
        {
            if (_shape != null)
            {
                return _shape;
            }

            var points = new Vector3[1 + Corners * 2];
            var colors = new Color[points.Length];
            var uvs = new Vector2[points.Length];
            colors[0] = new Color(0.1f, 0.16f, 0f);
            for (int i = 0; i < Corners; i++)
            {
                float angle = i * Mathf.PI * 2f / Corners;
                float reach = 1f + 0.05f * Mathf.Sin(i * 2.3f) + 0.04f * Mathf.Sin(i * 4.1f + 1f);
                var way = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                points[1 + i] = way * (reach * 0.8f);
                points[1 + Corners + i] = way * reach;
                colors[1 + i] = new Color(0.3f, 0.12f, 0f);
                colors[1 + Corners + i] = new Color(1f, 0.05f, 0f);
            }

            for (int i = 0; i < points.Length; i++)
            {
                uvs[i] = new Vector2(points[i].x, points[i].z) * 1.4f;
            }

            var triangles = new List<int>();
            for (int i = 0; i < Corners; i++)
            {
                int a = 1 + i, b = 1 + (i + 1) % Corners;
                triangles.AddRange(new[] { 0, b, a, a, b, b + Corners, a, b + Corners, a + Corners });
            }

            _shape = new Mesh { name = "Molten Pool", vertices = points, colors = colors, uv = uvs };
            _shape.SetTriangles(triangles, 0);
            _shape.RecalculateBounds();
            return _shape;
        }
    }
}
