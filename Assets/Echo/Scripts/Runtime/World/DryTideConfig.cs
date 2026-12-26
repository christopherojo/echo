using UnityEngine;

namespace Echo.World
{
    /// <summary>The remembered tide that sweeps the dry channels between Saltcoast's islands (docs/gameplay/saltcoast, beat 05).</summary>
    [CreateAssetMenu(menuName = "Echo/Dry Tide Config", fileName = "DryTide")]
    public sealed class DryTideConfig : ScriptableObject
    {
        [Tooltip("The wave swells out in the sea and rolls in for this long before it is in the channel (s). To see it coming.")]
        [Min(0.05f)] public float WarningTime = 0.90f;

        [Tooltip("How long it takes to cross (s). The only time it hits.")]
        [Min(0.05f)] public float SweepTime = 1.10f;

        [Tooltip("It rolls out of the channel and sinks in this time (s).")]
        [Min(0.05f)] public float FallTime = 0.50f;

        [Tooltip("Dry ground until the next one rises (s). Faster and more frequent (PT-27).")]
        [Min(0f)] public float DryTime = 1.50f;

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
