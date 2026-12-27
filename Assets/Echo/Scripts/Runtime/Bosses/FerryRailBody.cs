using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>One piece of the ferry's rail in the world. It breaks once, and the pieces go overboard.</summary>
    public sealed class FerryRailBody : MonoBehaviour
    {
        [SerializeField] GameObject _whole;

        [Tooltip("What is left of it: two stumps and a frayed rope.")]
        [SerializeField] GameObject _stumps;
        [SerializeField] Collider _solid;

        public bool IsBroken => !_whole.activeSelf;

        public void Show(bool broken)
        {
            if (IsBroken == broken)
            {
                return;
            }

            _whole.SetActive(!broken);
            _stumps.SetActive(broken);
            _solid.enabled = !broken;
        }

        /// <param name="outward">Over the water.</param>
        public void Burst(Material debris, Vector3 outward, Color wood, Color dark)
        {
            for (int i = -1; i <= 1; i++)
            {
                ShardBurst.Spawn(debris, transform.position + transform.right * (i * 1.3f) + Vector3.up * 0.8f, outward + Vector3.up * 0.45f, wood, dark, 12, 7.5f, 0.24f);
            }
        }
    }
}
