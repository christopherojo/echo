using UnityEngine;

namespace Echo.World
{
    /// <summary>Tuning for the salt pans: the tide that still runs over them, their three seals, the ropeway and the deep water.</summary>
    [CreateAssetMenu(menuName = "Echo/Salt Pans Config", fileName = "SaltPans")]
    public sealed class SaltPansConfig : ScriptableObject
    {
        [Header("The tide: waves that run over all the low ground")]
        [Tooltip("How fast a wave runs (m/s). Players run at 7.")]
        [Min(0.1f)] public float TideSpeed = 8f;

        [Tooltip("One player: a new wave sets out this often (s).")]
        [Min(0.5f)] public float TideEvery = 15f;

        [Tooltip("Two players: this often (s).")]
        [Min(0.5f)] public float TideEveryTogether = 11f;

        [Tooltip("Each seal that is broken multiplies that time by this.")]
        [Range(0.1f, 1f)] public float TideQuicken = 0.86f;

        [Tooltip("Half a wave's thickness, a player's own included (m).")]
        [Min(0f)] public float TideHalfWidth = 0.75f;

        [Tooltip("Feet at least this far above the low ground are clear of it (m). A jump is 1.6 high.")]
        [Min(0f)] public float TideHeight = 0.8f;

        [Tooltip("It stands up, and sinks away again, over this many metres at the two ends of its way.")]
        [Min(0.1f)] public float TideRise = 7f;

        [Min(0f)] public float TideDamage = 12f;

        [Tooltip("It throws players along this fast (m/s).")]
        [Min(0f)] public float TideKnockback = 11f;

        [Tooltip("What it does to an enemy that is after somebody. The others have dug in.")]
        [Min(0f)] public float TideEnemyDamage = 22f;

        [Header("The wreck's bell: every toll calls the next boarding party")]
        [Min(1)] public int Tolls = 3;
        [Min(1)] public int TollsTogether = 4;

        [Tooltip("The bell has to hang still this long before a blow counts again (s).")]
        [Min(0f)] public float TollRest = 7f;

        [Header("The pump mill's two valves")]
        [Tooltip("Two players hold both at once for this long in all (s).")]
        [Min(0.1f)] public float ValveTimeTogether = 20f;

        [Tooltip("While one of the two is let go, it loses this many seconds of that each second.")]
        [Min(0f)] public float ValveRunBack = 0.35f;

        [Tooltip("One player holds each for this long, one after the other (s).")]
        [Min(0.1f)] public float ValveTime = 5f;

        [Tooltip("Someone within this of its middle holds a valve, also in the air (m).")]
        [Min(0.1f)] public float ValveRadius = 1.7f;

        [Header("The ropeway")]
        [Tooltip("The baskets go on by one place in this time (s) ...")]
        [Min(0.1f)] public float RopeStep = 5.6f;

        [Tooltip("... and then hang still for this long (s).")]
        [Min(0f)] public float RopeRest = 1.8f;

        [Header("Deep water")]
        [Tooltip("Someone this far under the low ground has gone in (m).")]
        [Min(0.1f)] public float DeepDepth = 1.3f;
        [Min(0f)] public float DeepDamage = 12f;

        [Tooltip("Solid ground reaches this far around a place where they may be put down again (m).")]
        [Min(0f)] public float FirmReach = 0.75f;

        [Header("Messages")]
        [Tooltip("How long news stays up (s).")]
        [Min(0f)] public float MessageTime = 4f;

        [Tooltip("Anyone this near a seal is told how it works (m).")]
        [Min(0f)] public float HintRange = 9f;
    }
}
