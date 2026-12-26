using System;
using UnityEngine;

namespace Echo.Awakening
{
    /// <summary>How one wave of the orchard fight comes. The wave config beside it counts everybody who comes for two players.</summary>
    [Serializable]
    public struct OrchardWave
    {
        [Tooltip("For one player only so many blades come, and no roller.")]
        [Min(0)] public int BladesAlone;
        [Min(0)] public int ShootersAlone;

        [Tooltip("For two, so many wait outside ...")]
        [Min(0)] public int BladesLater;
        [Min(0)] public int ShootersLater;

        [Tooltip("... until only so many of the others are left.")]
        [Min(0)] public int WhenLeft;
    }

    /// <summary>How the enemies in the orchard fight together against two players. Against one they come as single fighters.</summary>
    [CreateAssetMenu(menuName = "Echo/Orchard Pack Config", fileName = "OrchardPack")]
    public sealed class OrchardPackConfig : ScriptableObject
    {
        [Tooltip("One entry for each wave of the orchard's wave config.")]
        public OrchardWave[] Waves =
        {
            new OrchardWave { BladesAlone = 2, BladesLater = 2, WhenLeft = 1 },
            new OrchardWave { BladesAlone = 1, ShootersAlone = 1, BladesLater = 1, ShootersLater = 1, WhenLeft = 2 },
        };

        [Header("Whoever strikes one of them gets another at their back")]
        [Tooltip("The other runs round to behind them, to this distance (m) ...")]
        [Min(1f)] public float CoverRadius = 2.6f;

        [Tooltip("... this many times faster than it walks (players run twice as fast as it walks) ...")]
        [Min(1f)] public float CoverHaste = 1.7f;

        [Tooltip("... for so long at most (s).")]
        [Min(0.1f)] public float CoverRun = 1.5f;

        [Tooltip("Then it goes for them, although another may be at it too, for this long (s).")]
        [Min(0.1f)] public float CoverStay = 2.4f;

        [Tooltip("The blows of two never start closer together than this (s): each can be answered.")]
        [Min(0f)] public float Spacing = 0.55f;

        [Tooltip("After that nobody does it again for so long (s).")]
        [Min(0f)] public float CoverRest = 1.6f;
    }
}
