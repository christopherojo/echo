using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Bosses
{
    /// <summary>
    /// What is left of the Lantern Heron in the dark: its two eyes, violet slits with a glow round them. They narrow while it only walks and open
    /// wide as it strikes. In the light its own eyes are enough, and these are gone.
    /// </summary>
    public sealed class HeronEyes
    {
        /// <summary>How far they are closed while it only walks (share of their height), and how fast they open and close (1/s).</summary>
        const float Narrow = 0.62f, Quick = 9f;

        /// <summary>From within: the slit, its rim, and the glow.</summary>
        static readonly Vector3[] Sizes = { new Vector3(1f, 1f, 1f), new Vector3(1.9f, 2f, 1.25f), new Vector3(4.6f, 5.2f, 2f) };
        static readonly Color[] Colors = { new Color(1f, 0.88f, 1f), new Color(0.68f, 0.3f, 1f), new Color(0.5f, 0.16f, 1f) };
        static readonly float[] Alphas = { 1f, 0.92f, 0.26f };
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), AlphaId = Shader.PropertyToID("_Alpha");
        static Mesh _slit;

        readonly List<Renderer> _layers = new List<Renderer>();
        readonly Transform[] _eyes;
        readonly Vector2 _size;
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        float _open;

        /// <summary>How brightly they glow (0 to 1), for tests.</summary>
        public float Glow { get; private set; }

        /// <param name="places">One at each eye, looking along it, moving with the head.</param>
        /// <param name="light">See-through light (Echo/Glow).</param>
        /// <param name="size">Half its length and half its height (m).</param>
        public HeronEyes(IReadOnlyList<Transform> places, Material light, Vector2 size)
        {
            _size = size;
            _eyes = new Transform[places.Count];
            for (int e = 0; e < places.Count; e++)
            {
                _eyes[e] = new GameObject("Eye Light").transform;
                _eyes[e].SetParent(places[e], false);
                for (int i = Sizes.Length - 1; i >= 0; i--)
                {
                    var layer = new GameObject("Layer " + i, typeof(MeshFilter), typeof(MeshRenderer));
                    layer.transform.SetParent(_eyes[e], false);
                    layer.transform.localScale = Sizes[i];
                    layer.GetComponent<MeshFilter>().sharedMesh = Slit();
                    var renderer = layer.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = light;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    renderer.sortingOrder = Sizes.Length - i;
                    _block.SetColor(BaseColorId, Colors[i]);
                    renderer.SetPropertyBlock(_block);
                    _layers.Add(renderer);
                }

                _eyes[e].gameObject.SetActive(false);
            }
        }

        /// <param name="glow">0 gone, 1 all there is to see of it.</param>
        /// <param name="wide">It is about to strike.</param>
        public void Show(float glow, bool wide, float dt)
        {
            Glow = glow;
            _open = Mathf.MoveTowards(_open, wide ? 1f : 0f, Quick * dt);
            float high = _size.y * Mathf.Lerp(Narrow, 1.5f, _open), breath = 1f + 0.06f * Mathf.Sin(Time.time * 3.1f);
            foreach (Transform eye in _eyes)
            {
                eye.gameObject.SetActive(glow > 0.01f);
                eye.localScale = new Vector3(_size.y * 0.7f, high * breath, _size.x);
            }

            for (int i = 0; i < _layers.Count; i++)
            {
                int layer = Sizes.Length - 1 - i % Sizes.Length;
                _block.SetColor(BaseColorId, Colors[layer]);
                _block.SetFloat(AlphaId, Alphas[layer] * glow);
                _layers[i].SetPropertyBlock(_block);
            }
        }

        /// <summary>A lens along z, pointed at both ends, one metre from its middle to each.</summary>
        static Mesh Slit()
        {
            if (_slit != null)
            {
                return _slit;
            }

            const int along = 8, round = 8;
            var points = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i <= along; i++)
            {
                float z = -1f + 2f * i / along, wide = Mathf.Pow(Mathf.Max(0f, 1f - z * z), 0.8f);
                for (int k = 0; k < round; k++)
                {
                    float angle = k * Mathf.PI * 2f / round;
                    points.Add(new Vector3(Mathf.Cos(angle) * wide, Mathf.Sin(angle) * wide, z));
                    if (i > 0)
                    {
                        int a = i * round + k, b = i * round + (k + 1) % round;
                        triangles.AddRange(new[] { a - round, b - round, a, a, b - round, b });
                    }
                }
            }

            _slit = new Mesh { name = "Heron Eye", hideFlags = HideFlags.DontSave };
            _slit.SetVertices(points);
            _slit.SetTriangles(triangles, 0);
            _slit.RecalculateNormals();
            _slit.RecalculateBounds();
            return _slit;
        }
    }
}
