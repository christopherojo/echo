using System;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The light of one stroke, hanging in the air at the height of a chest: a bright line in a soft one, with light sinking out of it toward
    /// the floor, so that you see how high it hangs. It flares before it cuts. Any blade that touches it cuts it loose.
    /// </summary>
    public sealed class KeeperArcLight : MonoBehaviour, IHittable
    {
        enum State
        {
            Hangs,
            Cuts,
            GoesHome,
        }

        const float CutTime = 0.26f, HomeTime = 0.38f, ComesIn = 0.25f;

        LineRenderer _soft, _core;
        MeshRenderer _curtain;
        MaterialPropertyBlock _block;
        KeeperArc _arc;
        Func<int, HitInfo, bool> _cut;
        Vector3[] _points;
        Vector3[] _shown;
        Vector3 _middle;
        Transform _home;
        State _state;
        float _time;

        public int Number => _arc.Number;
        public bool IsFoe => false;
        public Vector3 Middle => _middle;

        /// <param name="cut">Told when a blade has touched it: number and blow.</param>
        public static KeeperArcLight Create(Transform parent, KeeperArc arc, Material line, Func<int, HitInfo, bool> cut)
        {
            var made = new GameObject("Arc " + arc.Number).AddComponent<KeeperArcLight>();
            made.transform.SetParent(parent, false);
            made.Fill(arc, line, cut);
            return made;
        }

        void Fill(KeeperArc arc, Material line, Func<int, HitInfo, bool> cut)
        {
            _arc = arc;
            _cut = cut;
            _block = new MaterialPropertyBlock();
            Vector3 from = transform.parent.position;
            _points = Array.ConvertAll(arc.Points, at => from + at);
            _shown = (Vector3[])_points.Clone();
            _middle = _points[_points.Length / 2];
            Keyframe[] thin = { new Keyframe(0f, 0.12f), new Keyframe(0.3f, 0.85f), new Keyframe(0.6f, 1f), new Keyframe(1f, 0.1f) };
            _soft = KeeperLight.Line(transform, "Soft", line, 0.85f, thin);
            _core = KeeperLight.Line(transform, "Core", line, 0.24f, thin);
            _core.sortingOrder = 1;
            _curtain = KeeperLight.Shape(transform, "Falling Light", line, Curtain());
            _curtain.transform.position = Vector3.zero;

            // Two plates are as good as the whole bow: a sword reaches a metre and a half.
            int half = _points.Length / 2;
            Plate(_points[0], _points[half]);
            Plate(_points[half], _points[_points.Length - 1]);
        }

        void OnDestroy()
        {
            if (_curtain != null)
            {
                Destroy(_curtain.GetComponent<MeshFilter>().sharedMesh);
            }
        }

        void Plate(Vector3 a, Vector3 b)
        {
            var plate = new GameObject("Plate").AddComponent<BoxCollider>();
            plate.isTrigger = true;
            plate.transform.SetParent(transform, false);
            Vector3 along = b - a;
            along.y = _arc.Upright ? along.y : 0f;
            plate.transform.SetPositionAndRotation((a + b) * 0.5f, Quaternion.LookRotation(along.sqrMagnitude > 0.001f ? along : Vector3.forward));
            plate.size = new Vector3(0.6f, 0.5f, along.magnitude);
        }

        /// <summary>A veil from the arc down, that is gone before it reaches the floor.</summary>
        Mesh Curtain()
        {
            int count = _points.Length;
            var vertices = new Vector3[count * 2];
            var uvs = new Vector2[count * 2];
            var colors = new Color[count * 2];
            var triangles = new int[(count - 1) * 6];
            float floor = transform.parent.position.y;
            for (int i = 0; i < count; i++)
            {
                float u = i / (count - 1f), fades = Mathf.Sin(u * Mathf.PI);
                vertices[i * 2] = _points[i];
                vertices[i * 2 + 1] = new Vector3(_points[i].x, Mathf.Max(floor + 0.25f, _points[i].y - 0.8f), _points[i].z);
                uvs[i * 2] = new Vector2(u, 0.5f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);
                colors[i * 2] = new Color(1f, 1f, 1f, 0.34f * fades);
                colors[i * 2 + 1] = new Color(1f, 1f, 1f, 0f);
                if (i > 0)
                {
                    int k = (i - 1) * 6, a = i * 2 - 2;
                    triangles[k] = a;
                    triangles[k + 1] = a + 1;
                    triangles[k + 2] = a + 2;
                    triangles[k + 3] = a + 2;
                    triangles[k + 4] = a + 1;
                    triangles[k + 5] = a + 3;
                }
            }

            var mesh = new Mesh { name = "Falling Light", vertices = vertices, uv = uvs, colors = colors, triangles = triangles, hideFlags = HideFlags.DontSave };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            if (_state == State.Hangs)
            {
                _cut(Number, hit);
            }

            return false;
        }

        /// <summary>It cuts once more, and is gone.</summary>
        public void Cut() => Leave(State.Cuts);

        /// <summary>Its light flies home into the lantern.</summary>
        public void GoHome(Transform lantern)
        {
            _home = lantern;
            Leave(State.GoesHome);
        }

        void Leave(State state)
        {
            if (_state != State.Hangs)
            {
                return;
            }

            _state = state;
            _time = 0f;
            foreach (Collider plate in GetComponentsInChildren<Collider>())
            {
                plate.enabled = false;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _time += dt;
            float strength, wide = 1f, falls = 1f;
            Color heart = KeeperLight.Pale;
            switch (_state)
            {
                case State.Cuts:
                    float gone = _time / CutTime;
                    strength = 2.6f * (1f - gone);
                    wide = 1.6f + gone * 1.4f;
                    heart = Color.white * 1.4f;
                    falls = 0f;
                    break;
                case State.GoesHome:
                    float t = _time / HomeTime;
                    strength = 1.3f * (1f - t * t * t);
                    wide = 1f - 0.7f * t;
                    falls = 1f - Mathf.Clamp01(t * 3f);
                    for (int i = 0; i < _points.Length; i++)
                    {
                        // The end nearest to it goes first.
                        float share = Mathf.Clamp01(t * 1.8f - 0.8f * i / _points.Length);
                        _shown[i] = Vector3.Lerp(_points[i], _home != null ? _home.position : _middle, share * share);
                    }

                    break;
                default:
                    float comes = Mathf.Clamp01(_time / ComesIn), flare = _arc.Flare;
                    float breath = 0.9f + 0.1f * Mathf.Sin(Time.time * 2.4f + Number * 1.7f);
                    strength = Mathf.Lerp(1.9f, 0.82f * breath, comes) + flare * 1.7f;
                    wide = 1f + flare * 0.7f + (1f - comes) * 0.4f;
                    heart = Color.Lerp(KeeperLight.Pale, Color.white * 1.3f, flare);
                    for (int i = 0; i < _points.Length; i++)
                    {
                        _shown[i] = _points[i] + Vector3.up * (0.035f * Mathf.Sin(Time.time * 1.5f + i * 0.45f + Number));
                    }

                    break;
            }

            if (_state != State.Hangs && _time >= (_state == State.Cuts ? CutTime : HomeTime))
            {
                Destroy(gameObject);
                return;
            }

            Lay(_soft, 0.85f * wide);
            Lay(_core, 0.24f * wide);
            KeeperLight.Shine(_soft, _block, KeeperLight.Violet, KeeperLight.Violet, strength * 0.85f);
            KeeperLight.Shine(_core, _block, KeeperLight.Pale, heart, strength);
            KeeperLight.Shine(_curtain, _block, KeeperLight.Violet, KeeperLight.Violet, strength * falls);
        }

        void Lay(LineRenderer line, float width)
        {
            line.positionCount = _shown.Length;
            line.SetPositions(_shown);
            line.widthMultiplier = width;
        }
    }
}
