using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// A long strip of cloth on a pole by the gale road. It hangs while it is quiet, stirs as the wind rises and stands straight
    /// out and cracks while it blows: one reads the gale from it.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class GalePennant : MonoBehaviour
    {
        const int Parts = 9;

        [SerializeField] GaleWagon _wagon;
        [SerializeField] float _long = 2.6f;
        [SerializeField] float _wide = 0.5f;
        [SerializeField] Color _cloth = new Color(0.32f, 0.045f, 0.07f);
        [SerializeField] Color _hem = new Color(0.72f, 0.43f, 0.12f);

        readonly Vector3[] _points = new Vector3[(Parts + 1) * 4];
        Mesh _mesh;
        float _wind;
        float _beat;

        void Awake()
        {
            var colors = new Color[_points.Length];
            var faces = new int[Parts * 12];
            int sheet = (Parts + 1) * 2;
            for (int i = 0; i <= Parts; i++)
            {
                for (int side = 0; side < 2; side++)
                {
                    Color tint = i >= Parts - 1 ? _hem : _cloth * (1f - 0.25f * side);
                    tint.a = 1f;
                    colors[i * 2 + side] = tint;
                    colors[sheet + i * 2 + side] = tint;
                }

                if (i == Parts)
                {
                    break;
                }

                int a = i * 2, b = sheet + a, at = i * 12;
                (faces[at], faces[at + 1], faces[at + 2], faces[at + 3], faces[at + 4], faces[at + 5]) = (a, a + 1, a + 2, a + 1, a + 3, a + 2);
                (faces[at + 6], faces[at + 7], faces[at + 8], faces[at + 9], faces[at + 10], faces[at + 11]) = (b, b + 2, b + 1, b + 1, b + 2, b + 3);
            }

            _mesh = new Mesh { name = "Pennant" };
            _mesh.MarkDynamic();
            Bend(0f, Vector3.back);
            _mesh.vertices = _points;
            _mesh.colors = colors;
            _mesh.triangles = faces;
            _mesh.RecalculateNormals();
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (_long * 2.4f));
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        void OnDestroy() => Destroy(_mesh);

        void LateUpdate()
        {
            float wind = _wagon.IsThrough ? 0f : _wagon.Gale.Wind;
            _wind = Mathf.MoveTowards(_wind, wind, Time.deltaTime * 2.5f);
            _beat += Time.deltaTime * Mathf.Lerp(1.6f, 19f, _wind);
            _wagon.Gale.Nearest(transform.position, out _, out Vector3 way);
            Bend(_wind, transform.InverseTransformDirection(-way));
            _mesh.vertices = _points;
            _mesh.RecalculateNormals();
        }

        void Bend(float wind, Vector3 down)
        {
            // Each piece hangs less than the last one the harder it blows, and a wave runs along it.
            Vector3 at = Vector3.zero;
            Vector3 aside = Vector3.Cross(Vector3.up, down).normalized;
            float lift = Mathf.Lerp(4f, 88f, Mathf.Sqrt(wind)) * Mathf.Deg2Rad;
            int sheet = (Parts + 1) * 2;
            for (int i = 0; i <= Parts; i++)
            {
                float u = i / (float)Parts;
                float wave = Mathf.Sin(_beat - u * 7f) * u;
                float angle = lift + wave * Mathf.Lerp(0.05f, 0.4f, wind);
                Vector3 along = down * Mathf.Sin(angle) + Vector3.down * Mathf.Cos(angle);
                Vector3 across = Vector3.Cross(along, aside).normalized;
                float half = _wide * 0.5f * Mathf.Lerp(1f, 0.55f, u);
                Vector3 sway = aside * (wave * Mathf.Lerp(0.05f, 0.24f, wind));
                _points[i * 2] = _points[sheet + i * 2] = at + across * half + sway;
                _points[i * 2 + 1] = _points[sheet + i * 2 + 1] = at - across * half + sway;
                at += along * (_long / Parts);
            }
        }
    }
}
