using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>A painted figure that lives a little: its chest rises, its weight shifts, its feet stay where they are.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BreathingPicture : MaskableGraphic
    {
        const int Rows = 14;

        Texture2D _picture;
        float _time;

        public override Texture mainTexture => _picture != null ? _picture : s_WhiteTexture;

        public Texture2D Picture
        {
            get => _picture;
            set
            {
                if (_picture != value)
                {
                    _picture = value;
                    SetMaterialDirty();
                    SetVerticesDirty();
                }
            }
        }

        public void Breathe(float deltaTime)
        {
            _time += deltaTime;
            SetVerticesDirty();
        }

        /// <summary>Starts somewhere else in the breath, so that two never breathe as one.</summary>
        public void Shift(float seconds) => _time += seconds;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_picture == null)
            {
                return;
            }

            Rect rect = rectTransform.rect;
            float breath = Mathf.Sin(_time * 2.1f);
            float sway = Mathf.Sin(_time * 0.83f + 0.6f);
            for (int i = 0; i <= Rows; i++)
            {
                float v = (float)i / Rows;
                float chest = Mathf.SmoothStep(0f, 1f, (v - 0.3f) / 0.4f);
                float y = rect.yMin + rect.height * (v + chest * breath * 0.0035f);
                float x = rect.width * sway * 0.006f * v * v;
                float wide = 1f + 0.004f * breath * chest * (1f - Mathf.SmoothStep(0f, 1f, (v - 0.7f) / 0.2f));
                mesh.AddVert(new Vector3(rect.center.x + x - rect.width * 0.5f * wide, y), color, new Vector4(0f, v));
                mesh.AddVert(new Vector3(rect.center.x + x + rect.width * 0.5f * wide, y), color, new Vector4(1f, v));
                if (i > 0)
                {
                    int at = i * 2;
                    mesh.AddTriangle(at - 2, at, at + 1);
                    mesh.AddTriangle(at + 1, at - 1, at - 2);
                }
            }
        }
    }
}
