using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>A twisted cable drawn along any line, thick enough to be seen from the high camera. Its strands stay where they are on it as it is let out.</summary>
    public sealed class WrightCable
    {
        const int Sides = 8;

        // A ring of corners every so far along it (m), and never more of them than this.
        const float Every = 0.13f;
        const int Most = 260;

        static readonly Color Dark = new Color(0.075f, 0.066f, 0.10f), Plain = new Color(0.24f, 0.21f, 0.28f), Bright = new Color(0.50f, 0.48f, 0.55f);

        readonly GameObject _holder;
        readonly MeshRenderer _renderer;
        readonly Mesh _mesh;
        readonly float _radius;
        readonly List<Vector3> _corners = new List<Vector3>(), _normals = new List<Vector3>();
        readonly List<Color> _colors = new List<Color>();
        readonly List<int> _faces = new List<int>();
        readonly List<Vector3> _rings = new List<Vector3>();

        public WrightCable(Transform owner, string name, Material material, float radius)
        {
            _radius = radius;
            _holder = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            _holder.transform.SetParent(owner, false);
            _mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            _mesh.MarkDynamic();
            _holder.GetComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = _holder.GetComponent<MeshRenderer>();
            _renderer.sharedMaterial = material;
            _renderer.enabled = false;
        }

        public bool IsShown => _renderer != null && _renderer.enabled;

        public void Hide() => _renderer.enabled = false;

        public void Destroy()
        {
            Object.Destroy(_mesh);
            if (_holder != null)
            {
                Object.Destroy(_holder);
            }
        }

        /// <param name="line">Through these places, in the world. Its strands are counted from the first.</param>
        public void Show(IReadOnlyList<Vector3> line)
        {
            Space(line);
            if (_rings.Count < 2)
            {
                Hide();
                return;
            }

            _holder.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            _corners.Clear();
            _normals.Clear();
            _colors.Clear();
            _faces.Clear();
            Vector3 up = Vector3.up;
            for (int i = 0; i < _rings.Count; i++)
            {
                Vector3 along = _rings[Mathf.Min(i + 1, _rings.Count - 1)] - _rings[Mathf.Max(i - 1, 0)];
                along = along.sqrMagnitude > 1e-8f ? along.normalized : Vector3.forward;
                // Carried on from ring to ring, or it would wring itself where the line turns steep.
                up = Vector3.ProjectOnPlane(up, along);
                up = up.sqrMagnitude > 1e-4f ? up.normalized : Vector3.ProjectOnPlane(Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.right, along).normalized;
                Vector3 side = Vector3.Cross(up, along);
                for (int k = 0; k < Sides; k++)
                {
                    float turn = k * Mathf.PI * 2f / Sides;
                    Vector3 way = side * Mathf.Cos(turn) + up * Mathf.Sin(turn);
                    int strand = (k + i) % 4;
                    _corners.Add(_rings[i] + way * (_radius * (strand == 0 ? 0.8f : 1.06f)));
                    _normals.Add(way);
                    _colors.Add(strand == 0 ? Dark : strand == 2 ? Bright : Plain);
                    if (i > 0)
                    {
                        int a = (i - 1) * Sides + k, b = (i - 1) * Sides + (k + 1) % Sides, c = i * Sides + k, d = i * Sides + (k + 1) % Sides;
                        _faces.Add(a);
                        _faces.Add(b);
                        _faces.Add(c);
                        _faces.Add(c);
                        _faces.Add(b);
                        _faces.Add(d);
                    }
                }
            }

            _mesh.Clear();
            _mesh.SetVertices(_corners);
            _mesh.SetNormals(_normals);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_faces, 0);
            _mesh.RecalculateBounds();
            _renderer.enabled = true;
        }

        /// <summary>The same line with a place every so far along it.</summary>
        void Space(IReadOnlyList<Vector3> line)
        {
            _rings.Clear();
            if (line.Count < 2)
            {
                return;
            }

            _rings.Add(line[0]);
            float owed = Every;
            for (int i = 1; i < line.Count && _rings.Count < Most; i++)
            {
                Vector3 from = line[i - 1], way = line[i] - from;
                float length = way.magnitude, at = owed;
                for (; at < length && _rings.Count < Most; at += Every)
                {
                    _rings.Add(from + way * (at / length));
                }

                owed = at - length;
            }

            _rings.Add(line[line.Count - 1]);
        }
    }
}
