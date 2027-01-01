using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Bosses
{
    /// <summary>
    /// Shows one wave of <see cref="RayFronts"/>: a straight breaker with a foam lip that runs down to nothing at its two ends. Its mesh is laid
    /// out anew every frame, and it ends where the pool does.
    /// </summary>
    public sealed class RayBreaker
    {
        const int Cuts = 33;

        // Across the wave from its front to its trail: metres ahead of the crest, and height as a share of the crest's.
        static readonly Vector2[] Profile =
        {
            new Vector2(0.46f, 0f), new Vector2(0.36f, 0.4f), new Vector2(0.2f, 0.86f), new Vector2(0f, 1f),
            new Vector2(-0.22f, 0.74f), new Vector2(-0.7f, 0.24f), new Vector2(-1.4f, 0.03f),
        };

        // The strips from the second to the fifth point are foam.
        const int FoamFrom = 1, FoamTo = 4;

        // Its crest begins to sink so far inside its end, and is gone so far outside (m); there it also hangs back.
        const float EndIn = 0.45f, EndOut = 0.35f, HangsBack = 0.4f;

        readonly GameObject _object;
        readonly Mesh _mesh;
        readonly Vector3[] _points = new Vector3[Cuts * Profile.Length];
        readonly PoolShape _pool;
        readonly float _floor;
        readonly float _crest;

        /// <param name="crest">Height of the crest (m).</param>
        public RayBreaker(Transform parent, Material water, Material foam, PoolShape pool, float floor, float crest)
        {
            _pool = pool;
            _floor = floor;
            _crest = crest;
            _mesh = new Mesh { name = "Ray Breaker" };
            _mesh.MarkDynamic();
            _mesh.vertices = _points;
            _mesh.subMeshCount = 2;
            var body = new List<int>();
            var lip = new List<int>();
            int across = Profile.Length;
            for (int cut = 0; cut < Cuts - 1; cut++)
            {
                for (int p = 0; p < across - 1; p++)
                {
                    int a = cut * across + p, b = a + across;
                    (p >= FoamFrom && p < FoamTo ? lip : body).AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
                }
            }

            _mesh.SetTriangles(body, 0);
            _mesh.SetTriangles(lip, 1);
            _object = new GameObject("Ray Breaker", typeof(MeshFilter), typeof(MeshRenderer));
            _object.transform.SetParent(parent, false);
            _object.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            _object.GetComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = _object.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { water, foam };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            _object.SetActive(false);
        }

        public void Hide() => _object.SetActive(false);

        /// <param name="middle">Of its crest.</param>
        /// <param name="way">It runs that way.</param>
        /// <param name="half">Half its length (m).</param>
        /// <param name="strength">1 full height, 0 flat.</param>
        public void Show(Vector2 middle, Vector2 way, float half, float strength)
        {
            var along = new Vector2(-way.y, way.x);
            float gone = Vector2.Dot(middle, way);
            for (int cut = 0; cut < Cuts; cut++)
            {
                float aside = Mathf.Lerp(-half - EndOut, half + EndOut, cut / (Cuts - 1f));
                Vector2 at = middle + along * aside;
                float full = Mathf.SmoothStep(0f, 1f, (half + EndOut - Mathf.Abs(aside)) / (EndIn + EndOut));

                // The lip runs a little ahead here and behind there, so it reads as water.
                float ragged = 0.09f * Mathf.Sin(aside * 2.7f + gone * 2f) + 0.06f * Mathf.Sin(aside * 5.3f - gone * 3f);
                bool wet = _pool.Share(at) <= RayFronts.Rim;
                for (int p = 0; p < Profile.Length; p++)
                {
                    Vector2 on = wet ? at + way * (Profile[p].x * Mathf.Lerp(0.35f, 1f, full) + ragged - HangsBack * (1f - full)) : at;
                    float high = wet ? Profile[p].y * _crest * strength * full * (0.95f + ragged) : 0f;
                    _points[cut * Profile.Length + p] = new Vector3(on.x, _floor + 0.03f + high, on.y);
                }
            }

            _mesh.vertices = _points;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            _object.SetActive(true);
        }

        public void Destroy() => Object.Destroy(_mesh);
    }
}
