using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// Draws <see cref="ContactDots"/>: three petals like a half open blossom, only their outline at first, each filled with gold
    /// at its contact, in the colours of the menus. They float above the remembered guard, clear of the raised blade, and face
    /// the camera.
    /// </summary>
    public sealed class DemoDots : MonoBehaviour
    {
        [SerializeField] Material _material;

        /// <summary>From one petal to the next (degrees).</summary>
        [SerializeField] float _spread = 38f;
        [SerializeField] float _length = 0.44f;
        [SerializeField] float _height = 0.75f;

        static readonly Color Gold = new Color(1f, 0.77f, 0.34f);
        static readonly Color Cream = new Color(1f, 0.95f, 0.84f);

        ContactDots _dots;
        Renderer[] _outlines;
        Renderer[] _fills;
        Renderer[] _hearts;
        Transform[] _petals;
        MaterialPropertyBlock _block;
        Transform _follow;

        public ContactDots Dots => _dots;
        public bool Visible => _outlines != null && _outlines.Length > 0 && _outlines[0].enabled;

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
            Mesh whole = Petal(0f);
            Mesh edge = Petal(0.86f);
            _outlines = new Renderer[count];
            _fills = new Renderer[count];
            _hearts = new Renderer[count];
            _petals = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                var petal = new GameObject($"Petal {i + 1}").transform;
                petal.SetParent(transform, false);
                // The first on the left.
                petal.localRotation = Quaternion.Euler(0f, 0f, ((count - 1) * 0.5f - i) * _spread);
                _petals[i] = petal;
                _fills[i] = Part("Fill", petal, whole, 0);
                _hearts[i] = Part("Heart", petal, whole, 1);
                _hearts[i].transform.localScale = Vector3.one * 0.5f;
                _hearts[i].transform.localPosition = Vector3.up * (0.2f * _length);
                _outlines[i] = Part("Outline", petal, edge, 2);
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
            if (_outlines == null)
            {
                return;
            }

            float alpha = _dots.Alpha;
            bool show = alpha > 0f;
            for (int i = 0; i < _petals.Length; i++)
            {
                bool lit = i < _dots.Lit;
                float pulse = _dots.PulseOf(i);
                _outlines[i].enabled = show;
                _fills[i].enabled = _hearts[i].enabled = show && lit;
                Tint(_outlines[i], Cream, alpha * (lit ? 1f : 0.55f));
                Tint(_fills[i], Color.Lerp(Gold, Cream, pulse), alpha);
                Tint(_hearts[i], Cream, alpha * 0.55f);
                _petals[i].localScale = Vector3.one * ((lit ? 1f : 0.82f) + 0.4f * pulse);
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

        /// <summary>A pointed petal standing on its tip in the XY plane; with <paramref name="hole"/> only its edge.</summary>
        Mesh Petal(float hole)
        {
            const int steps = 14;
            var outline = new Vector3[steps * 2];
            for (int i = 0; i < steps; i++)
            {
                float up = i / (float)steps;
                outline[i] = At(up, 1f);
                outline[i + steps] = At(1f - up, -1f);
            }

            Vector3 middle = Vector3.up * (0.6f * _length);
            int count = outline.Length;
            var vertices = new Vector3[count * 2];
            var triangles = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                vertices[i] = outline[i];
                vertices[i + count] = Vector3.Lerp(middle, outline[i], hole);
                new[] { i, next, i + count, next, next + count, i + count }.CopyTo(triangles, i * 6);
            }

            var mesh = new Mesh { name = hole > 0f ? "Petal Outline" : "Petal", vertices = vertices, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A point of the edge, widest above the middle.</summary>
        Vector3 At(float up, float side) => new Vector3(side * 0.24f * _length * Mathf.Sin(Mathf.PI * Mathf.Pow(up, 1.35f)), up * _length, 0f);
    }
}
