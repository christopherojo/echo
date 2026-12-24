using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>A number in the drawn numerals, as high as its rect. Built from the number itself, so counting makes no garbage.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class NumeralGraphic : MaskableGraphic
    {
        /// <summary>From one numeral to the next, as a share of their height; the cells are wider and overlap.</summary>
        const float Step = 0.535f;
        const float Cell = 0.64f;

        Texture2D _strip;
        int _value;
        float _pivot = 0.5f;

        public override Texture mainTexture => _strip != null ? _strip : s_WhiteTexture;

        public int Value
        {
            get => _value;
            set
            {
                value = Mathf.Max(0, value);
                if (_value != value)
                {
                    _value = value;
                    SetVerticesDirty();
                }
            }
        }

        /// <param name="pivot">0: starts at the rect's middle and goes right; 1: ends there; 0.5: around it.</param>
        public void Init(Texture2D strip, float pivot)
        {
            _strip = strip;
            _pivot = pivot;
            raycastTarget = false;
            SetAllDirty();
        }

        public static int Digits(int value)
        {
            int digits = 1;
            while (value >= 10)
            {
                value /= 10;
                digits++;
            }

            return digits;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_strip == null)
            {
                return;
            }

            float high = rectTransform.rect.height;
            int digits = Digits(_value);
            float whole = digits * Step * high;
            // A soft dark edge below, so that they read on any picture.
            Color shadow = InkUi.Night;
            shadow.a = color.a * 0.6f;
            Write(mesh, digits, whole, high, new Vector2(high * 0.02f, -high * 0.045f), shadow);
            Write(mesh, digits, whole, high, Vector2.zero, color);
        }

        void Write(VertexHelper mesh, int digits, float whole, float high, Vector2 shift, Color tint)
        {
            int left = _value;
            for (int i = digits - 1; i >= 0; i--)
            {
                int digit = left % 10;
                left /= 10;
                float middle = -whole * _pivot + (i + 0.5f) * Step * high + shift.x;
                float x = Cell * 0.5f * high;
                float y = high * 0.5f;
                int first = mesh.currentVertCount;
                mesh.AddVert(new Vector3(middle - x, -y + shift.y), tint, new Vector4(digit * 0.1f, 0f));
                mesh.AddVert(new Vector3(middle - x, y + shift.y), tint, new Vector4(digit * 0.1f, 1f));
                mesh.AddVert(new Vector3(middle + x, y + shift.y), tint, new Vector4(digit * 0.1f + 0.1f, 1f));
                mesh.AddVert(new Vector3(middle + x, -y + shift.y), tint, new Vector4(digit * 0.1f + 0.1f, 0f));
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first + 2, first + 3, first);
            }
        }
    }
}
