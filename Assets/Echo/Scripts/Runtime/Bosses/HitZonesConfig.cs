using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// How every boss shows where it can be hurt (docs/design/WHERE_TO_HIT.md): the light inside gets out of an open part, and a blow on
    /// a shield sends a ring of light along it. Looks only; what a blow does is in each boss's own config.
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Hit Zones Config")]
    public sealed class HitZonesConfig : ScriptableObject
    {
        [Header("The light inside an open part")]
        [Tooltip("How bright a part shines that can always be struck (a flank while the boss is on its guard). An opening is 1.")]
        [Range(0f, 1f)] public float Guarded = 0.35f;

        [Tooltip("How long the light takes to come out, and to go in again (s).")]
        [Min(0.01f)] public float OpenTime = 0.16f;
        [Min(0.01f)] public float ShutTime = 0.3f;

        [Tooltip("One slow breath (s), and how much brighter it is at its height than at its lowest (share).")]
        [Min(0.4f)] public float BreathTime = 2.2f;
        [Range(0f, 1f)] public float BreathDepth = 0.26f;

        [Tooltip("How dull the light in a shut part is (0: as bright as ever, 1: out).")]
        [Range(0f, 1f)] public float Dull = 0.62f;

        [Header("The moment it opens")]
        [Tooltip("How much brighter it flares (share), for how long (s), and the least time between two flares: never more than three flashes in a second.")]
        [Min(0f)] public float Flare = 1.1f;
        [Min(0.05f)] public float FlareTime = 0.5f;
        [Min(0.34f)] public float FlareRest = 0.8f;
        [Range(0f, 1f)] public float OpenVolume = 0.55f;
        [Range(0f, 1f)] public float ShutVolume = 0.35f;

        [Header("Somebody close enough to strike it")]
        [Tooltip("From how far away (m, on the ground) the light answers, by how much (share), and how fast (s).")]
        [Min(0f)] public float NearDistance = 3.4f;
        [Min(0f)] public float NearLight = 0.3f;
        [Min(0.01f)] public float NearTime = 0.25f;

        [Header("Seams, and how the boss wears down")]
        [Tooltip("How many pieces the shell breaks into over the reach of the light.")]
        [Min(0.5f)] public float Pieces = 1.9f;
        [Tooltip("How wide the seams gape at the part, in pieces: while the boss is fresh, and on its last legs.")]
        [Range(0f, 1f)] public float SeamFresh = 0.13f;
        [Range(0f, 1f)] public float SeamWorn = 0.24f;
        [Tooltip("How much further the light reaches, and how much brighter it is, on its last legs (shares).")]
        [Min(0f)] public float WornReach = 0.3f;
        [Min(0f)] public float WornLight = 0.3f;

        [Header("Slivers of light that stream out")]
        [Tooltip("In a second out of a wide open part, and at once as it opens.")]
        [Min(0f)] public float Slivers = 16f;
        [Min(0)] public int SliversAtOnce = 22;
        [Tooltip("How far they fly (in reaches of the light) and for how long (s).")]
        [Min(0f)] public float SliverFlight = 1.3f;
        [Min(0.05f)] public float SliverLife = 0.9f;

        [Header("A blow on a shield")]
        [Tooltip("How long its ring runs (s), how far (m), and how wide its bright front is (m).")]
        [Min(0.05f)] public float RingTime = 0.45f;
        [Min(0.1f)] public float RingReach = 3.4f;
        [Min(0.01f)] public float RingWidth = 0.4f;
        [Tooltip("Cold sparks thrown back at whoever struck it.")]
        [Min(0)] public int Sparks = 9;
    }
}
