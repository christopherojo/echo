using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Combat
{
    /// <summary>What the star warns of: violet is a laser about to fire, gold a blade about to land (parry now).</summary>
    public enum StarHue
    {
        Violet,
        Gold,
    }

    /// <summary>
    /// The four-pointed star: flat stars in one (a soft halo, a dark edge so it reads on pale stone, the coloured body and a pale
    /// heart) that turn to face the camera. Its owner sets size, spin and strength each frame; <see cref="Spawn"/> makes one that flares and
    /// is gone.
    /// </summary>
    public sealed class StarFlash : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        static readonly Color[] Violet = { new Color(0.5f, 0.2f, 1f), new Color(0.14f, 0.03f, 0.26f), new Color(0.66f, 0.32f, 1f), new Color(1f, 0.93f, 1f) };
        static readonly Color[] Gold = { new Color(1f, 0.62f, 0.2f), new Color(0.3f, 0.13f, 0.03f), new Color(1f, 0.74f, 0.22f), new Color(1f, 0.97f, 0.86f) };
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
        float _flareSize;
        float _flareTime;
        float _age;

        /// <summary>A star under <paramref name="parent"/>, hidden until <see cref="Show"/>.</summary>
        public static StarFlash Create(Transform parent, Material material, StarHue hue = StarHue.Violet)
        {
            var root = new GameObject("Star");
            root.transform.SetParent(parent, false);
            var star = root.AddComponent<StarFlash>();
            star._block = new MaterialPropertyBlock();
            star._colors = hue == StarHue.Gold ? Gold : Violet;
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

        /// <summary>A free star that bursts to <paramref name="size"/> (tip to centre, m) and collapses.</summary>
        public static void Spawn(Material material, Vector3 position, float size, float duration, StarHue hue = StarHue.Violet)
        {
            if (material == null)
            {
                return;
            }

            StarFlash star = Create(null, material, hue);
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
