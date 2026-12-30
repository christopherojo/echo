using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>Shows an <see cref="InkMesh"/> on a page. Whoever has drawn in it anew calls <see cref="Graphic.SetVerticesDirty"/>.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class InkDrawing : MaskableGraphic
    {
        public InkMesh Mesh { get; } = new InkMesh();

        /// <param name="x">Where the drawing's own zero lies, as in <see cref="InkUi.Place"/>.</param>
        public static InkDrawing Create(string name, Transform parent, float x, float y)
        {
            InkDrawing drawing = InkUi.Child<InkDrawing>(name, parent);
            InkUi.Place(drawing, x, y, 0f, 0f);
            drawing.raycastTarget = false;
            return drawing;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            for (int i = 0; i < Mesh.At.Count; i++)
            {
                mesh.AddVert(Mesh.At[i], Mesh.Tint[i] * color, Vector2.zero);
            }

            for (int i = 0; i < Mesh.Corners.Count; i += 3)
            {
                mesh.AddTriangle(Mesh.Corners[i], Mesh.Corners[i + 1], Mesh.Corners[i + 2]);
            }
        }
    }
}
