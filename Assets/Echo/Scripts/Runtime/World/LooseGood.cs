using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// A crate, barrel or basket that was modelled in one piece with the land and has been cut out of it again as the model came in.
    /// Whatever carries this can be broken (<see cref="BreakableCrateInstaller"/>), whatever it is called and wherever it hangs.
    /// </summary>
    public sealed class LooseGood : MonoBehaviour
    {
        [Tooltip("The room it takes up, as it stands itself.")]
        [SerializeField] Bounds _box;

        public Bounds Box => _box;

        public void Fit(Bounds box) => _box = box;
    }
}
