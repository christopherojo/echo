using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Bosses
{
    /// <summary>
    /// Renders unified shielded (closed hex plate with rib) and open (hollow diamond aperture + warm core) cues
    /// directly on a boss's body. Kept as a sibling of the boss model (created after Awake) so HitReel and boss
    /// renderer caches never clobber its material blocks. Never places marks on the ground (D49).
    /// </summary>
    public sealed class BossBodyMarks : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");

        // Shielded: dark ink edge, cool steel-slate hex plate, crisp frost-silver lock rib.
        static readonly Color ShieldInk = new Color(0.08f, 0.1f, 0.14f);
        static readonly Color ShieldPlate = new Color(0.42f, 0.48f, 0.58f);
        static readonly Color ShieldRib = new Color(0.86f, 0.91f, 0.98f);

        // Open weak spot: dark backing, warm coral-amber hollow brackets, bright ivory-amber core (never gold parry or violet laser).
        static readonly Color OpenInk = new Color(0.16f, 0.06f, 0.06f);
        static readonly Color OpenRing = new Color(1f, 0.52f, 0.28f);
        static readonly Color OpenCore = new Color(1f, 0.95f, 0.84f);

        static Material _fallbackMaterial;

        public sealed class Mark
        {
            public string Id;
            public BodyZoneKind Kind;
            public GameObject Root;
            public Renderer[] Layers;
            public Vector3 WorldPosition;
            public bool Active;
            public bool Emphasized;
            public bool Touched;
        }

        readonly Dictionary<string, Mark> _marks = new Dictionary<string, Mark>();
        readonly List<Mark> _list = new List<Mark>();
        Material _material;
        MaterialPropertyBlock _block;

        /// <summary>How many open weak-spot marks are currently visible on this boss.</summary>
        public int ActiveOpenCount { get; private set; }

        /// <summary>How many shielded/armoured marks are currently visible on this boss.</summary>
        public int ActiveShieldedCount { get; private set; }

        /// <summary>All marks created for this boss (check <see cref="Mark.Active"/>).</summary>
        public IReadOnlyList<Mark> Marks => _list;

        public static BossBodyMarks Create(Transform bossRoot, Material glowMaterial)
        {
            var holder = new GameObject("Body Marks");
            holder.transform.SetParent(bossRoot, false);
            var marks = holder.AddComponent<BossBodyMarks>();
            marks._material = glowMaterial != null ? glowMaterial : FallbackMaterial();
            marks._block = new MaterialPropertyBlock();
            return marks;
        }

        public void BeginFrame()
        {
            for (int i = 0; i < _list.Count; i++)
            {
                _list[i].Touched = false;
            }
        }

        /// <summary>Shows a shielded or open mark directly on the boss's 3D body at <paramref name="worldPosition"/>.</summary>
        public void Show(string id, BodyZoneKind kind, Vector3 worldPosition, float size, bool emphasized = false)
        {
            if (!_marks.TryGetValue(id, out Mark mark))
            {
                mark = CreateMark(id, kind);
                _marks.Add(id, mark);
                _list.Add(mark);
            }
            else if (mark.Kind != kind)
            {
                ConfigureMeshes(mark, kind);
                mark.Kind = kind;
            }

            mark.Touched = true;
            mark.Active = true;
            mark.Emphasized = emphasized;
            mark.WorldPosition = worldPosition;
            if (!mark.Root.activeSelf)
            {
                mark.Root.SetActive(true);
            }

            Camera view = Camera.main;
            Quaternion facing = view != null ? view.transform.rotation : Quaternion.identity;
            // Nudge slightly toward the camera so the mark sits cleanly on the body surface without z-fighting.
            Vector3 towardCamera = view != null ? (view.transform.position - worldPosition).normalized * 0.28f : Vector3.zero;
            float pulse = kind == BodyZoneKind.Open
                ? 1f + (emphasized ? 0.14f : 0.06f) * Mathf.Sin(Time.time * (emphasized ? 8f : 4.5f))
                : 1f;
            float scale = Mathf.Max(0.05f, size) * (emphasized ? 1.25f : 1f) * pulse;
            mark.Root.transform.SetPositionAndRotation(worldPosition + towardCamera, facing);
            mark.Root.transform.localScale = Vector3.one * scale;
            ApplyStyle(mark);
        }

        public void EndFrame()
        {
            int open = 0;
            int shielded = 0;
            for (int i = 0; i < _list.Count; i++)
            {
                Mark mark = _list[i];
                if (!mark.Touched)
                {
                    mark.Active = false;
                    if (mark.Root.activeSelf)
                    {
                        mark.Root.SetActive(false);
                    }
                }
                else if (mark.Kind == BodyZoneKind.Open)
                {
                    open++;
                }
                else
                {
                    shielded++;
                }
            }

            ActiveOpenCount = open;
            ActiveShieldedCount = shielded;
        }

        Mark CreateMark(string id, BodyZoneKind kind)
        {
            var root = new GameObject("Mark_" + id);
            root.transform.SetParent(transform, false);
            var layers = new Renderer[3];
            for (int i = 0; i < layers.Length; i++)
            {
                var layer = new GameObject("Layer_" + i, typeof(MeshFilter), typeof(MeshRenderer));
                layer.transform.SetParent(root.transform, false);
                layer.transform.localPosition = new Vector3(0f, 0f, -0.02f * i);
                var r = layer.GetComponent<MeshRenderer>();
                r.sharedMaterial = _material;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.sortingOrder = 10 + i;
                layers[i] = r;
            }

            var mark = new Mark { Id = id, Kind = kind, Root = root, Layers = layers };
            ConfigureMeshes(mark, kind);
            return mark;
        }

        static void ConfigureMeshes(Mark mark, BodyZoneKind kind)
        {
            if (kind == BodyZoneKind.Shielded)
            {
                SetLayer(mark.Layers[0], BossMarkShapes.HexShieldMesh(), 1.18f);
                SetLayer(mark.Layers[1], BossMarkShapes.HexShieldMesh(), 1.0f);
                SetLayer(mark.Layers[2], BossMarkShapes.ShieldRibMesh(), 0.88f);
            }
            else
            {
                SetLayer(mark.Layers[0], BossMarkShapes.OpenApertureMesh(), 1.16f);
                SetLayer(mark.Layers[1], BossMarkShapes.OpenApertureMesh(), 1.0f);
                SetLayer(mark.Layers[2], BossMarkShapes.OpenCoreMesh(), 0.34f);
            }
        }

        static void SetLayer(Renderer renderer, Mesh mesh, float scale)
        {
            renderer.GetComponent<MeshFilter>().sharedMesh = mesh;
            renderer.transform.localScale = Vector3.one * scale;
        }

        void ApplyStyle(Mark mark)
        {
            if (mark.Kind == BodyZoneKind.Shielded)
            {
                SetColor(mark.Layers[0], ShieldInk, 0.88f);
                SetColor(mark.Layers[1], ShieldPlate, 0.90f);
                SetColor(mark.Layers[2], ShieldRib, 0.95f);
            }
            else
            {
                float alpha = mark.Emphasized ? 1f : 0.9f;
                SetColor(mark.Layers[0], OpenInk, 0.88f * alpha);
                SetColor(mark.Layers[1], OpenRing, 0.96f * alpha);
                SetColor(mark.Layers[2], OpenCore, alpha);
            }
        }

        void SetColor(Renderer renderer, Color color, float alpha)
        {
            _block.SetColor(BaseColorId, color);
            _block.SetFloat(AlphaId, alpha);
            renderer.SetPropertyBlock(_block);
        }

        static Material FallbackMaterial()
        {
            if (_fallbackMaterial != null)
            {
                return _fallbackMaterial;
            }

            Shader shader = Shader.Find("Echo/Glow");
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            _fallbackMaterial = new Material(shader) { name = "BossBodyMarksFallback", hideFlags = HideFlags.DontSave };
            if (_fallbackMaterial.HasProperty("_SrcBlend"))
            {
                _fallbackMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                _fallbackMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                _fallbackMaterial.SetFloat("_ZWrite", 0f);
                _fallbackMaterial.renderQueue = 3000;
            }

            return _fallbackMaterial;
        }
    }
}
