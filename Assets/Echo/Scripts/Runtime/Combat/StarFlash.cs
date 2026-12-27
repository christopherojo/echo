using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Combat
{
    /// <summary>What the star says: violet is a laser about to fire, gold belongs to <see cref="ParryCue"/> (parry now), ember too (no parry holds this one: get out of its way), pale is steel or light that flashes and asks nothing.</summary>
    public enum StarHue
    {
        Violet,
        Gold,
        Pale,
        Ember,
    }

    /// <summary>
    /// The four-pointed star: flat stars in one (a soft halo, a dark edge so it reads on pale stone, the coloured body and a pale
    /// heart) that turn to face the camera. Its owner sets size, spin and strength each frame; <see cref="Spawn"/> makes one that flares and
    /// is gone. For <see cref="ParryCue"/> it also draws the splinters that run together, and then nothing in the world hides it.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class StarFlash : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        static readonly Color[] Violet = { new Color(0.5f, 0.2f, 1f), new Color(0.14f, 0.03f, 0.26f), new Color(0.66f, 0.32f, 1f), new Color(1f, 0.93f, 1f) };
        static readonly Color[] Gold = { new Color(1f, 0.62f, 0.2f), new Color(0.3f, 0.13f, 0.03f), new Color(1f, 0.74f, 0.22f), new Color(1f, 0.97f, 0.86f) };
        static readonly Color[] Pale = { new Color(0.86f, 0.9f, 1f), new Color(0.2f, 0.2f, 0.26f), new Color(0.93f, 0.95f, 1f), Color.white };
        static readonly Color[] Ember = { new Color(1f, 0.16f, 0.08f), new Color(0.24f, 0.01f, 0.04f), new Color(1f, 0.2f, 0.1f), new Color(1f, 0.82f, 0.72f) };
        static readonly float[] Sizes = { 1.3f, 1.12f, 1f, 0.52f };
        static readonly float[] Alphas = { 0.35f, 0.85f, 0.95f, 1f };

        /// <summary>How deeply the sides curve in: the lower, the thinner the arms. The edge is fuller than the body.</summary>
        const float BodyCurve = 0.42f, EdgeCurve = 0.56f;
        const int Edge = 1;

        static Mesh _star;
        static Mesh _edge;

        readonly Renderer[] _layers = new Renderer[Sizes.Length];
        MaterialPropertyBlock _block;
        Color[] _colors;
        /// <summary>The parry sign: four splinters in one mesh, a dark edge and the light in it. They shrink toward the middle as they close.</summary>
        const float SplinterReach = 1.75f, SplinterEnd = 0.3f, SplinterTurn = 45f;

        /// <summary>It is drawn this far along the way from the camera to its place, so that no body and no pillar covers it. It looks the same.</summary>
        const float Nearer = 0.4f;

        /// <summary>A blow from outside the picture shows its sign at the picture's edge.</summary>
        const float Margin = 0.05f;

        static readonly Color White = new Color(1f, 1f, 0.96f);
        static Mesh _splinters, _splinterEdge, _full, _fullEdge;

        Renderer[] _gather;
        Vector3 _place;
        ParryPose _pose;
        bool _parry;
        float _flareSize;
        float _flareTime;
        float _age;

        /// <summary>How long until the blow when <see cref="ParryCue"/> last showed it (s), and whether its rising sound was heard.</summary>
        internal float Left { get; set; }
        internal bool Rises { get; set; }

        /// <summary>The parry sign's star is open: a press now holds.</summary>
        public bool IsBright => gameObject.activeSelf && _parry && _pose.Star > 0f;

        /// <summary>A star under <paramref name="parent"/>, hidden until <see cref="Show"/>.</summary>
        public static StarFlash Create(Transform parent, Material material, StarHue hue = StarHue.Violet)
        {
            var root = new GameObject("Star");
            root.transform.SetParent(parent, false);
            var star = root.AddComponent<StarFlash>();
            star._block = new MaterialPropertyBlock();
            star._colors = hue == StarHue.Gold ? Gold : hue == StarHue.Pale ? Pale : hue == StarHue.Ember ? Ember : Violet;
            for (int i = 0; i < star._layers.Length; i++)
            {
                var layer = new GameObject("Layer " + i, typeof(MeshFilter), typeof(MeshRenderer));
                layer.transform.SetParent(root.transform, false);
                // Toward the camera, so the layers stack instead of fighting for the same depth.
                layer.transform.localPosition = new Vector3(0f, 0f, -0.02f * i);
                layer.transform.localScale = Vector3.one * Sizes[i];
                layer.GetComponent<MeshFilter>().sharedMesh = i == Edge ? Shape(ref _edge, EdgeCurve) : Shape(ref _star, BodyCurve);
                var layerRenderer = layer.GetComponent<MeshRenderer>();
                layerRenderer.sharedMaterial = material;
                layerRenderer.shadowCastingMode = ShadowCastingMode.Off;
                layerRenderer.receiveShadows = false;
                layerRenderer.sortingOrder = i;
                star._layers[i] = layerRenderer;
            }

            root.SetActive(false);
            return star;
        }

        /// <summary>For a material made while the game runs: a star's halo and edge need to be seen through.</summary>
        public static void SeeThrough(Material glow)
        {
            glow.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            glow.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            glow.SetFloat("_ZWrite", 0f);
            glow.renderQueue = (int)RenderQueue.Transparent;
        }

        /// <summary>A free star that bursts to <paramref name="size"/> (tip to centre, m) and collapses. None of these ask for a parry, so none is gold: that colour comes out pale.</summary>
        public static void Spawn(Material material, Vector3 position, float size, float duration, StarHue hue = StarHue.Violet)
        {
            if (material == null)
            {
                return;
            }

            StarFlash star = Create(null, material, hue == StarHue.Violet ? hue : StarHue.Pale);
            star._flareSize = size;
            star._flareTime = duration;
            star.Show(position, 0.01f, 0f, 1f);
        }

        /// <param name="size">Centre to tip (m).</param>
        /// <param name="spin">Degrees.</param>
        public void Show(Vector3 position, float size, float spin, float alpha)
        {
            gameObject.SetActive(size > 0.001f && alpha > 0.001f);
            transform.localScale = Vector3.one * Mathf.Max(0.001f, size);
            Camera view = Camera.main;
            Quaternion facing = view != null ? view.transform.rotation : Quaternion.identity;
            transform.SetPositionAndRotation(position, facing * Quaternion.Euler(0f, 0f, spin));
            for (int i = 0; i < _layers.Length; i++)
            {
                _block.SetColor(BaseColorId, _colors[i]);
                _block.SetFloat(AlphaId, Alphas[i] * Mathf.Clamp01(alpha));
                _layers[i].SetPropertyBlock(_block);
            }
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>The parry sign at this moment, on whatever is about to strike.</summary>
        internal void ShowParry(Vector3 place, in ParryPose pose)
        {
            if (!_parry)
            {
                MakeParry();
            }

            _place = place;
            _pose = pose;
            gameObject.SetActive(true);
            for (int i = 0; i < _layers.Length; i++)
            {
                Color color = i == Edge ? _colors[i] : Color.Lerp(_colors[i], White, pose.White);
                Paint(_layers[i], color, Alphas[i], pose.Star > 0f);
            }

            for (int i = 0; i < _gather.Length; i++)
            {
                // Faint only for the first moment, then as plain as it gets.
                Paint(_gather[i], i == 0 ? _colors[Edge] : Color.Lerp(_colors[2], White, _colors == Ember ? 0.5f * pose.Gather * pose.Gather : 0.35f + 0.4f * pose.Gather), Mathf.Clamp01(pose.Gather * 6f + 0.3f), pose.Gather >= 0f);
            }

            FaceCamera();
        }

        void Paint(Renderer layer, Color color, float alpha, bool shown)
        {
            layer.enabled = shown;
            _block.SetColor(BaseColorId, color);
            _block.SetFloat(AlphaId, alpha);
            layer.SetPropertyBlock(_block);
        }

        /// <summary>Fuller arms than the other stars have, which are gone thin at the far end of a fight, and the splinters.</summary>
        void MakeParry()
        {
            _parry = true;
            for (int i = 0; i < _layers.Length; i++)
            {
                _layers[i].GetComponent<MeshFilter>().sharedMesh = i == Edge ? Shape(ref _fullEdge, 0.68f) : Shape(ref _full, 0.56f);
            }

            _gather = new Renderer[2];
            for (int i = 0; i < _gather.Length; i++)
            {
                Renderer copy = Instantiate(_layers[0], transform);
                copy.name = i == 0 ? "Splinter Edge" : "Splinters";
                copy.transform.localPosition = new Vector3(0f, 0f, -0.02f * (i + 1));
                copy.transform.localScale = Vector3.one;
                copy.GetComponent<MeshFilter>().sharedMesh = i == 0 ? Splinters(ref _splinterEdge, 0.075f) : Splinters(ref _splinters, 0f);
                copy.sortingOrder = _layers.Length + i;
                _gather[i] = copy;
            }
        }

        /// <summary>After the camera has moved: the same size on the screen from everywhere, and in front of everything.</summary>
        void LateUpdate()
        {
            if (_parry && _flareTime <= 0f)
            {
                FaceCamera();
            }
        }

        void FaceCamera()
        {
            Camera view = Camera.main;
            if (view == null)
            {
                transform.SetPositionAndRotation(_place, Quaternion.identity);
                transform.localScale = Vector3.one * ParryCue.FullSize;
                return;
            }

            Vector3 seen = view.WorldToViewportPoint(_place);
            if (seen.z > 1f)
            {
                seen.x = Mathf.Clamp(seen.x, Margin, 1f - Margin);
                seen.y = Mathf.Clamp(seen.y, Margin * 1.6f, 1f - Margin * 1.6f);
            }

            float far = Mathf.Max(1f, seen.z);
            Vector3 place = seen.z > 1f ? view.ViewportToWorldPoint(seen) : _place;
            Transform eye = view.transform;
            float size = ParryCue.SizeAt(far);
            float share = _pose.Gather >= 0f ? Mathf.Lerp(SplinterReach, SplinterEnd, _pose.Gather) : _pose.Star;
            float turn = _pose.Gather >= 0f ? SplinterTurn * (1f - _pose.Gather) : 0f;
            transform.SetPositionAndRotation(Vector3.Lerp(eye.position, place, Nearer), eye.rotation * Quaternion.Euler(0f, 0f, turn));
            Vector3 parent = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = Vector3.one * (size * share * Nearer / Mathf.Max(0.01f, Mathf.Abs(parent.x)));
        }

        /// <summary>Four long drops of light that point at the middle, out to 1 m.</summary>
        static Mesh Splinters(ref Mesh mesh, float grown)
        {
            if (mesh != null)
            {
                return mesh;
            }

            float inner = 0.36f - grown, outer = 1f + grown, thick = 0.075f + grown * 0.8f, wide = 0.78f;
            var vertices = new Vector3[16];
            var triangles = new int[48];
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI * 0.5f;
                var along = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                var across = new Vector3(-along.y, along.x, 0f);
                int v = i * 4;
                vertices[v] = along * inner;
                vertices[v + 1] = along * wide + across * thick;
                vertices[v + 2] = along * outer;
                vertices[v + 3] = along * wide - across * thick;
                int[] faces = { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 };
                for (int k = 0; k < faces.Length; k++)
                {
                    triangles[i * faces.Length + k] = v + faces[k];
                }
            }

            mesh = new Mesh { name = "Splinters", vertices = vertices, triangles = triangles, hideFlags = HideFlags.DontSave };
            mesh.RecalculateBounds();
            return mesh;
        }

        void Update()
        {
            if (_flareTime <= 0f)
            {
                return;
            }

            _age += Time.deltaTime;
            float t = _age / _flareTime;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }

            float open = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.3f), 3f);
            float close = Mathf.Clamp01((t - 0.35f) / 0.65f);
            Show(transform.position, _flareSize * open * (1f - close * close), 200f * open + 40f * t, 1f - close * 0.6f);
        }

        /// <summary>A star with thin curved arms, drawn on both sides.</summary>
        static Mesh Shape(ref Mesh mesh, float curve)
        {
            if (mesh != null)
            {
                return mesh;
            }

            const int steps = 64;
            var vertices = new Vector3[steps + 1];
            var triangles = new int[steps * 6];
            for (int i = 0; i < steps; i++)
            {
                float angle = i * Mathf.PI * 2f / steps;
                float c = Mathf.Abs(Mathf.Cos(angle)), s = Mathf.Abs(Mathf.Sin(angle));
                float reach = Mathf.Pow(Mathf.Pow(c, curve) + Mathf.Pow(s, curve), -1f / curve);
                vertices[i + 1] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * reach;
                int next = (i + 1) % steps + 1;
                int k = i * 6;
                triangles[k] = 0;
                triangles[k + 1] = i + 1;
                triangles[k + 2] = next;
                triangles[k + 3] = 0;
                triangles[k + 4] = next;
                triangles[k + 5] = i + 1;
            }

            mesh = new Mesh { name = "Star", vertices = vertices, triangles = triangles, hideFlags = HideFlags.DontSave };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
