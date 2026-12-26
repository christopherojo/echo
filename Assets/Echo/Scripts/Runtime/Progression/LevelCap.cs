using System;
using UnityEngine;

namespace Echo.Progression
{
    /// <summary>One step of the journey: how high the party can grow once the boss of a stage is beaten.</summary>
    [Serializable]
    public struct LevelCap
    {
        [Tooltip("Scene of the stage whose boss it takes. Every stage after it has the cap from the start.")]
        public string AfterStage;

        [Tooltip("The highest shared level from then on.")]
        [Min(2)] public int Level;
    }
}
