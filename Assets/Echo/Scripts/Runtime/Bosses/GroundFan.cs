using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>A flat fan on the ground, facing up: the area a kick or a sweep covers.</summary>
    public static class GroundFan
    {
        const int Steps = 16;

        /// <param name="from">Degrees from +Z, right is positive.</param>
        /// <param name="rim">Width of a border all round (m), as a second submesh with its own material. 0 for none.</param>
        public static Mesh Create(float radius, float from, float to, float rim = 0f)
        {
            var vertices = new List<Vector3> { Vector3.zero };
            var fill = new List<int>();
            for (int i = 0; i <= Steps; i++)
            {
                vertices.Add(Toward(Mathf.Lerp(Mathf.Min(from, to), Mathf.Max(from, to), i / (float)Steps)) * radius);
            }

            for (int i = 1; i <= Steps; i++)
            {
                fill.AddRange(new[] { 0, i, i + 1 });
            }

            var mesh = new Mesh { name = "Ground Fan" };
            if (rim > 0f)
            {
                // Lying on the fill: a little higher, so the two don't flicker.
                Vector3 up = Vector3.up * 0.01f;
                var border = new List<int>();
                for (int i = 1; i <= Steps; i++)
                {
                    Quad(vertices, border, vertices[i] * (1f - rim / radius) + up, vertices[i] + up, vertices[i + 1] + up, vertices[i + 1] * (1f - rim / radius) + up);
                }

                Vector3 left = Toward(Mathf.Min(from, to)) * radius, right = Toward(Mathf.Max(from, to)) * radius;
                Vector3 inLeft = Vector3.Cross(Vector3.up, left).normalized * rim, inRight = Vector3.Cross(right, Vector3.up).normalized * rim;
                Quad(vertices, border, up, left + up, left + inLeft + up, inLeft + up);
                Quad(vertices, border, inRight + up, right + inRight + up, right + up, up);
                mesh.SetVertices(vertices);
                mesh.subMeshCount = 2;
                mesh.SetTriangles(border, 1);
            }

            mesh.SetVertices(vertices);
            mesh.SetTriangles(fill, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Vector3 Toward(float degrees) => new Vector3(Mathf.Sin(degrees * Mathf.Deg2Rad), 0f, Mathf.Cos(degrees * Mathf.Deg2Rad));

        /// <summary>Corners clockwise as seen from above.</summary>
        static void Quad(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int n = vertices.Count;
            vertices.AddRange(new[] { a, b, c, d });
            triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
        }
    }
}
