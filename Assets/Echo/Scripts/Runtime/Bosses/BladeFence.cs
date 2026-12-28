using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Bosses
{
    /// <summary>
    /// What one sees of the double's stance (N355): blades of light stand upright in a half circle in front of it while it waits to parry.
    /// Whoever strikes there strikes at them; behind it there are none. When it parries they fly apart.
    /// </summary>
    public sealed class BladeFence : MonoBehaviour
    {
        const int Blades = 7;

        /// <summary>Degrees from one blade to the next, and how far from its middle they stand (m).</summary>
        const float Apart = 25f, Radius = 0.98f;
        const float Foot = 0.22f, Tall = 1.5f, Wide = 0.085f, Rim = 0.035f;

        /// <summary>One blade is up after so long, each a little later than the one nearer the middle (s). Down again, and gone after a parry.</summary>
        const float RiseTime = 0.13f, Later = 0.035f, SinkTime = 0.14f, FlyTime = 0.24f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), AlphaId = Shader.PropertyToID("_Alpha");
        static Mesh _body, _rim;

        readonly Transform[] _places = new Transform[Blades];
        readonly Renderer[] _bodies = new Renderer[Blades], _rims = new Renderer[Blades];
        MaterialPropertyBlock _block;
        float _up, _flies = -1f;

        /// <summary>All of them stand.</summary>
        public bool Stands => gameObject.activeSelf && _flies < 0f && _up >= 1f;
        public bool IsShown => gameObject.activeSelf;

        public static BladeFence Create(Transform parent, Material material)
        {
            var fence = new GameObject("Blade Fence").AddComponent<BladeFence>();
            fence.transform.SetParent(parent, false);
            fence._block = new MaterialPropertyBlock();
            for (int i = 0; i < Blades; i++)
            {
                Transform place = new GameObject("Blade " + i).transform;
                place.SetParent(fence.transform, false);
                fence._places[i] = place;
                fence._rims[i] = Layer(place, material, Shape(ref _rim, Rim), 0);
                fence._bodies[i] = Layer(place, material, Shape(ref _body, 0f), 1);
            }

            fence.Hide();
            return fence;
        }

        static Renderer Layer(Transform parent, Material material, Mesh mesh, int order)
        {
            var layer = new GameObject(order == 0 ? "Rim" : "Light", typeof(MeshFilter), typeof(MeshRenderer));
            layer.transform.SetParent(parent, false);
            layer.transform.localPosition = new Vector3(0f, 0f, -0.02f * order);
            layer.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = layer.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingOrder = order;
            return renderer;
        }

        public void Hide()
        {
            _up = 0f;
            _flies = -1f;
            gameObject.SetActive(false);
        }

        /// <summary>It has parried: they fly apart. If they weren't up they flash up for it.</summary>
        public void Fly() => _flies = 0f;

        /// <param name="stands">It waits to parry.</param>
        /// <param name="at">Where it stands, on the floor.</param>
        /// <param name="heading">Where it looks (degrees).</param>
        public void Tick(bool stands, Vector3 at, float heading, Color color, float dt)
        {
            if (_flies >= 0f)
            {
                _flies += dt / FlyTime;
                _up = 1f;
                if (_flies >= 1f)
                {
                    Hide();
                    return;
                }
            }
            else
            {
                _up = Mathf.MoveTowards(_up, stands ? 1f : 0f, dt / (stands ? RiseTime + Later * (Blades / 2) : SinkTime));
                if (_up <= 0f)
                {
                    Hide();
                    return;
                }
            }

            gameObject.SetActive(true);
            transform.position = at;
            Camera view = Camera.main;
            float flies = Mathf.Max(0f, _flies), away = 1f - (1f - flies) * (1f - flies);
            for (int i = 0; i < Blades; i++)
            {
                int side = i - Blades / 2;
                float whole = RiseTime + Later * (Blades / 2);
                float up = stands || _flies >= 0f ? Mathf.Clamp01((_up * whole - Later * Mathf.Abs(side)) / RiseTime) : _up;
                Vector3 way = Quaternion.Euler(0f, heading + side * Apart, 0f) * Vector3.forward;
                _places[i].position = at + way * (Radius + 0.9f * away) + Vector3.up * (Foot + 0.35f * away);

                // Flat, and always turned to the camera round its own length; as they fly apart they lean outward.
                Vector3 seen = view != null ? Vector3.ProjectOnPlane(view.transform.forward, Vector3.up) : Vector3.forward;
                Quaternion facing = Quaternion.LookRotation(seen.sqrMagnitude > 0.001f ? seen : Vector3.forward, Vector3.up);
                Vector3 across = facing * Vector3.right;
                _places[i].rotation = facing * Quaternion.Euler(0f, 0f, -70f * away * Mathf.Clamp(Vector3.Dot(way, across) * 2f, -1f, 1f));
                _places[i].localScale = new Vector3(1f, Mathf.Max(0.001f, up * (2f - up)), 1f);

                // A gleam goes from one end of the half circle to the other, again and again.
                float gleam = Mathf.Clamp01(1f - Mathf.Abs(i - Mathf.Repeat(Time.time * 11f, Blades + 4f)) * 0.6f);
                float left = 1f - flies * flies;
                Paint(_rims[i], Color.Lerp(color, Color.black, 0.72f), 0.8f * up * left);
                Paint(_bodies[i], Color.Lerp(color, Color.white, 0.62f + 0.38f * Mathf.Max(gleam, flies > 0f ? 1f : 0f)), (0.78f + 0.22f * gleam) * up * left);
            }
        }

        void Paint(Renderer layer, Color color, float alpha)
        {
            _block.SetColor(BaseColorId, color);
            _block.SetFloat(AlphaId, alpha);
            layer.SetPropertyBlock(_block);
        }

        /// <summary>A sword's outline standing on its grip, seen from both sides.</summary>
        static Mesh Shape(ref Mesh mesh, float grown)
        {
            if (mesh != null)
            {
                return mesh;
            }

            float half = Wide * 0.5f + grown, guard = Wide * 1.15f + grown;
            var line = new[]
            {
                new Vector2(half * 0.55f, -grown), new Vector2(half * 0.55f, 0.2f - grown), new Vector2(guard, 0.2f - grown), new Vector2(guard, 0.26f + grown),
                new Vector2(half, 0.26f + grown), new Vector2(half * 1.1f, Tall * 0.82f), new Vector2(0f, Tall + grown * 2f),
            };
            var vertices = new Vector3[line.Length * 2];
            var triangles = new int[(line.Length - 1) * 12];
            for (int i = 0; i < line.Length; i++)
            {
                vertices[i * 2] = new Vector3(-line[i].x, line[i].y, 0f);
                vertices[i * 2 + 1] = new Vector3(line[i].x, line[i].y, 0f);
            }

            for (int i = 0; i < line.Length - 1; i++)
            {
                int v = i * 2, k = i * 12;
                int[] faces = { v, v + 2, v + 1, v + 1, v + 2, v + 3, v, v + 1, v + 2, v + 1, v + 3, v + 2 };
                faces.CopyTo(triangles, k);
            }

            mesh = new Mesh { name = "Blade", vertices = vertices, triangles = triangles, hideFlags = HideFlags.DontSave };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
