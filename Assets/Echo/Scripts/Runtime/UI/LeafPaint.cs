using UnityEngine;

namespace Echo.UI
{
    /// <summary>The colours of a painted leaf (<see cref="InkMesh.Leaf"/>).</summary>
    public readonly struct LeafPaint
    {
        public readonly Color Light;
        public readonly Color Dark;
        public readonly Color Rib;
        public readonly Color Ink;

        public LeafPaint(Color light, Color dark, Color rib, Color ink)
        {
            Light = light;
            Dark = dark;
            Rib = rib;
            Ink = ink;
        }

        public Color Vein => new Color(Rib.r, Rib.g, Rib.b, Rib.a * 0.5f);
    }
}
