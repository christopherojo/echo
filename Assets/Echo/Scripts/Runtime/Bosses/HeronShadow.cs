using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Bosses
{
    /// <summary>
    /// The shadow of a great bird on the water of its court, long before the bird itself is seen: neck, tail and two wings that beat.
    /// The nearer it comes, the smaller and the darker it is.
    /// </summary>
    public sealed class HeronShadow
    {
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");

        // Seen from above, looking along z (m): one wing from its shoulder out to the tip and back along the feathers, and its middle.
        static readonly Vector2[] Wing =
        {
            new Vector2(0.2f, 1.3f), new Vector2(3.2f, 2.2f), new Vector2(6.6f, 1f), new Vector2(7.2f, -0.2f), new Vector2(6f, -0.1f), new Vector2(5.6f, -1.2f),
            new Vector2(4.6f, -0.6f), new Vector2(4f, -1.8f), new Vector2(3f, -1f), new Vector2(2.2f, -2f), new Vector2(1.2f, -1.1f), new Vector2(0.2f, -1.6f),
        };
        static readonly Vector2[] Middle =
        {
            new Vector2(0f, 5.6f), new Vector2(0.2f, 4f), new Vector2(0.2f, -1.6f), new Vector2(0.55f, -3.6f), new Vector2(0f, -3.2f), new Vector2(-0.55f, -3.6f),
            new Vector2(-0.2f, -1.6f), new Vector2(-0.2f, 4f),
        };

        readonly GameObject _root;
        readonly Transform[] _wings = new Transform[2];
        readonly List<Renderer> _parts = new List<Renderer>();
        readonly List<Mesh> _meshes = new List<Mesh>();
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        float _beat;

        public HeronShadow(Transform parent, Material dark)
        {
            _root = new GameObject("Heron Shadow");
            _root.transform.SetParent(parent, false);
            Part("Middle", Middle, Vector2.zero, dark);
            for (int i = 0; i < 2; i++)
            {
                _wings[i] = Part("Wing", Wing, new Vector2(3f, 0.5f), dark);
            }

            _root.SetActive(false);
        }

        /// <summary>It lies on the water, for tests.</summary>
        public bool IsShown => _root.activeSelf;

        /// <param name="at">On the water.</param>
        /// <param name="near">0 high up, 1 just over the water.</param>
        /// <param name="alpha">How dark it is.</param>
        public void Show(Vector3 at, float heading, float near, float alpha, float dt)
        {
            _root.SetActive(alpha > 0.01f);
            if (!_root.activeSelf)
            {
                return;
            }

            _beat += dt * 5.2f;
            _root.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, heading, 0f));
            _root.transform.localScale = Vector3.one * Mathf.Lerp(1.35f, 0.95f, near);
            float open = 0.82f + 0.18f * Mathf.Sin(_beat);
            _wings[0].localScale = new Vector3(open, 1f, 1f);
            _wings[1].localScale = new Vector3(-open, 1f, 1f);
            _block.SetFloat(AlphaId, alpha);
            foreach (Renderer part in _parts)
            {
                part.SetPropertyBlock(_block);
            }
        }

        public void Hide() => _root.SetActive(false);

        public void Destroy()
        {
            _meshes.ForEach(Object.Destroy);
            Object.Destroy(_root);
        }

        /// <summary>A flat shape, a fan round one place inside it. Both its sides are drawn: one wing is the other's mirror image.</summary>
        Transform Part(string name, Vector2[] outline, Vector2 heart, Material dark)
        {
            var corners = new Vector3[outline.Length + 1];
            var faces = new List<int>();
            corners[0] = new Vector3(heart.x, 0f, heart.y);
            for (int i = 0; i < outline.Length; i++)
            {
                corners[i + 1] = new Vector3(outline[i].x, 0f, outline[i].y);
                int one = i + 1, next = (i + 1) % outline.Length + 1;
                faces.AddRange(new[] { 0, one, next, 0, next, one });
            }

            var mesh = new Mesh { name = "Heron Shadow", vertices = corners, triangles = faces.ToArray() };
            _meshes.Add(mesh);
            var part = new GameObject(name);
            part.transform.SetParent(_root.transform, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = dark;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _parts.Add(renderer);
            return part.transform;
        }
    }
}
