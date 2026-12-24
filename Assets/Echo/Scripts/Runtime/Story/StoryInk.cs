using UnityEngine;
using UnityEngine.UI;

namespace Echo.Story
{
    /// <summary>
    /// The border of a panel as a hand draws it: a band in the paper's colour over the picture's edge and a thin bone line
    /// inside it that swells and thins. Built with soft edges of its own, so it stays smooth without anti-aliasing.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class StoryInk : MaskableGraphic
    {
        const int Steps = 26;
        const float Soft = 1.1f;

        static readonly Color Bone = new Color(0.93f, 0.88f, 0.8f);

        Vector2[] _shape = System.Array.Empty<Vector2>();
        Vector2[] _inward = System.Array.Empty<Vector2>();
        Rect _box;
        float _thick;
        float _seed;
        float _wipe = 1f;

        public void Init(Vector2[] shape, Rect box, float thick, Color paper, float seed, Material material)
        {
            _shape = shape;
            _box = box;
            _thick = thick;
            _seed = seed;
            color = paper;
            raycastTarget = false;
            this.material = material;
            _inward = new Vector2[shape.Length];
            for (int i = 0; i < shape.Length; i++)
            {
                // Where the corner goes when every edge moves in by one.
                Vector2 before = (shape[i] - shape[(i + shape.Length - 1) % shape.Length]).normalized;
                Vector2 after = (shape[(i + 1) % shape.Length] - shape[i]).normalized;
                var a = new Vector2(-before.y, before.x);
                var b = new Vector2(-after.y, after.x);
                _inward[i] = (a + b) / Mathf.Max(0.25f, 1f + Vector2.Dot(a, b));
            }

            SetAllDirty();
        }

        public void Set(float alpha, float wipe)
        {
            Color paper = color;
            if (Mathf.Approximately(paper.a, alpha) && Mathf.Approximately(_wipe, wipe))
            {
                return;
            }

            paper.a = alpha;
            color = paper;
            _wipe = wipe;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_shape.Length < 3 || _thick <= 0f || color.a <= 0f)
            {
                return;
            }

            Color paper = color;
            Color bone = Bone;
            bone.a = color.a * 0.92f;
            int rings = 0;
            for (int i = 0; i < _shape.Length; i++)
            {
                int next = (i + 1) % _shape.Length;
                for (int step = 0; step < Steps; step++)
                {
                    float t = (float)step / Steps;
                    Vector2 at = Vector2.Lerp(_shape[i], _shape[next], t);
                    Vector2 inward = Vector2.Lerp(_inward[i], _inward[next], t);
                    // The hand is steady, but it is a hand. Its shake dies at the corners, so the lines meet.
                    float calm = Mathf.Sin(t * Mathf.PI);
                    float run = t * 9f + i * 2.7f + _seed;
                    float shake = calm * (Mathf.Sin(run * 1.3f) * 0.8f + Mathf.Sin(run * 3.1f + 1f) * 0.45f);
                    float line = 1.5f + 0.75f * Mathf.Sin(run * 0.9f + _seed * 3f) * calm;
                    float inner = _thick + shake;
                    Ring(mesh, at, inward, -1f - Soft, -1f, inner, inner + Soft, paper);
                    Ring(mesh, at, inward, inner - Soft * 0.5f, inner + Soft * 0.5f, inner + Soft * 0.5f + line, inner + Soft * 1.5f + line, bone);
                    rings++;
                }
            }

            for (int i = 0; i < rings; i++)
            {
                int here = i * 8;
                int there = (i + 1) % rings * 8;
                for (int strip = 0; strip < 7; strip++)
                {
                    if (strip != 3)
                    {
                        mesh.AddTriangle(here + strip, there + strip, there + strip + 1);
                        mesh.AddTriangle(there + strip + 1, here + strip + 1, here + strip);
                    }
                }
            }
        }

        void Ring(VertexHelper mesh, Vector2 at, Vector2 inward, float a, float b, float c, float d, Color tint)
        {
            Color clear = tint;
            clear.a = 0f;
            Add(mesh, at + inward * a, clear);
            Add(mesh, at + inward * b, tint);
            Add(mesh, at + inward * c, tint);
            Add(mesh, at + inward * d, clear);
        }

        void Add(VertexHelper mesh, Vector2 at, Color tint)
        {
            var corner = UIVertex.simpleVert;
            corner.position = at;
            corner.color = tint;
            corner.uv1 = StoryCut.Ink(at, _box, _wipe, false);
            mesh.AddVert(corner);
        }
    }
}
