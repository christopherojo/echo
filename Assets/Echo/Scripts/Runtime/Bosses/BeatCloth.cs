using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Banners and pennants that jump on every beat of a drum, and hang almost still without one: the beat for eyes. One mesh for all of them;
    /// its UVs say how loose each point is (x: 0 where the cloth is tied, 1 at its end) and which cloth it belongs to (y: a phase).
    /// </summary>
    public sealed class BeatCloth : MonoBehaviour
    {
        [SerializeField] MeshFilter _filter;

        [Tooltip("Where the loose end goes at the height of a jump (m).")]
        [SerializeField] Vector3 _jump = new Vector3(0f, 1.1f, -1.3f);

        [Tooltip("How far the wind moves it (m).")]
        [Min(0f)] [SerializeField] float _wind = 0.09f;

        [Tooltip("The jump runs down the cloth in this time (s).")]
        [Min(0f)] [SerializeField] float _runs = 0.09f;

        // How fast a jump dies away, and how fast it swings back (per second).
        const float Dies = 5f, Swings = 11f;

        Mesh _mesh;
        Vector3[] _rest, _now;
        Vector2[] _ties;
        float _since = 99f, _strength;

        /// <summary>How far the end of a cloth is thrown out just now (share of a full jump), for tests.</summary>
        public float Thrown => At(_since) * _strength;

        void Awake()
        {
            _mesh = _filter.mesh;
            _mesh.MarkDynamic();
            _rest = _mesh.vertices;
            _ties = _mesh.uv;
            _now = new Vector3[_rest.Length];
        }

        void OnDestroy() => Destroy(_mesh);

        /// <summary>The drum is struck.</summary>
        public void Kick(float strength)
        {
            _since = 0f;
            _strength = strength;
        }

        static float At(float since) => since <= 0f ? 0f : Mathf.Exp(-Dies * since) * Mathf.Sin(Swings * since) * 1.6f;

        void LateUpdate()
        {
            _since += Time.deltaTime;
            Vector3 jump = _filter.transform.InverseTransformVector(_jump) * _strength, wind = _filter.transform.InverseTransformVector(new Vector3(0.4f, 0f, 1f)) * _wind;
            float time = Time.time;
            for (int i = 0; i < _rest.Length; i++)
            {
                float loose = _ties[i].x, phase = _ties[i].y * Mathf.PI * 2f;
                float thrown = At(_since - loose * _runs) * loose * loose;
                float sways = loose * Mathf.Sin(time * 1.7f + phase + loose * 3f);
                _now[i] = _rest[i] + jump * thrown + wind * sways;
            }

            _mesh.vertices = _now;
        }
    }
}
