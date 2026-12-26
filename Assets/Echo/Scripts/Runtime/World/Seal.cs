using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Something the party has to do before a <see cref="SealedGate"/> opens. Once done it stays done. What there is to do shows
    /// on the thing itself, never in words.
    /// </summary>
    public abstract class Seal : MonoBehaviour
    {
        public abstract bool IsDone { get; }

        /// <summary>Where its light sets out for the gate once it is broken.</summary>
        public virtual Vector3 Heart => transform.position;
    }
}
