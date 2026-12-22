using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// Draws <see cref="ContactDots"/>: a dark plum backing with three hollow rose rings in a row, each filled rose pink
    /// (#FF78AF) at its contact. It floats above the remembered guard, clear of the raised blade, and faces the camera.
    /// A lesson indicator, never a damage zone: it sits in the air, not on the floor.
    /// </summary>
    public sealed class DemoDots : MonoBehaviour
    {
        [SerializeField] Material _material;
        [SerializeField] float _spacing = 0.42f;
        [SerializeField] float _radius = 0.14f;
        [SerializeField] float _height = 1.05f;

        static readonly Color Rose = new Color(1f, 0.47f, 0.686f);
        static readonly Color Plum = new Color(0.2f, 0.1f, 0.17f);

        ContactDots _dots;
        Renderer _backing;
        Renderer[] _rings;
        Renderer[] _fills;
        Transform[] _dotRoots;
        MaterialPropertyBlock _block;
        Transform _follow;

        public ContactDots Dots => _dots;
        public bool Visible => _backing != null && _backing.enabled;

        /// <summary>Sets the contact frames (before the first <see cref="Present"/>).</summary>
        public void Configure(int[] contacts)
        {
            _dots = new ContactDots(contacts);
            Build(contacts.Length);
        }

        public void Begin(Transform follow)
        {
            _follow = follow;
            _dots?.Begin();
        }

        public void Clear()
        {
            _dots?.Clear();
            Draw();
        }

        /// <summary>Frame of the playing combo memory, or null when it isn't playing.</summary>
        public void Present(float deltaTime, float? frame)
        {
            if (_dots == null)
            {
                return;
            }

            _dots.Tick(deltaTime, frame);
            Draw();
        }

        void Build(int count)
        {
            _block = new MaterialPropertyBlock();
            Mesh disc = Disc(1f, 0f);
            Mesh ring = Disc(1f, 0.72f);
            float width = (count - 1) * _spacing + _radius * 3.2f;
            _backing = Part("Backing", transform, Bar(width, _radius * 3f), 0);
            _rings = new Renderer[count];
            _fills = new Renderer[count];
            _dotRoots = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                var root = new GameObject($"Dot {i + 1}").transform;
                root.SetParent(transform, false);
                root.localPosition = new Vector3((i - (count - 1) * 0.5f) * _spacing, 0f, -0.01f);
                _dotRoots[i] = root;
                _rings[i] = Part("Ring", root, ring, 2);
                _fills[i] = Part("Fill", root, disc, 1);
                _rings[i].transform.localScale = Vector3.one * _radius;
                _fills[i].transform.localScale = Vector3.one * (_radius * 0.72f);
            }
        }

        Renderer Part(string name, Transform parent, Mesh mesh, int order)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingOrder = order;
            return renderer;
        }

        void Draw()
        {
            if (_backing == null)
            {
                return;
            }

            float alpha = _dots.Alpha;
            bool show = alpha > 0f;
            _backing.enabled = show;
            Tint(_backing, Plum, 0.85f * alpha);
            for (int i = 0; i < _rings.Length; i++)
            {
                bool lit = i < _dots.Lit;
                _rings[i].enabled = show;
                _fills[i].enabled = show && lit;
                Tint(_rings[i], Rose, alpha);
                Tint(_fills[i], Rose, alpha);
                _dotRoots[i].localScale = Vector3.one * (1f + 0.45f * _dots.PulseOf(i));
            }

            if (show)
            {
                Place();
            }
        }

        void Tint(Renderer renderer, Color color, float alpha)
        {
            _block.SetColor("_BaseColor", new Color(color.r, color.g, color.b, alpha));
            renderer.SetPropertyBlock(_block);
        }

        void Place()
        {
            if (_follow != null)
            {
                transform.position = _follow.position + Vector3.up * _height;
            }

            Camera camera = Camera.main;
            if (camera != null)
            {
                transform.rotation = Quaternion.LookRotation(transform.position - camera.transform.position, camera.transform.up);
            }
        }

        static Mesh Disc(float radius, float hole)
        {
            const int steps = 32;
            bool ring = hole > 0f;
            var vertices = new Vector3[ring ? steps * 2 : steps + 1];
            var triangles = new int[steps * (ring ? 6 : 3)];
            for (int i = 0; i < steps; i++)
            {
                float angle = i * Mathf.PI * 2f / steps;
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                if (ring)
                {
                    vertices[i * 2] = direction * radius;
                    vertices[i * 2 + 1] = direction * hole;
                    int next = (i + 1) % steps;
                    int t = i * 6;
                    triangles[t] = i * 2;
                    triangles[t + 1] = next * 2;
                    triangles[t + 2] = i * 2 + 1;
                    triangles[t + 3] = next * 2;
                    triangles[t + 4] = next * 2 + 1;
                    triangles[t + 5] = i * 2 + 1;
                }
                else
                {
                    vertices[i + 1] = direction * radius;
                    triangles[i * 3] = 0;
                    triangles[i * 3 + 1] = (i + 1) % steps + 1;
                    triangles[i * 3 + 2] = i + 1;
                }
            }

            var mesh = new Mesh { name = ring ? "Dot Ring" : "Dot", vertices = vertices, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A pill-shaped backing (two half discs and a box), centred, in the XY plane.</summary>
        static Mesh Bar(float width, float height)
        {
            const int steps = 12;
            float r = height * 0.5f;
            float half = Mathf.Max(0f, width * 0.5f - r);
            var outline = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i <= steps; i++)
            {
                float a = -Mathf.PI * 0.5f + Mathf.PI * i / steps;
                outline.Add(new Vector3(half + Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
            }

            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.PI * 0.5f + Mathf.PI * i / steps;
                outline.Add(new Vector3(-half + Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
            }

            var vertices = new Vector3[outline.Count + 1];
            var triangles = new int[outline.Count * 3];
            for (int i = 0; i < outline.Count; i++)
            {
                vertices[i + 1] = outline[i];
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = (i + 1) % outline.Count + 1;
                triangles[i * 3 + 2] = i + 1;
            }

            var mesh = new Mesh { name = "Dot Backing", vertices = vertices, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
