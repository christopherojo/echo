using UnityEngine;

namespace Echo.World
{
    /// <summary>Something the party has to do before a <see cref="SealedGate"/> opens. Once done it stays done.</summary>
    public abstract class Seal : MonoBehaviour
    {
        public abstract bool IsDone { get; }

        /// <summary>What to tell the party about it now; nothing if nobody is near.</summary>
        public abstract string Hint { get; }
    }
}
