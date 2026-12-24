using System.Collections.Generic;
using UnityEngine;

namespace Echo.World
{
    /// <summary>A light that moves about, or comes and goes, in a stage with a <see cref="Dusk"/>.</summary>
    public sealed class SmallLight : MonoBehaviour
    {
        static readonly List<SmallLight> All = new List<SmallLight>();

        [SerializeField, ColorUsage(false, true)] Color _color = new Color(0.8f, 0.4f, 1.5f);
        [SerializeField, Min(0f)] float _reach = 5f;

        public static IReadOnlyList<SmallLight> Everywhere => All;
        public float Reach => _reach;
        public Color Color => _color;

        /// <summary>Updates this light's reach radius in metres at runtime.</summary>
        public void SetReach(float reach)
        {
            if (float.IsNaN(reach) || float.IsInfinity(reach))
            {
                return;
            }

            _reach = Mathf.Max(0f, reach);
        }

        /// <summary>Updates this light's HDR tint color at runtime.</summary>
        public void SetColor(Color color)
        {
            _color = color;
        }

        /// <summary>0 out, 1 as bright as it gets.</summary>
        public float Glow { get; set; } = 1f;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
    }
}
