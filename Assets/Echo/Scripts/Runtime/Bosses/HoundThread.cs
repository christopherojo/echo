using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// While one Hound gets the other up again its light runs across: three strands twisted into one thread from heart to heart, with
    /// knots of light that hurry along it, quicker the nearer the fallen one is to waking. When it is broken off the thread is torn.
    /// </summary>
    public sealed class HoundThread
    {
        const int Strands = 3, Points = 22, Knots = 4;

        // Widths and lengths in metres.
        const float Thick = 0.17f, Twist = 0.24f, Knot = 0.32f, Rise = 0.75f, Comes = 0.3f;
        static readonly int ColorId = Shader.PropertyToID("_BaseColor"), StrengthId = Shader.PropertyToID("_Strength");

        readonly LineRenderer[] _lines = new LineRenderer[Strands];
        readonly Transform[] _knots = new Transform[Knots];
        readonly Vector3[] _at = new Vector3[Points];
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        readonly GameObject _root;
        readonly Material _material;
        float _reach;
        float _run;

        public HoundThread(Transform owner)
        {
            _material = new Material(Shader.Find("Echo/Glow")) { name = "Thread", hideFlags = HideFlags.DontSave };
            _root = new GameObject("Thread Of Light");
            _root.transform.SetParent(owner, false);
            for (int i = 0; i < Strands; i++)
            {
                var line = new GameObject("Strand").AddComponent<LineRenderer>();
                line.transform.SetParent(_root.transform, false);
                line.useWorldSpace = true;
                line.sharedMaterial = _material;
                line.positionCount = Points;
                line.numCapVertices = 3;
                line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0.7f));
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                _lines[i] = line;
            }

            for (int i = 0; i < Knots; i++)
            {
                GameObject knot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(knot.GetComponent<Collider>());
                knot.name = "Knot";
                knot.transform.SetParent(_root.transform, false);
                Renderer shape = knot.GetComponent<Renderer>();
                shape.sharedMaterial = _material;
                shape.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _knots[i] = knot.transform;
            }

            _root.SetActive(false);
        }

        /// <summary>It reaches all the way across.</summary>
        public bool IsWhole => _root.activeSelf && _reach >= 1f;

        /// <summary>The middle of it, where it tears.</summary>
        public Vector3 Middle => _at[Points / 2];

        /// <param name="flows">One is getting the other up in this moment.</param>
        /// <param name="waking">How far the fallen one has come (0 to 1).</param>
        public void Tick(bool flows, Vector3 from, Vector3 to, float waking, Color light, float dt)
        {
            _reach = flows ? Mathf.MoveTowards(_reach, 1f, dt / Comes) : 0f;
            if (_root.activeSelf != flows)
            {
                _root.SetActive(flows);
                _run = 0f;
            }

            if (!flows)
            {
                return;
            }

            _run += dt * Mathf.Lerp(0.8f, 2.4f, waking);
            Vector3 way = to - from, side = Vector3.Cross(Vector3.up, way);
            side = side.sqrMagnitude > 0.001f ? side.normalized : Vector3.right;
            Vector3 Place(float t) => Vector3.Lerp(from, to, t) + Vector3.up * (Rise * 4f * t * (1f - t));
            for (int i = 0; i < Strands; i++)
            {
                for (int p = 0; p < Points; p++)
                {
                    float t = p / (Points - 1f) * _reach, angle = t * 9f - _run * 5f + i * Mathf.PI * 2f / Strands, wide = Twist * Mathf.Sin(t * Mathf.PI);
                    _at[p] = Place(t) + (side * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle)) * wide;
                }

                _lines[i].SetPositions(_at);
                _lines[i].widthMultiplier = Thick * Mathf.Lerp(0.8f, 1.35f, waking);
                Shine(_lines[i], i == 0 ? Color.Lerp(light, Color.white, 0.6f) : light, 2.6f);
            }

            for (int i = 0; i < Knots; i++)
            {
                float t = Mathf.Repeat(_run * 0.6f + (float)i / Knots, 1f);
                bool there = t < _reach;
                _knots[i].localScale = Vector3.one * (there ? Knot * Mathf.Lerp(0.8f, 1.3f, waking) * Mathf.Clamp01(Mathf.Min(t, 1f - t) * 8f) : 0f);
                _knots[i].position = Place(t);
                Shine(_knots[i].GetComponent<Renderer>(), Color.Lerp(light, Color.white, 0.75f), 3f);
            }
        }

        public void Dispose() => Object.Destroy(_material);

        void Shine(Renderer one, Color color, float strength)
        {
            _block.SetColor(ColorId, color);
            _block.SetFloat(StrengthId, strength);
            one.SetPropertyBlock(_block);
        }
    }
}
