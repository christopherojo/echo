using UnityEngine;

namespace Echo.World
{
    /// <summary>A rope between two things that move: a metre of it along z, stretched from one to the other.</summary>
    [DefaultExecutionOrder(300)]
    public sealed class StretchedRope : MonoBehaviour
    {
        [SerializeField] Transform _from;
        [SerializeField] Transform _to;

        /// <summary>Its far end is held here instead of where it is tied to. Null: nobody holds it.</summary>
        public Vector3? Hold { get; set; }

        void LateUpdate() => Stretch();

        /// <summary>Also for the builder, so that it already hangs right in the scene.</summary>
        public void Stretch()
        {
            Vector3 from = _from.position, way = (Hold ?? _to.position) - from;
            float far = way.magnitude;
            if (far > 0.01f)
            {
                transform.SetPositionAndRotation(from, Quaternion.LookRotation(way, Mathf.Abs(way.y) > far * 0.98f ? Vector3.forward : Vector3.up));
                transform.localScale = new Vector3(1f, 1f, far);
            }
        }
    }
}
