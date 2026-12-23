using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.World
{
    /// <summary>
    /// Shows one wave of a <see cref="FieldTide"/>: a long breaker with a foam lip, laid out anew every frame. It lies on the low
    /// ground as that is, and goes under what stands higher.
    /// </summary>
    public sealed class TideFront
    {
        // Metres between two cuts through the wave.
        const float Pace = 0.75f;

        // From its front to its trail: metres ahead of the crest, and height as a share of the crest's.
        static readonly Vector2[] Profile =
        {
            new Vector2(0.72f, 0f), new Vector2(0.62f, 0.34f), new Vector2(0.5f, 0.7f), new Vector2(0.3f, 0.95f), new Vector2(0f, 1f),
            new Vector2(-0.5f, 0.78f), new Vector2(-1.3f, 0.36f), new Vector2(-2.6f, 0.1f), new Vector2(-4.4f, 0f),
        };

        // The low ground is sounded at this pace (m), and may stand this far over the floor before the wave goes under it.
        const float Sounding = 0.75f;
        const float Shallow = 0.55f;

        // The strips from the third to the sixth point are foam.
        const int FoamFrom = 2, FoamTo = 5;

        readonly GameObject _object;
        readonly Mesh _mesh;
        readonly Vector3[] _points;
        readonly int _cuts;
        readonly Rect _field;
        readonly float _floor;
        readonly float _crest;
        readonly float[] _ground;
        readonly int _columns;

        /// <param name="crest">Height of the crest (m).</param>
        /// <param name="ground">Heights over the floor from <see cref="Sound"/>.</param>
        public TideFront(Transform parent, Material water, Material foam, Rect field, float floor, float crest, float[] ground)
        {
            _ground = ground;
            _columns = Columns(field);
            _field = field;
            _floor = floor;
            _crest = crest;
            _cuts = Mathf.CeilToInt(field.height / Pace) + 1;
            _points = new Vector3[_cuts * Profile.Length];
            _mesh = new Mesh { name = "Tide Front" };
            _mesh.MarkDynamic();
            _mesh.vertices = _points;
            _mesh.subMeshCount = 2;
            var body = new List<int>();
            var lip = new List<int>();
            int across = Profile.Length;
            for (int cut = 0; cut < _cuts - 1; cut++)
            {
                for (int p = 0; p < across - 1; p++)
                {
                    int a = cut * across + p, b = a + across;
                    (p >= FoamFrom && p < FoamTo ? lip : body).AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
                }
            }

            _mesh.SetTriangles(body, 0);
            _mesh.SetTriangles(lip, 1);
            _object = new GameObject("Tide Front", typeof(MeshFilter), typeof(MeshRenderer));
            _object.transform.SetParent(parent, false);
            _object.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            _object.GetComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = _object.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { water, foam };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            _object.SetActive(false);
        }

        static int Columns(Rect field) => Mathf.CeilToInt(field.width / Sounding) + 1;

        /// <summary>The low ground's height over the floor, all over the field.</summary>
        public static float[] Sound(Rect field, float floor)
        {
            int columns = Columns(field), rows = Mathf.CeilToInt(field.height / Sounding) + 1;
            var heights = new float[columns * rows];
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    var above = new Vector3(field.xMin + column * Sounding, floor + 12f, field.yMin + row * Sounding);
                    heights[row * columns + column] = Physics.Raycast(above, Vector3.down, out RaycastHit hit, 12f, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                        && hit.point.y - floor < Shallow ? hit.point.y - floor : 0f;
                }
            }

            return heights;
        }

        float Ground(float x, float z)
        {
            float u = Mathf.Clamp((x - _field.xMin) / Sounding, 0f, _columns - 1.001f), v = Mathf.Clamp((z - _field.yMin) / Sounding, 0f, _ground.Length / _columns - 1.001f);
            int column = (int)u, row = (int)v, at = row * _columns + column;
            return Mathf.Lerp(Mathf.Lerp(_ground[at], _ground[at + 1], u - column), Mathf.Lerp(_ground[at + _columns], _ground[at + _columns + 1], u - column), v - row);
        }

        public void Hide() => _object.SetActive(false);

        public void Show(FieldTide tide, int wave)
        {
            float strength = tide.Strength(wave), time = Time.time;
            for (int cut = 0; cut < _cuts; cut++)
            {
                float z = Mathf.Min(_field.yMin + cut * Pace, _field.yMax);
                float x = tide.Crest(wave, z);

                // The lip runs a little ahead here and behind there, and stands higher in some places, so it reads as water.
                float ragged = 0.14f * Mathf.Sin(z * 2.3f + time * 5f) + 0.09f * Mathf.Sin(z * 5.1f - time * 7f);
                float high = _crest * strength * (1f + 0.12f * Mathf.Sin(z * 0.9f - time * 3f) + ragged * 0.3f);
                for (int p = 0; p < Profile.Length; p++)
                {
                    float at = x + Profile[p].x + ragged * Profile[p].y;
                    _points[cut * Profile.Length + p] = new Vector3(at, _floor + 0.1f * strength + Mathf.Max(Ground(at, z), Profile[p].y * high), z);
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
