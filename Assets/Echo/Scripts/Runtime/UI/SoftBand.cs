using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>An upright band of one colour behind words, even in the middle and fading out softly towards its sides.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SoftBand : MaskableGraphic
    {
        const int Steps = 10;

        /// <summary>How much of the width at either side fades.</summary>
        float _soft = 0.25f;

        public static SoftBand Create(Transform parent, Color color, float width, float height, float fade)
        {
            var band = InkUi.Child<SoftBand>("Band", parent);
            InkUi.Place(band, 0f, 0f, width + 2f * fade, height);
            band._soft = fade / (width + 2f * fade);
            band.color = color;
            band.raycastTarget = false;
            return band;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect all = GetPixelAdjustedRect();
            for (int i = 0; i <= Steps; i++)
            {
                float step = (float)i / Steps;
                Line(mesh, all, step * _soft, Mathf.SmoothStep(0f, 1f, step));
            }

            for (int i = Steps; i >= 0; i--)
            {
                float step = (float)i / Steps;
                Line(mesh, all, 1f - step * _soft, Mathf.SmoothStep(0f, 1f, step));
            }

            for (int i = 0; i + 3 < mesh.currentVertCount; i += 2)
            {
                mesh.AddTriangle(i, i + 1, i + 3);
                mesh.AddTriangle(i, i + 3, i + 2);
            }
        }

        void Line(VertexHelper mesh, Rect all, float share, float strength)
        {
            Color shade = color;
            shade.a *= strength;
            float x = Mathf.Lerp(all.xMin, all.xMax, share);
            mesh.AddVert(new Vector3(x, all.yMin), shade, Vector2.zero);
            mesh.AddVert(new Vector3(x, all.yMax), shade, Vector2.up);
        }
    }
}
