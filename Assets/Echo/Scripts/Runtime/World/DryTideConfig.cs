using UnityEngine;

namespace Echo.World
{
    /// <summary>The remembered tide that sweeps the dry channels between Saltcoast's islands (docs/gameplay/saltcoast, beat 05).</summary>
    [CreateAssetMenu(menuName = "Echo/Dry Tide Config", fileName = "DryTide")]
    public sealed class DryTideConfig : ScriptableObject
    {
        [Tooltip("The wave rises at the channel's edge and the arrows light for this long before it moves (s).")]
        [Min(0.05f)] public float WarningTime = 0.8f;

        [Tooltip("How long it takes to cross (s). The only time it hits.")]
        [Min(0.05f)] public float SweepTime = 1.6f;

        [Tooltip("It sinks away in this time (s).")]
        [Min(0.05f)] public float FallTime = 0.4f;

        [Tooltip("Dry ground until the next one rises (s). Crossing at a run takes about 1.2 s.")]
        [Min(0f)] public float DryTime = 2.6f;

        [Tooltip("The first waves only show what is coming.")]
        [Min(0)] public int HarmlessSweeps = 1;

        [Tooltip("Half the crest's thickness, across the channel (m).")]
        [Min(0f)] public float CrestHalfWidth = 0.15f;

        [Tooltip("Someone whose feet are higher than this clears it (m).")]
        [Min(0f)] public float CrestHeight = 0.6f;

        [Tooltip("Lost when it carries a player back. It never kills.")]
        [Min(0f)] public float Damage = 10f;

        [Tooltip("What it does to an enemy it throws over.")]
        [Min(0f)] public float EnemyDamage = 20f;
    }
}
