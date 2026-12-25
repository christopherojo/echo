using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Bosses
{
    /// <summary>
    /// The shapes the Lantern Keeper's light takes (Echo/KeeperLight): lines that always face the camera, halos, the long volume of a beam,
    /// and the outline of somebody. Meshes are made once.
    /// </summary>
    public static class KeeperLight
    {
        public static readonly Color Violet = new Color(0.55f, 0.27f, 1f), Pale = new Color(0.93f, 0.87f, 1f), Warm = new Color(1f, 0.6f, 0.2f), WarmPale = new Color(1f, 0.93f, 0.75f);

        static readonly int ColorId = Shader.PropertyToID("_Color"), CoreId = Shader.PropertyToID("_Core"), StrengthId = Shader.PropertyToID("_Strength"), ShapeId = Shader.PropertyToID("_Shape"),
            HeartId = Shader.PropertyToID("_Heart"), DustId = Shader.PropertyToID("_Dust"), CoverId = Shader.PropertyToID("_Cover"), EndsId = Shader.PropertyToID("_Ends"), CullId = Shader.PropertyToID("_Cull");

        static Mesh _quad, _beam, _figure;

        /// <summary>A material of its own: the shape is part of it.</summary>
        public static Material Made(Material from, int shape, float heart, float dust, float cover, float ends = 0.12f)
        {
            var made = new Material(from) { hideFlags = HideFlags.DontSave };
            made.SetFloat(ShapeId, shape);
            made.SetFloat(HeartId, heart);
            made.SetFloat(DustId, dust);
            made.SetFloat(CoverId, cover);
            made.SetFloat(EndsId, ends);
            // A volume is seen from above and through its open end: its lower side lies where it strikes.
            made.SetFloat(CullId, shape == 3 ? (float)CullMode.Back : (float)CullMode.Off);
            return made;
        }

        /// <param name="strength">0 none, 1 its full light, above that it glares.</param>
        public static void Shine(Renderer renderer, MaterialPropertyBlock block, Color light, Color heart, float strength)
        {
            bool on = strength > 0.004f;
            if (renderer.enabled != on)
            {
                renderer.enabled = on;
            }

            if (!on)
            {
                return;
            }

            block.Clear();
            block.SetColor(ColorId, light);
            block.SetColor(CoreId, heart * 1.5f);
            block.SetFloat(StrengthId, strength);
            renderer.SetPropertyBlock(block);
        }

        public static LineRenderer Line(Transform parent, string name, Material material, float width, params Keyframe[] shape)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(parent, false);
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.widthMultiplier = width;
            line.widthCurve = shape.Length > 0 ? new AnimationCurve(shape) : AnimationCurve.Constant(0f, 1f, 1f);
            line.numCornerVertices = 3;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.positionCount = 0;
            return line;
        }

        /// <summary>A round soft light a metre across that faces the camera (<see cref="FaceCamera"/>).</summary>
        public static MeshRenderer Halo(Transform parent, string name, Material material) => Shape(parent, name, material, Quad);

        public static MeshRenderer Shape(Transform parent, string name, Material material, Mesh mesh)
        {
            var shape = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            shape.transform.SetParent(parent, false);
            shape.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = shape.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        /// <param name="nearer">So much toward the camera, so that the thing itself doesn't cut through its light (m).</param>
        public static void FaceCamera(Transform halo, Vector3 at, float size, float nearer = 0.35f)
        {
            Camera view = Camera.main;
            Quaternion facing = view != null ? view.transform.rotation : Quaternion.identity;
            Vector3 toView = view != null ? (view.transform.position - at).normalized * nearer : Vector3.zero;
            halo.SetPositionAndRotation(at + toView, facing);
            halo.localScale = Vector3.one * size;
        }

        static Mesh Quad => _quad != null ? _quad : _quad = Finished("Halo", new List<Vector3> { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) },
            new List<Vector2> { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, new List<int> { 0, 2, 1, 0, 3, 2 });

        /// <summary>
        /// A beam a metre long toward +z, from a lantern at the height of 1: narrow there, soon as wide as 1 and from a hand's breadth above the
        /// floor to over a head. Scale x is its width, z its length; y stays 1.
        /// </summary>
        public static Mesh Beam
        {
            get
            {
                if (_beam != null)
                {
                    return _beam;
                }

                const int around = 20;
                // Over a head all the way; its lower side comes down from the lantern to a hand's breadth above the floor.
                (float along, float wide, float middle, float high)[] rings = Array.ConvertAll(new[] { 0f, 0.1f, 0.2f, 0.3f, 0.42f, 0.55f, 0.7f, 0.85f, 1f, 2f, 3.2f, 4.2f }, step =>
                {
                    float near = Mathf.Max(0f, 1f - step) * Mathf.Max(0f, 1f - step), low = 0.1f + 2.32f * near, wide = 1f - 0.84f * near + 0.02f * Mathf.Max(0f, step - 1f);
                    return (step * 0.238f, wide, (2.6f + low) * 0.5f, (2.6f - low) * 0.5f);
                });
                var vertices = new List<Vector3>();
                var uvs = new List<Vector2>();
                var triangles = new List<int>();
                for (int r = 0; r < rings.Length; r++)
                {
                    for (int i = 0; i <= around; i++)
                    {
                        float turn = i * Mathf.PI * 2f / around;
                        vertices.Add(new Vector3(Mathf.Cos(turn) * rings[r].wide * 0.5f, rings[r].middle + Mathf.Sin(turn) * rings[r].high, rings[r].along));
                        uvs.Add(new Vector2(rings[r].along, i / (float)around));
                        if (r > 0 && i > 0)
                        {
                            int b = vertices.Count - 1, a = b - 1, d = b - around - 1, c = d - 1;
                            triangles.AddRange(new[] { a, c, b, b, c, d });
                        }
                    }
                }

                return _beam = Finished("Beam", vertices, uvs, triangles);
            }
        }

        /// <summary>
        /// Somebody, 1.6 m tall, in something long: head, shoulders, one arm a little away from the body. No face, and nothing that says who.
        /// </summary>
        public static Mesh Figure
        {
            get
            {
                if (_figure != null)
                {
                    return _figure;
                }

                var vertices = new List<Vector3>();
                var uvs = new List<Vector2>();
                var triangles = new List<int>();
                // Height, half width, half depth, and how far to the side and ahead that part of them is.
                Lathe(new[]
                {
                    new Vector3(0.02f, 0.27f, 0.23f), new Vector3(0.1f, 0.285f, 0.24f), new Vector3(0.35f, 0.24f, 0.2f), new Vector3(0.62f, 0.2f, 0.165f), new Vector3(0.86f, 0.165f, 0.135f), new Vector3(1.0f, 0.165f, 0.125f),
                    new Vector3(1.14f, 0.2f, 0.13f), new Vector3(1.24f, 0.215f, 0.12f), new Vector3(1.3f, 0.17f, 0.1f), new Vector3(1.335f, 0.09f, 0.075f), new Vector3(1.36f, 0.06f, 0.062f), new Vector3(1.4f, 0.062f, 0.068f),
                }, Vector3.zero, Vector3.zero);
                Lathe(new[]
                {
                    new Vector3(1.37f, 0.02f, 0.02f), new Vector3(1.385f, 0.062f, 0.066f), new Vector3(1.42f, 0.09f, 0.1f), new Vector3(1.48f, 0.108f, 0.122f), new Vector3(1.54f, 0.102f, 0.114f), new Vector3(1.585f, 0.066f, 0.074f),
                    new Vector3(1.6f, 0.01f, 0.01f),
                }, Vector3.zero, new Vector3(0f, 0f, 0.012f));
                Lathe(new[] { new Vector3(0.74f, 0.012f, 0.012f), new Vector3(0.78f, 0.034f, 0.03f), new Vector3(0.95f, 0.044f, 0.042f), new Vector3(1.12f, 0.055f, 0.05f), new Vector3(1.25f, 0.03f, 0.03f) },
                    new Vector3(0.29f, 0f, 0.09f), new Vector3(0.19f, 0f, 0f));
                Lathe(new[] { new Vector3(0.7f, 0.012f, 0.012f), new Vector3(0.74f, 0.034f, 0.03f), new Vector3(0.93f, 0.044f, 0.042f), new Vector3(1.12f, 0.055f, 0.05f), new Vector3(1.25f, 0.03f, 0.03f) },
                    new Vector3(-0.235f, 0f, 0.03f), new Vector3(-0.19f, 0f, 0f));
                return _figure = Finished("Somebody", vertices, uvs, triangles);

                void Lathe(Vector3[] rings, Vector3 low, Vector3 high)
                {
                    const int around = 22;
                    for (int r = 0; r < rings.Length; r++)
                    {
                        Vector3 middle = Vector3.Lerp(low, high, r / (rings.Length - 1f));
                        for (int i = 0; i <= around; i++)
                        {
                            float turn = i * Mathf.PI * 2f / around;
                            vertices.Add(new Vector3(middle.x + Mathf.Cos(turn) * rings[r].y, rings[r].x, middle.z + Mathf.Sin(turn) * rings[r].z));
                            uvs.Add(new Vector2(rings[r].x / 1.6f, i / (float)around));
                            if (r > 0 && i > 0)
                            {
                                int b = vertices.Count - 1, a = b - 1, d = b - around - 1, c = d - 1;
                                triangles.AddRange(new[] { a, b, c, b, d, c });
                            }
                        }
                    }
                }
            }
        }

        static Mesh Finished(string name, List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(vertices.ConvertAll(_ => Color.white));
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
