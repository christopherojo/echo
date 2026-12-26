using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// The earth that heaves over a Snarebloom on its way below the ground: a row of clods that are pushed up where it is and sink back
    /// behind it, so that everybody sees where it goes and where it comes up.
    /// </summary>
    public sealed class SnareMound
    {
        const int Clods = 7;

        // Metres, and metres a second.
        const float Apart = 0.26f, Wide = 0.62f, High = 0.24f, Sinks = 0.9f, Below = 0.3f;

        static readonly int AlbedoId = Shader.PropertyToID("_Albedo"), TangledId = Shader.PropertyToID("_Tangled");
        static readonly Color Earth = new Color(0.36f, 0.28f, 0.33f);
        static Mesh _clod;

        readonly GameObject _root;
        readonly Transform[] _all = new Transform[Clods];
        readonly Vector3[] _at = new Vector3[Clods];
        readonly float[] _up = new float[Clods];
        bool _heaves;

        /// <param name="material">A toon material.</param>
        public SnareMound(Transform owner, Material material)
        {
            _root = new GameObject("Snare Mound");
            _root.transform.SetParent(owner, false);
            var block = new MaterialPropertyBlock();
            block.SetColor(AlbedoId, Earth);
            block.SetFloat(TangledId, 1f);
            for (int i = 0; i < Clods; i++)
            {
                var clod = new GameObject("Clod");
                clod.transform.SetParent(_root.transform, false);
                clod.AddComponent<MeshFilter>().sharedMesh = Clod;
                var renderer = clod.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.SetPropertyBlock(block);
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                float size = Wide * Mathf.Lerp(1f, 0.55f, i / (Clods - 1f));
                clod.transform.localRotation = Quaternion.Euler(0f, i * 77f, 0f);
                clod.transform.localScale = new Vector3(size, size * 0.8f, size * 1.1f);
                _all[i] = clod.transform;
            }

            _root.SetActive(false);
        }

        /// <summary>It is here now, going that way, and has come so far.</summary>
        public void Heave(Vector3 at, Vector3 way, float come)
        {
            if (!_heaves)
            {
                _heaves = true;
                _root.SetActive(true);
                for (int i = 0; i < Clods; i++)
                {
                    _up[i] = 0f;
                }
            }

            Vector3 aside = Vector3.Cross(Vector3.up, way);
            for (int i = 0; i < Clods; i++)
            {
                float behind = i * Apart;
                bool there = behind <= come;
                _at[i] = at - way * Mathf.Min(behind, come) + aside * ((i % 2 == 0 ? 0.1f : -0.1f) * Mathf.Min(i, 2));
                _up[i] = there ? 1f - 0.8f * i / Clods + 0.12f * Mathf.Sin(Time.time * 31f + i * 2.1f) : 0f;
            }
        }

        /// <summary>It has arrived, or is gone: the earth sinks back.</summary>
        public void Settle() => _heaves = false;

        public void Tick(float dt)
        {
            if (!_root.activeSelf)
            {
                return;
            }

            bool any = _heaves;
            for (int i = 0; i < Clods; i++)
            {
                _up[i] = _heaves ? _up[i] : Mathf.MoveTowards(_up[i], 0f, dt * Sinks / High);
                any |= _up[i] > 0f;
                _all[i].position = _at[i] + Vector3.up * (Mathf.Lerp(-Below, High, _up[i]) - Wide * 0.3f);
            }

            _root.SetActive(any);
        }

        public void Dispose()
        {
            if (_root != null)
            {
                Object.Destroy(_root);
            }
        }

        /// <summary>A broken lump with flat faces, about 1 m across.</summary>
        static Mesh Clod
        {
            get
            {
                if (_clod != null)
                {
                    return _clod;
                }

                Vector3[] corners =
                {
                    new Vector3(0.05f, 0.5f, -0.04f), new Vector3(0.5f, 0.06f, 0.1f), new Vector3(0.14f, 0.1f, 0.5f), new Vector3(-0.36f, 0.16f, 0.36f),
                    new Vector3(-0.5f, 0.02f, -0.12f), new Vector3(-0.1f, 0.14f, -0.5f), new Vector3(0.38f, 0.18f, -0.34f), new Vector3(0f, -0.5f, 0f),
                };
                var points = new Vector3[36];
                var colors = new Color[36];
                var faces = new int[36];
                int n = 0;
                for (int i = 0; i < 6; i++)
                {
                    int a = 1 + i, b = 1 + (i + 1) % 6;
                    foreach (Vector3 corner in new[] { corners[0], corners[b], corners[a], corners[7], corners[a], corners[b] })
                    {
                        points[n] = corner;
                        colors[n] = Color.white;
                        faces[n] = n;
                        n++;
                    }
                }

                _clod = new Mesh { name = "Clod", hideFlags = HideFlags.DontSave, vertices = points, colors = colors, triangles = faces };
                _clod.RecalculateNormals();
                _clod.RecalculateBounds();
                return _clod;
            }
        }
    }
}
