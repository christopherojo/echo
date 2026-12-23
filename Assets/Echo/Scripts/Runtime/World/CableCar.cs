using UnityEngine;

namespace Echo.World
{
    /// <summary>A car that travels a sagging cable from one end to the other and back. Scenery: nobody can board it.</summary>
    public sealed class CableCar : MonoBehaviour
    {
        [SerializeField] Vector3 _from;
        [SerializeField] Vector3 _to;

        [Tooltip("How far the cable hangs down in the middle (m).")]
        [SerializeField, Min(0f)] float _sag;

        [Tooltip("One way (s).")]
        [SerializeField, Min(1f)] float _crossing = 40f;

        [Tooltip("Where it starts on its way there and back (0-1).")]
        [SerializeField, Range(0f, 1f)] float _start;

        void Update() => transform.position = At(_from, _to, _sag, Share(Time.time / (_crossing * 2f) + _start));

        /// <summary>How far along the cable it is (0-1) after this many trips there and back: it slows into both ends.</summary>
        public static float Share(float trips) => 0.5f - 0.5f * Mathf.Cos(trips * 2f * Mathf.PI);

        /// <summary>The point this far along (0-1) a cable that hangs down in the middle.</summary>
        public static Vector3 At(Vector3 from, Vector3 to, float sag, float share) =>
            Vector3.Lerp(from, to, share) + Vector3.down * (sag * 4f * share * (1f - share));
    }
}
