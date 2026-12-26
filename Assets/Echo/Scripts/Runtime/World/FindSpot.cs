using UnityEngine;

namespace Echo.World
{
    /// <summary>Where one of a stage's things to find is, near the ground, and how it is kept.</summary>
    public readonly struct FindSpot
    {
        public FindSpot(float x, float y, float z, FindKind kind = FindKind.Open)
        {
            At = new Vector3(x, y, z);
            Kind = kind;
        }

        public Vector3 At { get; }
        public FindKind Kind { get; }
    }
}
