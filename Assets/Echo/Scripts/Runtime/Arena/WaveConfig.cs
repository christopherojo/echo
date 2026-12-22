using System;
using UnityEngine;

namespace Echo.Arena
{
    /// <summary>One wave of the arena encounter.</summary>
    [Serializable]
    public sealed class Wave
    {
        [Min(0)] public int Lungers = 2;
        [Min(0)] public int Spitters;

        [Tooltip("Spawns the mini-boss in this wave.")]
        public bool Boss;
    }

    /// <summary>Arena encounter tuning: the waves in order and the pauses between them.</summary>
    [CreateAssetMenu(menuName = "Echo/Wave Config", fileName = "Waves")]
    public sealed class WaveConfig : ScriptableObject
    {
        [Tooltip("Waves in order. The encounter is cleared when the last one is defeated.")]
        public Wave[] Waves =
        {
            new Wave { Lungers = 2 },
            new Wave { Lungers = 2, Spitters = 1 },
            new Wave { Lungers = 3, Spitters = 2 },
            new Wave { Lungers = 0, Boss = true },
        };

        [Tooltip("Pause between stepping on the start circle and the first wave (s).")]
        [Min(0f)] public float FirstWaveDelay = 2f;

        [Tooltip("Pause between waves (s).")]
        [Min(0f)] public float IntermissionTime = 3f;

        [Tooltip("How long the cleared / defeated banner shows before the start circle returns (s).")]
        [Min(0f)] public float ResultTime = 4f;

        [Tooltip("A living player within this distance of the start circle's centre starts the encounter (m).")]
        [Min(0.1f)] public float StartPadRadius = 1.5f;

        [Tooltip("Enemies skip a spawn point with a living player this close (m); if every point is that close, they take the farthest.")]
        [Min(0f)] public float SpawnClearance = 5f;

        [Tooltip("Banner shown when the last wave is defeated.")]
        public string ClearedBanner = "Arena cleared!";

        [Tooltip("On: the start circle returns after clearing, for another run. Off: a one-time encounter (levels).")]
        public bool RestartAfterClear = true;
    }
}
