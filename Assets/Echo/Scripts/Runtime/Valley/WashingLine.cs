using UnityEngine;

namespace Echo.Valley
{
    /// <summary>The line and all that hangs on it: it lies in the grass (<see cref="FallenLine"/>) until its pole lifts it.</summary>
    public sealed class WashingLine : MonoBehaviour
    {
        /// <summary>The ground is looked for this often along it (m).</summary>
        const float GroundStep = 0.5f;

        static readonly RaycastHit[] Under = new RaycastHit[12];

        [Tooltip("Where along it somebody holds it, and how high (from its nails, m).")]
        [SerializeField] float _hand = -3.4f;
        [SerializeField] float _held = -2.62f;

        [Tooltip("How far under its nails the ground is (m).")]
        [SerializeField, Min(1f)] float _height = 4.6f;

        sealed class Part
        {
            public Mesh Mesh;
            public Renderer Seen;
            public Matrix4x4 Back;
            public Vector3[] Whole, Now;
        }

        Part[] _parts;
        float[] _ground;
        FallenLine _line;
        float _shown = -1f;

        void Awake()
        {
            _line = new FallenLine(_hand, _held, -_height);
            MeshFilter[] filters = GetComponentsInChildren<MeshFilter>();
            _parts = new Part[filters.Length];
            for (int i = 0; i < filters.Length; i++)
            {
                Mesh mesh = filters[i].mesh; // its own copy
                mesh.MarkDynamic();
                Matrix4x4 to = transform.worldToLocalMatrix * filters[i].transform.localToWorldMatrix;
                Vector3[] points = mesh.vertices;
                _parts[i] = new Part { Mesh = mesh, Seen = filters[i].GetComponent<Renderer>(), Back = to.inverse, Whole = points, Now = new Vector3[points.Length] };
                for (int k = 0; k < points.Length; k++)
                {
                    points[k] = to.MultiplyPoint3x4(points[k]);
                }
            }
        }

        void OnDestroy()
        {
            foreach (Part part in _parts)
            {
                Destroy(part.Mesh);
            }
        }

        /// <param name="broken">1: it lies in the grass. 0: it hangs as it should.</param>
        public void Show(float broken)
        {
            if (broken <= 0f && _shown == 0f)
            {
                return;
            }

            _ground ??= Ground();
            foreach (Part part in _parts)
            {
                if (_shown >= 0f && broken == _shown && !part.Seen.isVisible)
                {
                    continue;
                }

                for (int i = 0; i < part.Whole.Length; i++)
                {
                    Vector3 at = part.Whole[i];
                    float below = FallenLine.Whole(at.x) - at.y;
                    at = _line.Hang(at, broken, GroundAt(at.x));

                    // What still hangs stirs a little; what lies there doesn't.
                    at.z += broken * Mathf.Clamp01(at.y + _height - 0.2f) * below * 0.09f * Mathf.Sin(Time.time * 1.5f + at.x * 0.7f);
                    part.Now[i] = part.Back.MultiplyPoint3x4(at);
                }

                part.Mesh.vertices = part.Now;
                part.Mesh.RecalculateNormals();
                part.Mesh.RecalculateBounds();
            }

            _shown = Mathf.Max(0f, broken);
        }

        float GroundAt(float x)
        {
            float at = Mathf.Clamp((x + FallenLine.Half) / GroundStep, 0f, _ground.Length - 1.001f);
            int i = (int)at;
            return Mathf.Lerp(_ground[i], _ground[i + 1], at - i);
        }

        float[] Ground()
        {
            var ground = new float[(int)(2f * FallenLine.Half / GroundStep) + 1];
            for (int i = 0; i < ground.Length; i++)
            {
                Vector3 from = transform.TransformPoint(new Vector3(i * GroundStep - FallenLine.Half, 0f, 0f));
                float best = float.NegativeInfinity;
                int count = Physics.RaycastNonAlloc(from, Vector3.down, Under, _height + 2f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
                for (int k = 0; k < count; k++)
                {
                    if (!(Under[k].collider is CharacterController) && Under[k].distance > _height * 0.75f)
                    {
                        best = Mathf.Max(best, -Under[k].distance);
                    }
                }

                ground[i] = best > float.NegativeInfinity ? best : -_height;
            }

            return ground;
        }
    }
}
