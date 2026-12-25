using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>A chain drawn link after link between two places. Slack it hangs, down to the floor if it is long; tight it is straight and shines.</summary>
    public sealed class KeeperChain
    {
        const float LinkEvery = 0.15f;
        static readonly int FlashId = Shader.PropertyToID("_FlashColor");

        static Mesh _shape;

        /// <summary>One link along z, a little longer than there is one every <see cref="LinkEvery"/>: they reach into each other.</summary>
        public static Mesh Link
        {
            get
            {
                if (_shape != null)
                {
                    return _shape;
                }

                const int around = 14, sides = 6;
                const float half = 0.06f, bend = 0.042f, thick = 0.017f;
                var vertices = new Vector3[around * sides];
                var triangles = new int[around * sides * 6];
                for (int i = 0; i < around; i++)
                {
                    float turn = i * Mathf.PI * 2f / around;
                    var way = new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn));
                    Vector3 middle = way * bend + Vector3.forward * (Mathf.Clamp(way.z * 4f, -1f, 1f) * half);
                    for (int k = 0; k < sides; k++)
                    {
                        float roll = k * Mathf.PI * 2f / sides;
                        vertices[i * sides + k] = middle + (way * Mathf.Cos(roll) + Vector3.up * Mathf.Sin(roll)) * thick;
                        int a = i * sides + k, b = i * sides + (k + 1) % sides, c = (i + 1) % around * sides + k, d = (i + 1) % around * sides + (k + 1) % sides, n = a * 6;
                        (triangles[n], triangles[n + 1], triangles[n + 2], triangles[n + 3], triangles[n + 4], triangles[n + 5]) = (a, b, c, c, b, d);
                    }
                }

                _shape = new Mesh { name = "Link", vertices = vertices, triangles = triangles, hideFlags = HideFlags.DontSave };
                _shape.RecalculateNormals();
                _shape.RecalculateBounds();
                return _shape;
            }
        }

        readonly Transform _holder;
        readonly List<Renderer> _links = new List<Renderer>();
        readonly Mesh _link;
        readonly Material _material;
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        int _shown;

        public KeeperChain(Transform owner, string name, Mesh link, Material material)
        {
            _link = link;
            _material = material;
            _holder = new GameObject(name).transform;
            _holder.SetParent(owner, false);
        }

        public bool IsShown => _shown > 0;

        /// <summary>In a loop: round his feet, or whirled over his head.</summary>
        /// <param name="turn">Where on it the end is (degrees).</param>
        /// <param name="share">How much of a full loop there is (0 to 1).</param>
        public void Loop(Vector3 centre, float radius, float turn, float share, Vector3 tilt, float light)
        {
            int count = Mathf.Clamp(Mathf.CeilToInt(radius * Mathf.PI * 2f * share / LinkEvery), 1, 200);
            Quaternion plane = Quaternion.Euler(tilt);
            _block.SetColor(FlashId, new Color(0.72f, 0.45f, 1f, light * 0.75f));
            Vector3 before = Place(0f);
            for (int i = 0; i < count; i++)
            {
                Vector3 at = Place((i + 1f) / count);
                Lay(i, before, at);
                before = at;
            }

            HideFrom(count);

            Vector3 Place(float t)
            {
                float angle = (turn - 360f * share * t) * Mathf.Deg2Rad;
                return centre + plane * new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius;
            }
        }

        /// <param name="length">How long it is; shorter than the way between them it is tight.</param>
        /// <param name="floor">It lies on this height at the lowest.</param>
        /// <param name="light">0 to 1: how much violet light runs along it.</param>
        public void Show(Vector3 a, Vector3 b, float length, float floor, float light)
        {
            Vector3 way = b - a;
            float far = way.magnitude;
            float sag = length > far ? Mathf.Sqrt(0.375f * Mathf.Max(0.2f, far) * (length - far)) : 0f;
            int count = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(length, far) / LinkEvery), 1, 200);
            float shakes = length <= far + 0.05f ? 0.012f : 0f;
            _block.SetColor(FlashId, new Color(0.72f, 0.45f, 1f, light * 0.75f));
            Vector3 before = a;
            for (int i = 0; i < count; i++)
            {
                float t = (i + 1f) / count;
                Vector3 at = a + way * t;
                at.y = Mathf.Max(floor + 0.05f, at.y - 4f * sag * t * (1f - t) + shakes * Mathf.Sin(Time.time * 70f + t * 40f));
                Lay(i, before, at);
                before = at;
            }

            HideFrom(count);
        }

        void Lay(int i, Vector3 before, Vector3 at)
        {
            if (i >= _links.Count)
            {
                var made = new GameObject("Link", typeof(MeshFilter), typeof(MeshRenderer));
                made.transform.SetParent(_holder, false);
                made.GetComponent<MeshFilter>().sharedMesh = _link;
                var renderer = made.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = _material;
                _links.Add(renderer);
            }

            Vector3 along = at - before;
            Renderer link = _links[i];
            if (!link.gameObject.activeSelf)
            {
                link.gameObject.SetActive(true);
            }

            link.transform.SetPositionAndRotation((at + before) * 0.5f, along.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(along) * Quaternion.Euler(0f, 0f, i % 2 * 90f) : Quaternion.identity);
            link.transform.localScale = new Vector3(1f, 1f, Mathf.Max(0.6f, along.magnitude / LinkEvery));
            link.SetPropertyBlock(_block);
        }

        public void Hide() => HideFrom(0);

        void HideFrom(int count)
        {
            for (int i = count; i < _links.Count; i++)
            {
                if (_links[i].gameObject.activeSelf)
                {
                    _links[i].gameObject.SetActive(false);
                }
            }

            _shown = count;
        }
    }
}
