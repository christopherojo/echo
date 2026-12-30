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

        [Tooltip("While more than two stand on their feet, turning both tires whoever holds them: after so long their hands slip off (s).")]
        [Min(0.1f)] public float ValveGrip = 7f;

        [Tooltip("... and so long they rest until they can hold again (s). Whoever is relieved in time needs less.")]
        [Min(0.1f)] public float ValveGripBack = 4f;

        [Header("The ropeway")]
        [Tooltip("The baskets never stop. Each is where the one ahead of it was after this time (s): so often one comes by.")]
        [Min(0.1f)] public float RopeTurn = 6.6f;

        [Tooltip("So far before and after a corner their way bends (m).")]
        [Min(0f)] public float RopeRound = 1.8f;

        [Header("Deep water")]
        [Tooltip("Someone this far under the low ground has gone in (m).")]
        [Min(0.1f)] public float DeepDepth = 1.3f;

        [Tooltip("Solid ground reaches this far around a place where they may be put down again (m).")]
        [Min(0f)] public float FirmReach = 0.75f;

        [Header("What shows the way, without words")]
        [Tooltip("Something that wants to be struck or held glows once anyone is this near (m).")]
        [Min(0f)] public float CallRange = 20f;

        [Tooltip("A broken seal's light flies to the gate in this time (s).")]
        [Min(0.1f)] public float SealFlight = 1.4f;

        [Tooltip("The camera looks over to the gate for this long, as soon as nobody has an enemy after them (s).")]
        [Min(0.1f)] public float GateLook = 2f;

        [Tooltip("An enemy this near and after somebody puts that look off (m) ...")]
        [Min(0f)] public float LookClear = 16f;

        [Tooltip("... and after so long there is none (s).")]
        [Min(0f)] public float LookWaits = 25f;
    }
}
