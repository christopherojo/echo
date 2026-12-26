using UnityEngine;

namespace Echo.Valley
{
    /// <summary>
    /// A sheet the wind has carried off the line, caught on something by one edge: it streams and snaps in the wind, and is seen from
    /// afar. Its edge lies along the x of what it hangs on.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class BlownSheet : MonoBehaviour
    {
        const int Across = 6, Along = 12;

        [Tooltip("How long the edge is that is caught, and how far it streams (m).")]
        [SerializeField, Min(0.1f)] float _wide = 1.5f;
        [SerializeField, Min(0.1f)] float _long = 2.8f;

        [Tooltip("Where the wind blows, over the ground.")]
        [SerializeField] Vector3 _wind = new Vector3(0.94f, 0f, 0.34f);

        readonly Vector3[] _points = new Vector3[(Across + 1) * (Along + 1)];
        Mesh _mesh;
        Renderer _seen;

        void Awake()
        {
            var faces = new int[Across * Along * 6];
            var white = new Color[_points.Length];
            for (int i = 0; i < white.Length; i++)
            {
                white[i] = Color.white;
            }

            for (int k = 0, f = 0; k < Along; k++)
            {
                for (int i = 0; i < Across; i++)
                {
                    int a = k * (Across + 1) + i, b = a + Across + 1;
                    faces[f++] = a;
                    faces[f++] = b;
                    faces[f++] = a + 1;
                    faces[f++] = a + 1;
                    faces[f++] = b;
                    faces[f++] = b + 1;
                }
            }

            _mesh = new Mesh { name = "Blown Sheet", vertices = _points, colors = white, triangles = faces };
            _mesh.MarkDynamic();
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (_long + _wide) * 2f);
            GetComponent<MeshFilter>().sharedMesh = _mesh;
            _seen = GetComponent<Renderer>();
        }

        void OnDestroy() => Destroy(_mesh);

        void LateUpdate()
        {
            transform.rotation = Quaternion.identity;
            if (!_seen.isVisible)
            {
                return;
            }

            float now = Time.time;
            Vector3 wind = _wind.normalized, edge = transform.parent.right;

            // Where it is caught along the wind it hangs down across it, or it would be seen from its edge only.
            edge = (edge + Vector3.down * (0.8f * Mathf.Abs(Vector3.Dot(edge, wind)))).normalized;
            float gust = 0.5f + 0.5f * Mathf.Sin(now * 0.9f) * Mathf.Sin(now * 0.43f + 1f), step = _long / Along;
            for (int i = 0; i <= Across; i++)
            {
                float across = (float)i / Across - 0.5f;
                Vector3 at = edge * (across * _wide);
                for (int k = 0; k <= Along; k++)
                {
                    _points[k * (Across + 1) + i] = at;
                    float far = (float)k / Along;
                    float falls = Mathf.Lerp(24f, -8f, gust) * (1f - 0.35f * far) + (16f + 34f * far) * Mathf.Sin(now * 9f - far * 6.5f + across * 1.4f);
                    at += (wind * Mathf.Cos(falls * Mathf.Deg2Rad) + Vector3.down * Mathf.Sin(falls * Mathf.Deg2Rad)) * step;
                }
            }

            _mesh.vertices = _points;
            _mesh.RecalculateNormals();
        }
    }
}
