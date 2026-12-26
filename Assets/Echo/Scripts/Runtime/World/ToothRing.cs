using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.World
{
    /// <summary>
    /// How far something is, shown on the thing itself: a ring of brass teeth round it. One after the other they come up out of
    /// the ground, alight, and sink again if the work runs back.
    /// </summary>
    public sealed class ToothRing
    {
        // Every tooth has four sides and a top, each with its own corners so that its edges stay sharp.
        const int Corners = 20;

        // Share of a tooth's width that is left at its top.
        const float Taper = 0.72f;

        static readonly Vector3[] Box =
        {
            new Vector3(-1f, 0f, -1f), new Vector3(-1f, 1f, -1f), new Vector3(1f, 1f, -1f), new Vector3(1f, 0f, -1f),
            new Vector3(1f, 0f, 1f), new Vector3(1f, 1f, 1f), new Vector3(-1f, 1f, 1f), new Vector3(-1f, 0f, 1f),
            new Vector3(-1f, 0f, 1f), new Vector3(-1f, 1f, 1f), new Vector3(-1f, 1f, -1f), new Vector3(-1f, 0f, -1f),
            new Vector3(1f, 0f, -1f), new Vector3(1f, 1f, -1f), new Vector3(1f, 1f, 1f), new Vector3(1f, 0f, 1f),
            new Vector3(-1f, 1f, -1f), new Vector3(-1f, 1f, 1f), new Vector3(1f, 1f, 1f), new Vector3(1f, 1f, -1f),
        };

        readonly GameObject _object;
        readonly Mesh _mesh;
        readonly Vector3[] _points;
        readonly float _radius;
        readonly Vector3 _size;
        readonly float _low;
        float _shown = -1f;
        int _lit = -1;

        /// <param name="parent">Its middle, on the ground.</param>
        /// <param name="size">A tooth's width, its height once it is up, and its depth (m).</param>
        /// <param name="low">How much of it shows before that (m).</param>
        public ToothRing(Transform parent, int teeth, float radius, Vector3 size, float low, Material dark, Material lit)
        {
            Teeth = teeth;
            _radius = radius;
            _size = size;
            _low = low;
            _points = new Vector3[teeth * Corners];
            _mesh = new Mesh { name = "Teeth" };
            _mesh.MarkDynamic();
            _object = new GameObject("Teeth", typeof(MeshFilter), typeof(MeshRenderer));
            _object.transform.SetParent(parent, false);
            _object.GetComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = _object.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { dark, lit };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            Show(0f);
        }

        public int Teeth { get; }

        /// <param name="up">So many of them are up; the part of one is a tooth on its way.</param>
        public void Show(float up)
        {
            up = Mathf.Clamp(up, 0f, Teeth);
            if (Mathf.Abs(up - _shown) < 0.002f)
            {
                return;
            }

            _shown = up;
            for (int tooth = 0; tooth < Teeth; tooth++)
            {
                // Like a clock: from the far side round to the right.
                Quaternion turn = Quaternion.Euler(0f, 360f * tooth / Teeth, 0f);
                float high = Mathf.Lerp(_low, _size.y, Mathf.Clamp01(up - tooth));
                for (int i = 0; i < Corners; i++)
                {
                    Vector3 corner = Box[i];
                    float narrow = corner.y > 0f ? Taper : 1f;
                    _points[tooth * Corners + i] = turn * new Vector3(corner.x * _size.x * 0.5f * narrow, corner.y * high, _radius + corner.z * _size.z * 0.5f * narrow);
                }
            }

            _mesh.vertices = _points;
            int lit = Mathf.CeilToInt(up - 0.01f);
            if (lit != _lit)
            {
                _lit = lit;
                _mesh.subMeshCount = 2;
                _mesh.SetTriangles(Faces(lit, Teeth), 0);
                _mesh.SetTriangles(Faces(0, lit), 1);
            }

            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
        }

        static List<int> Faces(int from, int to)
        {
            var faces = new List<int>();
            for (int first = from * Corners; first < to * Corners; first += 4)
            {
                faces.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }

            return faces;
        }

        public void Destroy()
        {
            Object.Destroy(_mesh);
            Object.Destroy(_object);
        }
    }
}
