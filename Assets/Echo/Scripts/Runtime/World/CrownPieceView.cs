using Echo.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.World
{
    /// <summary>
    /// What one sees of a piece of the crown that lies in the world: the broken piece itself, always with its face to the camera,
    /// in a light of its own that stands high above the place and draws petals up with it.
    /// </summary>
    public sealed class CrownPieceView : MonoBehaviour
    {
        const int Petals = 9;
        const float ColumnHeight = 9f;
        const float ColumnWidth = 1.5f;

        static Mesh _column;
        static Mesh _halo;
        static Mesh _petal;

        readonly Transform[] _petals = new Transform[Petals];
        CrownArt _art;
        Transform _piece;
        Transform _shine;
        Transform _beam;
        Light _light;
        SmallLight _glow;
        float _age, _size;

        /// <summary>Hides what <paramref name="shown"/> looks like now and puts a piece of the crown there instead.</summary>
        public static CrownPieceView Dress(GameObject shown, int piece)
        {
            CrownPieceView view = shown.GetComponentInChildren<CrownPieceView>(true);
            if (view == null)
            {
                foreach (Renderer old in shown.GetComponentsInChildren<Renderer>(true))
                {
                    old.enabled = false;
                }

                view = Create(shown.transform, piece);
                Vector3 scale = shown.transform.lossyScale;
                view.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
                view.gameObject.AddComponent<Standing>();
            }

            return view;
        }

        public static CrownPieceView Create(Transform parent, int piece)
        {
            var view = new GameObject($"Crown Piece {piece}").AddComponent<CrownPieceView>();
            view.transform.SetParent(parent, false);
            view.Build(piece);
            return view;
        }

        void Build(int piece)
        {
            _art = CrownArt.Load();
            _size = CrownArt.IsClasp(piece) ? _art.ClaspSize : _art.Size;
            _piece = Part("Piece", CrownArt.Of(_art.Models, piece), _art.Metal);
            _shine = Part("Shine", _halo != null ? _halo : _halo = Halo(), _art.Veil);
            _beam = Part("Light Above", _column != null ? _column : _column = Column(), _art.Veil);
            for (int i = 0; i < Petals; i++)
            {
                _petals[i] = Part("Petal", _petal != null ? _petal : _petal = Petal(), _art.Veil);
            }

            var lamp = new GameObject("Light");
            lamp.transform.SetParent(transform, false);
            _light = lamp.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = new Color(1f, 0.78f, 0.42f);
            _light.range = 8f;
            _light.shadows = LightShadows.None;
            _glow = lamp.AddComponent<SmallLight>();
            _glow.SetColor(new Color(1.6f, 1.15f, 0.5f));
            _glow.SetReach(8f);
            Show(0f, 0f, 0f, 0f);
        }

        Transform Part(string name, Mesh mesh, params Material[] materials)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(transform, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var drawn = part.GetComponent<MeshRenderer>();
            drawn.sharedMaterials = materials;
            drawn.enabled = mesh != null && materials.Length > 0 && materials[0] != null;
            drawn.receiveShadows = false;
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            return part.transform;
        }

        /// <param name="whole">How much of the piece is there, 0 to 1.</param>
        /// <param name="light">How strong its light is, 0 to 1.</param>
        /// <param name="height">Of its middle above the ground (m).</param>
        public void Show(float deltaTime, float whole, float light, float height)
        {
            bool any = whole > 0f || light > 0f;
            if (gameObject.activeSelf != any)
            {
                gameObject.SetActive(any);
            }

            if (!any)
            {
                return;
            }

            _age += deltaTime;
            Camera camera = Camera.main;
            Vector3 away = camera != null ? camera.transform.forward : Vector3.forward;
            Vector3 flat = new Vector3(away.x, 0f, away.z).normalized;
            Quaternion toCamera = Quaternion.LookRotation(flat.sqrMagnitude > 0.1f ? -flat : Vector3.back);
            float hover = height + 0.09f * Mathf.Sin(_age * 1.7f) * whole;
            var middle = new Vector3(0f, hover, 0f);

            // It turns to and fro, never away: the break is what one should see.
            _piece.localPosition = middle;
            _piece.rotation = toCamera * Quaternion.Euler(6f * Mathf.Sin(_age * 1.1f), 38f * Mathf.Sin(_age * 0.95f), 5f * Mathf.Sin(_age * 0.8f));
            _piece.localScale = Vector3.one * (_size * Mathf.Max(0.001f, whole));

            _shine.localPosition = middle;
            _shine.rotation = camera != null ? camera.transform.rotation : toCamera;
            _shine.localScale = Vector3.one * (light * (1.5f + 0.1f * Mathf.Sin(_age * 2.3f)));
            _beam.rotation = toCamera;
            _beam.localScale = new Vector3(ColumnWidth * light, ColumnHeight * Mathf.SmoothStep(0f, 1f, light), 1f);
            Petalled(light, hover, toCamera);

            _light.transform.localPosition = middle + toCamera * Vector3.forward * 0.8f;
            _light.intensity = light * (4.2f + 0.5f * Mathf.Sin(_age * 2.3f));
            _glow.Glow = light;
        }

        void Petalled(float light, float hover, Quaternion toCamera)
        {
            for (int i = 0; i < Petals; i++)
            {
                float way = Mathf.Repeat(_age * 0.2f + i * 0.382f, 1f);
                float turn = i * 2.4f + way * 5f;
                // From the ground round it, closer as they rise.
                float out_ = Mathf.Lerp(1.7f, 0.5f, Mathf.SmoothStep(0f, 1f, way * 1.4f)) * Mathf.Lerp(1.6f, 1f, light);
                float seen = light * Mathf.Sin(way * Mathf.PI);
                _petals[i].localPosition = new Vector3(Mathf.Cos(turn) * out_, way * (hover + 2.6f), Mathf.Sin(turn) * out_);
                _petals[i].rotation = toCamera * Quaternion.Euler(50f * Mathf.Sin(_age * 2f + i), 60f * Mathf.Sin(_age * 1.4f + i * 2f), _age * 70f + i * 60f);
                _petals[i].localScale = Vector3.one * (0.16f * seen);
            }
        }

        /// <summary>Upright, one wide and one high, brightest in the middle and gone at its edges and its top.</summary>
        static Mesh Column()
        {
            float[] x = { -0.5f, -0.16f, 0f, 0.16f, 0.5f };
            float[] across = { 0f, 0.45f, 1f, 0.45f, 0f };
            float[] y = { 0f, 0.05f, 0.4f, 1f };
            float[] up = { 0f, 0.5f, 0.3f, 0f };
            var at = new Vector3[x.Length * y.Length];
            var colours = new Color[at.Length];
            for (int i = 0; i < at.Length; i++)
            {
                int column = i % x.Length;
                int row = i / x.Length;
                at[i] = new Vector3(x[column], y[row], 0f);
                colours[i] = new Color(1f, 1f, 1f, across[column] * up[row]);
            }

            var corners = new int[(x.Length - 1) * (y.Length - 1) * 6];
            int n = 0;
            for (int row = 0; row < y.Length - 1; row++)
            {
                for (int column = 0; column < x.Length - 1; column++)
                {
                    int a = row * x.Length + column;
                    foreach (int corner in new[] { a, a + x.Length, a + 1, a + 1, a + x.Length, a + x.Length + 1 })
                    {
                        corners[n++] = corner;
                    }
                }
            }

            return Made("Crown Light Above", at, colours, corners);
        }

        /// <summary>A round shine, gone at its edge.</summary>
        static Mesh Halo()
        {
            const int around = 28;
            float[] rings = { 0.35f, 1f };
            float[] strong = { 0.26f, 0f };
            var at = new Vector3[1 + around * rings.Length];
            var colours = new Color[at.Length];
            colours[0] = new Color(1f, 1f, 1f, 0.6f);
            var corners = new int[around * 9];
            for (int i = 0; i < around; i++)
            {
                float turn = Mathf.PI * 2f * i / around;
                int next = (i + 1) % around;
                for (int r = 0; r < rings.Length; r++)
                {
                    int one = 1 + r * around + i;
                    at[one] = new Vector3(Mathf.Cos(turn) * rings[r], Mathf.Sin(turn) * rings[r], 0f);
                    colours[one] = new Color(1f, 1f, 1f, strong[r]);
                }

                int inner = 1 + i, innerNext = 1 + next, outer = 1 + around + i, outerNext = 1 + around + next;
                int[] part = { 0, innerNext, inner, inner, innerNext, outer, outer, innerNext, outerNext };
                part.CopyTo(corners, i * 9);
            }

            return Made("Crown Shine", at, colours, corners);
        }

        static Mesh Petal()
        {
            var at = new[] { new Vector3(0f, -1f, 0f), new Vector3(-0.55f, 0.1f, 0.12f), new Vector3(0f, 1f, 0f), new Vector3(0.55f, 0.1f, 0.12f) };
            var colours = new[] { new Color(1f, 1f, 1f, 0.95f), new Color(1f, 1f, 1f, 0.7f), new Color(1f, 1f, 1f, 0.95f), new Color(1f, 1f, 1f, 0.7f) };
            return Made("Crown Petal", at, colours, new[] { 0, 1, 2, 0, 2, 3 });
        }

        static Mesh Made(string name, Vector3[] at, Color[] colours, int[] corners)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave, vertices = at, colors = colours, triangles = corners };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>For a piece that somebody else brings and takes away: it simply stands there.</summary>
        sealed class Standing : MonoBehaviour
        {
            readonly CrownPieceState _state = new CrownPieceState();
            CrownPieceView _view;
            float _ground;

            void OnEnable()
            {
                _view = GetComponent<CrownPieceView>();
                _state.Call(0f);
                _ground = CrownPiece.Ground(transform.parent.position).y;
            }

            void LateUpdate()
            {
                _state.Tick(Time.deltaTime, false);
                CrownArt art = CrownArt.Load();
                Vector3 at = transform.parent.position;
                transform.SetPositionAndRotation(new Vector3(at.x, _ground, at.z), Quaternion.identity);
                // Never quite out, or it would switch itself off.
                _view.Show(Time.deltaTime, _state.Whole, Mathf.Max(0.02f, _state.Light), CrownPiece.HeightOf(_state, art));
            }
        }
    }
}
