using System.Collections.Generic;
using Echo.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Bosses
{
    /// <summary>The ribbon behind the double's blade, like the one behind yours.</summary>
    public sealed class DoubleTrail : MonoBehaviour
    {
        [SerializeField] Material _material;
        [Min(0.02f)] [SerializeField] float _lifetime = 0.17f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        readonly List<Vector3> _bases = new List<Vector3>(), _tips = new List<Vector3>(), _vertices = new List<Vector3>();
        readonly List<float> _alphas = new List<float>();
        readonly List<Color> _colors = new List<Color>();
        readonly List<int> _triangles = new List<int>();
        SwordTrailBuffer _buffer;
        MaterialPropertyBlock _block;
        MeshRenderer _renderer;
        Mesh _mesh;
        float _strength = 1f;

        void Ready()
        {
            if (_mesh != null)
            {
                return;
            }

            _buffer = new SwordTrailBuffer(_lifetime);
            _block = new MaterialPropertyBlock();
            _mesh = new Mesh { name = "Double Trail" };
            _mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = gameObject.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = _material;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
        }

        void OnDestroy() => Destroy(_mesh);

        /// <param name="alpha">Less for an echo's.</param>
        public void Dye(Color color, float alpha)
        {
            Ready();
            _strength = alpha;
            _block.SetColor(BaseColorId, color);
            _renderer.SetPropertyBlock(_block);
        }

        public void Forget()
        {
            Ready();
            _buffer.Clear();
            _mesh.Clear();
        }

        /// <summary>After the blade was posed for this frame.</summary>
        public void Follow(Vector3 grip, Vector3 tip, bool cuts)
        {
            Ready();
            float now = Time.time;
            if (cuts)
            {
                _buffer.Add(Vector3.Lerp(grip, tip, 0.25f), tip, now);
            }

            _buffer.Prune(now);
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
                _vertices.Add(transform.InverseTransformPoint(_bases[i]));
                _vertices.Add(transform.InverseTransformPoint(_tips[i]));
                _colors.Add(new Color(1f, 1f, 1f, _alphas[i] * 0.25f * _strength));
                _colors.Add(new Color(1f, 1f, 1f, _alphas[i] * _strength));
                if (i > 0)
                {
                    int a = (i - 1) * 2;
                    _triangles.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 });
                }
            }

            _mesh.SetVertices(_vertices);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_triangles, 0);
            _mesh.RecalculateBounds();
        }
    }
}
