using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Story
{
    /// <summary>
    /// One layer of a panel: a picture somewhere in the panel's box, cut off at the panel's corners. Cut here and not with a
    /// mask, so its edge is as sharp as the ink on it. What the shader needs besides goes along with every corner.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class StoryCut : MaskableGraphic
    {
        static readonly List<Vector2> Cut = new List<Vector2>(16);
        static readonly List<Vector2> Next = new List<Vector2>(16);

        Texture2D _picture;
        Vector2[] _shape = System.Array.Empty<Vector2>();
        Rect _box;
        bool _adds;
        Vector2 _centre;
        Vector2 _size;
        float _wipe = 1f;

        public override Texture mainTexture => _picture != null ? _picture : s_WhiteTexture;

        /// <param name="shape">The panel's corners on the page, counter-clockwise.</param>
        /// <param name="picture">Null for plain colour.</param>
        public void Init(Vector2[] shape, Rect box, Texture2D picture, bool adds, Material material)
        {
            _shape = shape;
            _box = box;
            _picture = picture;
            _adds = adds;
            _centre = box.center;
            _size = box.size;
            raycastTarget = false;
            this.material = material;
            SetAllDirty();
        }

        /// <param name="place">Shift in shares of the box, and size: 1 just covers the box.</param>
        /// <param name="wipe">How far the brush has opened the panel, 1 = open.</param>
        public void Set(Vector3 place, float alpha, float wipe)
        {
            if (_picture != null)
            {
                float cover = Mathf.Max(_box.width / _picture.width, _box.height / _picture.height) * place.z;
                _size = new Vector2(_picture.width, _picture.height) * cover;
                _centre = _box.center + new Vector2(place.x * _box.width, place.y * _box.height);
            }

            _wipe = wipe;
            Color tint = color;
            tint.a = alpha;
            color = tint;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (color.a <= 0f || _shape.Length < 3 || _size.x <= 0f || _size.y <= 0f)
            {
                return;
            }

            Vector2 low = _centre - _size * 0.5f;
            Cut.Clear();
            Cut.Add(low);
            Cut.Add(low + new Vector2(_size.x, 0f));
            Cut.Add(low + _size);
            Cut.Add(low + new Vector2(0f, _size.y));
            for (int i = 0; i < _shape.Length && Cut.Count > 0; i++)
            {
                KeepLeftOf(_shape[i], _shape[(i + 1) % _shape.Length]);
            }

            for (int i = 0; i < Cut.Count; i++)
            {
                var corner = UIVertex.simpleVert;
                corner.position = Cut[i];
                corner.color = color;
                corner.uv0 = new Vector2((Cut[i].x - low.x) / _size.x, (Cut[i].y - low.y) / _size.y);
                corner.uv1 = Ink(Cut[i], _box, _wipe, _adds);
                mesh.AddVert(corner);
                if (i > 1)
                {
                    mesh.AddTriangle(0, i - 1, i);
                }
            }
        }

        /// <summary>What the story shader reads: along and across the brush's way (page units), how far it is, and whether this is light.</summary>
        internal static Vector4 Ink(Vector2 at, Rect box, float wipe, bool adds)
        {
            bool wide = box.width >= box.height;
            float along = wide ? (at.x - box.xMin) / box.width : (box.yMax - at.y) / box.height;
            float across = (wide ? at.y : at.x) / 100f;
            return new Vector4(along, across, wipe, adds ? 1f : 0f);
        }

        static void KeepLeftOf(Vector2 from, Vector2 to)
        {
            Next.Clear();
            Vector2 edge = to - from;
            for (int i = 0; i < Cut.Count; i++)
            {
                Vector2 a = Cut[i];
                Vector2 b = Cut[(i + 1) % Cut.Count];
                float sideA = edge.x * (a.y - from.y) - edge.y * (a.x - from.x);
                float sideB = edge.x * (b.y - from.y) - edge.y * (b.x - from.x);
                if (sideA >= 0f)
                {
                    Next.Add(a);
                }

                if (sideA >= 0f != sideB >= 0f)
                {
                    Next.Add(Vector2.Lerp(a, b, sideA / (sideA - sideB)));
                }
            }

            Cut.Clear();
            Cut.AddRange(Next);
        }
    }
}
