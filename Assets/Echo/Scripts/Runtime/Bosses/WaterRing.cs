using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Bosses
{
    /// <summary>
    /// Shows one ring of <see cref="RingWaves"/>: a low breaker with a foam lip running outward. Its mesh is laid out anew
    /// every frame, and it ends at the court's walls.
    /// </summary>
    public sealed class WaterRing
    {
        const int Segments = 72;

        // Across the wave from its front to its trail: metres ahead of the crest, and height as a share of the crest's.
        static readonly Vector2[] Profile =
        {
            new Vector2(0.42f, 0f), new Vector2(0.30f, 0.42f), new Vector2(0.16f, 0.86f), new Vector2(0f, 1f),
            new Vector2(-0.18f, 0.72f), new Vector2(-0.55f, 0.22f), new Vector2(-1.15f, 0.03f),
        };

        // The strips from the second to the fifth point are foam.
        const int FoamFrom = 1, FoamTo = 4;

        readonly GameObject _object;
        readonly Mesh _mesh;
        readonly Vector3[] _points = new Vector3[(Segments + 1) * Profile.Length];
        readonly Rect _ground;
        readonly bool _round;
        readonly float _floor;
        readonly float _crest;
        readonly float _width;
        readonly float _spill;

        // Over the edge it goes this far out (m) and is gone.
        const float Over = 1.9f;

        /// <param name="ground">It is only shown inside this (x, z).</param>
        /// <param name="crest">Height of the crest (m).</param>
        /// <param name="round">The ground is the circle in that square.</param>
        /// <param name="width">1 for a breaker, less for a ripple.</param>
        /// <param name="spill">How far down the water falls outside the ground (m); 0: it ends at the edge.</param>
        public WaterRing(Transform parent, Material water, Material foam, Rect ground, float floor, float crest, bool round = false, float width = 1f, float spill = 0f)
        {
            _spill = spill;
            _ground = ground;
            _round = round;
            _floor = floor;
            _crest = crest;
            _width = width;
            _mesh = new Mesh { name = "Water Ring" };
            _mesh.MarkDynamic();
            _mesh.vertices = _points;
            _mesh.subMeshCount = 2;
            var body = new List<int>();
            var lip = new List<int>();
            int across = Profile.Length;
            for (int s = 0; s < Segments; s++)
            {
                for (int p = 0; p < across - 1; p++)
                {
                    int a = s * across + p, b = a + across;
                    (p >= FoamFrom && p < FoamTo ? lip : body).AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
                }
            }

            _mesh.SetTriangles(body, 0);
            _mesh.SetTriangles(lip, 1);
            _object = new GameObject("Water Ring", typeof(MeshFilter), typeof(MeshRenderer));
            _object.transform.SetParent(parent, false);
            _object.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            _object.GetComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = _object.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { water, foam };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            _object.SetActive(false);
        }

        public bool Shown => _object.activeSelf;
        public void Hide() => _object.SetActive(false);

        /// <param name="strength">1 full height, 0 flat.</param>
        /// <param name="stops">How far it gets from there, that way, before something stands in its way (m); null for open ground.</param>
        public void Show(Vector2 centre, float radius, float strength, System.Func<Vector2, Vector2, float> stops = null)
        {
            int across = Profile.Length;
            for (int s = 0; s <= Segments; s++)
            {
                float angle = s * Mathf.PI * 2f / Segments;
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

                // The lip runs a little ahead here and behind there, so it reads as water.
                float ragged = (0.09f * Mathf.Sin(angle * 9f + radius * 2f) + 0.06f * Mathf.Sin(angle * 17f - radius * 3f)) * _width;
                float edge = Edge(centre, way);
                if (stops != null)
                {
                    edge = Mathf.Min(edge, stops(centre, way));
                }

                if (_spill > 0f)
                {
                    Pour(s * across, centre, way, radius + ragged, edge, strength * (0.9f + ragged));
                    continue;
                }

                for (int p = 0; p < across; p++)
                {
                    float out_ = Mathf.Clamp(radius + Profile[p].x * _width + ragged, 0.05f, edge);
                    float high = radius + ragged >= edge ? 0f : Profile[p].y * _crest * strength * (0.9f + ragged);
                    _points[s * across + p] = new Vector3(centre.x + way.x * out_, _floor + 0.03f + high, centre.y + way.y * out_);
                }
            }

            _mesh.vertices = _points;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            _object.SetActive(true);
        }

        /// <summary>One cut through a wave that runs on over the edge: it bends down there, falls, and thins out below.</summary>
        void Pour(int first, Vector2 centre, Vector2 way, float crest, float edge, float strength)
        {
            for (int p = 0; p < Profile.Length; p++)
            {
                float out_ = Mathf.Max(0.05f, crest + Profile[p].x * _width);
                float past = Mathf.Clamp(out_ - edge, 0f, Over);
                float fallen = past / Over;
                float high = Profile[p].y * _crest * strength * (1f - fallen) - _spill * fallen * fallen;
                out_ = Mathf.Min(out_, edge + Over);
                _points[first + p] = new Vector3(centre.x + way.x * out_, _floor + 0.03f + high, centre.y + way.y * out_);
            }
        }

        /// <summary>How far it is from a place to the edge of the ground, that way (m).</summary>
        public float Edge(Vector2 from, Vector2 way)
        {
            if (_round)
            {
                Vector2 off = from - _ground.center;
                float half = Vector2.Dot(off, way), radius = _ground.width * 0.5f;
                return Mathf.Max(0f, Mathf.Sqrt(Mathf.Max(0f, half * half - off.sqrMagnitude + radius * radius)) - half);
            }

            float x = way.x > 0.001f ? (_ground.xMax - from.x) / way.x : way.x < -0.001f ? (_ground.xMin - from.x) / way.x : float.MaxValue;
            float y = way.y > 0.001f ? (_ground.yMax - from.y) / way.y : way.y < -0.001f ? (_ground.yMin - from.y) / way.y : float.MaxValue;
            return Mathf.Max(0f, Mathf.Min(x, y));
        }

        public void Destroy()
        {
            Object.Destroy(_mesh);
        }
    }
}
