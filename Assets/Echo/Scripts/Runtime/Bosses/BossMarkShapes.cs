using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>One shared visual language on every boss body: shielded/armoured vs open weak spot.</summary>
    public enum BodyZoneKind
    {
        Shielded,
        Open,
    }

    /// <summary>
    /// Procedural 2D silhouettes for boss body marks so open and shielded zones read cleanly by shape even in a still
    /// greyscale frame (never colour-only, never 4-pointed parry/laser stars, never ground marks per D49).
    /// </summary>
    public static class BossMarkShapes
    {
        static Mesh _hexShield;
        static Mesh _shieldRib;
        static Mesh _openAperture;
        static Mesh _openCore;

        /// <summary>Solid closed regular hexagon (the outer silhouette of a shielded/armoured zone).</summary>
        public static Mesh HexShieldMesh()
        {
            if (_hexShield != null)
            {
                return _hexShield;
            }

            const int sides = 6;
            var vertices = new Vector3[sides + 1];
            var triangles = new int[sides * 6];
            for (int i = 0; i < sides; i++)
            {
                float angle = (i * 60f + 30f) * Mathf.Deg2Rad;
                vertices[i + 1] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                int next = (i + 1) % sides + 1;
                int k = i * 6;
                triangles[k] = 0;
                triangles[k + 1] = i + 1;
                triangles[k + 2] = next;
                triangles[k + 3] = 0;
                triangles[k + 4] = next;
                triangles[k + 5] = i + 1;
            }

            _hexShield = Build("BossHexShield", vertices, triangles);
            return _hexShield;
        }

        /// <summary>Raised vertical lock bar + chevron rib across a shielded hex, unmistakably closed/armoured.</summary>
        public static Mesh ShieldRibMesh()
        {
            if (_shieldRib != null)
            {
                return _shieldRib;
            }

            var verts = new List<Vector3>();
            var tris = new List<int>();
            // Vertical iron bar down the middle.
            AddQuad(verts, tris, new Vector3(-0.11f, -0.66f, 0f), new Vector3(0.11f, -0.66f, 0f),
                new Vector3(0.11f, 0.66f, 0f), new Vector3(-0.11f, 0.66f, 0f));
            // Upper horizontal cross-brace.
            AddQuad(verts, tris, new Vector3(-0.56f, 0.14f, 0f), new Vector3(0.56f, 0.14f, 0f),
                new Vector3(0.56f, 0.34f, 0f), new Vector3(-0.56f, 0.34f, 0f));
            _shieldRib = Build("BossShieldRib", verts.ToArray(), tris.ToArray());
            return _shieldRib;
        }

        /// <summary>Four separated inward-pointing corner brackets forming an open hollow diamond target.</summary>
        public static Mesh OpenApertureMesh()
        {
            if (_openAperture != null)
            {
                return _openAperture;
            }

            var verts = new List<Vector3>();
            var tris = new List<int>();
            const float outer = 1.0f;
            const float inner = 0.72f;
            const float span = 0.44f;

            // Four brackets at top, right, bottom, left — each rotated 90 degrees around Z.
            for (int c = 0; c < 4; c++)
            {
                Quaternion rot = Quaternion.Euler(0f, 0f, c * 90f);
                // Left arm of the corner chevron.
                AddQuad(verts, tris,
                    rot * new Vector3(0f, outer, 0f),
                    rot * new Vector3(-span, outer - span, 0f),
                    rot * new Vector3(-span + (outer - inner) * 0.7f, inner - span + (outer - inner) * 0.7f, 0f),
                    rot * new Vector3(0f, inner, 0f));
                // Right arm of the corner chevron.
                AddQuad(verts, tris,
                    rot * new Vector3(0f, outer, 0f),
                    rot * new Vector3(0f, inner, 0f),
                    rot * new Vector3(span - (outer - inner) * 0.7f, inner - span + (outer - inner) * 0.7f, 0f),
                    rot * new Vector3(span, outer - span, 0f));
            }

            _openAperture = Build("BossOpenAperture", verts.ToArray(), tris.ToArray());
            return _openAperture;
        }

        /// <summary>Small diamond heart inside the open aperture.</summary>
        public static Mesh OpenCoreMesh()
        {
            if (_openCore != null)
            {
                return _openCore;
            }

            var verts = new List<Vector3>();
            var tris = new List<int>();
            AddQuad(verts, tris,
                new Vector3(0f, 1f, 0f),
                new Vector3(1f, 0f, 0f),
                new Vector3(0f, -1f, 0f),
                new Vector3(-1f, 0f, 0f));
            _openCore = Build("BossOpenCore", verts.ToArray(), tris.ToArray());
            return _openCore;
        }

        static void AddQuad(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int i = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            verts.Add(d);
            // Two-sided so marks read from every camera angle.
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 1);
            tris.Add(i); tris.Add(i + 3); tris.Add(i + 2);
        }

        static Mesh Build(string name, Vector3[] vertices, int[] triangles)
        {
            var mesh = new Mesh
            {
                name = name,
                vertices = vertices,
                triangles = triangles,
                hideFlags = HideFlags.DontSave,
            };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
