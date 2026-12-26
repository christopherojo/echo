using System.Collections.Generic;
using Echo.Combat;
using Echo.Enemies;
using UnityEngine;

namespace Echo.Player
{
    /// <summary>
    /// Draws a fading ribbon behind the blade during each cut, so the shape of a swing reads from the game camera. The
    /// ribbon glows in the player's echo colour (PlayerController's property block reaches it like the other glows). On an
    /// enemy it follows that enemy's strikes, in its material's own colour.
    /// </summary>
    public sealed class SwordTrail : MonoBehaviour
    {
        [Tooltip("The model's sword, which the base and tip points are relative to.")]
        [SerializeField] Transform _sword;

        [Tooltip("Where the trail starts on the blade (sword space).")]
        [SerializeField] Vector3 _basePoint;

        [Tooltip("The blade's tip (sword space).")]
        [SerializeField] Vector3 _tipPoint;

        [SerializeField] Material _material;

        [Tooltip("How long a stretch of trail lasts (s).")]
        [Min(0.02f)] [SerializeField] float _lifetime = 0.16f;

        readonly List<Vector3> _bases = new List<Vector3>();
        readonly List<Vector3> _tips = new List<Vector3>();
        readonly List<float> _alphas = new List<float>();
        readonly List<Vector3> _vertices = new List<Vector3>();
        readonly List<Color> _colors = new List<Color>();
        readonly List<int> _triangles = new List<int>();
        PlayerCombat _combat;
        Enemy _enemy;
        SwordTrailBuffer _buffer;
        Transform _ribbon;
        Mesh _mesh;

        /// <summary>What the sword is drawn with.</summary>
        public Renderer[] Blade => _sword != null ? _sword.GetComponentsInChildren<Renderer>() : new Renderer[0];

        /// <summary>Where the hand holds it, and the blade's tip, in the world, as posed this frame.</summary>
        public Vector3 Grip => _sword != null ? _sword.position : transform.position;
        public Vector3 Tip => _sword != null ? _sword.TransformPoint(_tipPoint) : transform.position;

        void Awake()
        {
            _combat = GetComponent<PlayerCombat>();
            _enemy = GetComponent<Enemy>();
            _buffer = new SwordTrailBuffer(_lifetime);
            var ribbon = new GameObject("Sword Trail");
            _ribbon = ribbon.transform;
            _ribbon.SetParent(transform, false);
            _mesh = new Mesh { name = "Sword Trail" };
            _mesh.MarkDynamic();
            ribbon.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var meshRenderer = ribbon.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = _material;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
        }

        void LateUpdate()
        {
            if (_sword == null || _combat == null && _enemy == null)
            {
                return;
            }

            float now = Time.time;
            if (_combat != null ? SwordTrailBuffer.ShouldEmit(_combat.Combo) : _enemy.IsSwinging)
            {
                _buffer.Add(_sword.TransformPoint(_basePoint), _sword.TransformPoint(_tipPoint), now);
            }

            _buffer.Prune(now);
            Rebuild(now);
        }

        void Rebuild(float now)
        {
            _mesh.Clear();
            int rows = _buffer.Build(now, _bases, _tips, _alphas);
            if (rows < 2)
            {
                return;
            }

            _vertices.Clear();
            _colors.Clear();
            _triangles.Clear();
            for (int i = 0; i < rows; i++)
            {
                _vertices.Add(_ribbon.InverseTransformPoint(_bases[i]));
                _vertices.Add(_ribbon.InverseTransformPoint(_tips[i]));
                // Faint toward the blade's base, bright at the tip.
                _colors.Add(new Color(1f, 1f, 1f, _alphas[i] * 0.25f));
                _colors.Add(new Color(1f, 1f, 1f, _alphas[i]));
                if (i > 0)
                {
                    int a = (i - 1) * 2;
                    _triangles.Add(a);
                    _triangles.Add(a + 1);
                    _triangles.Add(a + 2);
                    _triangles.Add(a + 2);
                    _triangles.Add(a + 1);
                    _triangles.Add(a + 3);
                }
            }

            _mesh.SetVertices(_vertices);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_triangles, 0);
            _mesh.RecalculateBounds();
        }
    }
}
