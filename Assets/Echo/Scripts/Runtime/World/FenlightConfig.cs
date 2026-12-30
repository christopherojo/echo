using UnityEngine;

namespace Echo.World
{
    /// <summary>Fenlight's works: the flame the party carries, what it lights and burns, and the lagoon's water.</summary>
    [CreateAssetMenu(menuName = "Echo/Fenlight Config", fileName = "Fenlight")]
    public sealed class FenlightConfig : ScriptableObject
    {
        [Header("Taking the flame")]
        [Tooltip("Whoever stands this near it with free hands (m) for this long (s) takes it: from a fire, and off the ground or in the court while it is fought on.")]
        [Min(0.1f)] public float TakeReach = 1.35f;
        [Min(0f)] public float TakeTime = 0.7f;
        [Min(0f)] public float TakeTimeQuick = 0.26f;

        [Tooltip("The same for a second lantern on its hook (s).")]
        [Min(0f)] public float SpareTime = 0.55f;

        [Tooltip("Whoever let go of it can't take it again for so long (s).")]
        [Min(0f)] public float RestTime = 0.9f;

        [Tooltip("The share of their speed that is left to whoever carries it.")]
        [Range(0.1f, 1f)] public float CarrySpeed = 0.82f;

        [Tooltip("The same while they are in the air: the gap in the boards has to stay too wide for the light.")]
        [Range(0.1f, 1f)] public float CarryJump = 0.62f;

        [Tooltip("The same in the drowned court, on the ground and in the air.")]
        [Range(0.1f, 1f)] public float CarrySpeedFight = 0.95f;

        [Header("Throwing it")]
        [Tooltip("How far (m), how fast (m/s) and how high above a straight line (m) it flies.")]
        [Min(0f)] public float ThrowReach = 8f;
        [Min(0.1f)] public float ThrowSpeed = 11f;
        [Min(0f)] public float ThrowHeight = 1.5f;

        [Tooltip("A partner this near its way catches it (m).")]
        [Min(0f)] public float CatchReach = 1.7f;

        [Tooltip("Thrown within this angle of a partner (degrees) and no further off than that (m), it goes to them.")]
        [Range(0f, 180f)] public float AimAngle = 38f;
        [Min(0f)] public float AimReach = 10.5f;

        [Header("Keeping it alight")]
        [Tooltip("It burns so long on the ground (s).")]
        [Min(0f)] public float BurnTime = 6f;
        [Min(0f)] public float BurnTimeAlone = 13f;

        [Tooltip("With three or four players it burns so long in the same hands (s); then it goes out. Only somebody who hasn't had it since the last fire, or since it last went round, makes it burn well again.")]
        [Min(0f)] public float HandTime = 9f;

        [Tooltip("So many touches of a Snuffwing put it out, no two of them closer together than that (s).")]
        [Min(1)] public int Touches = 2;
        [Min(1)] public int TouchesAlone = 3;
        [Min(0f)] public float TouchRest = 1f;

        [Tooltip("Once out, it burns again at the last beacon after so long (s).")]
        [Min(0f)] public float OutTime = 1.4f;

        [Header("What it does")]
        [Tooltip("It lights a beacon, and sets dry reeds on fire, from this near (m).")]
        [Min(0f)] public float LightReach = 2.5f;
        [Min(0f)] public float ReedReach = 2.6f;

        [Tooltip("Reeds are gone after so long (s).")]
        [Min(0.1f)] public float ReedTime = 1.6f;

        [Header("Water")]
        [Tooltip("Someone has to stay this near a wheel (m) for so long (s).")]
        [Min(0.1f)] public float WheelReach = 1.8f;
        [Min(0.1f)] public float WheelTime = 3f;

        [Tooltip("With three or four players it takes so many of them to turn one. A single one keeps it where it is.")]
        [Min(1)] public int WheelHands = 2;

        [Tooltip("Left alone, a wheel holds for so long before it runs back (s). Two players can't be at both: the camera keeps them together.")]
        [Min(0f)] public float WheelHold = 8f;
        [Min(0f)] public float WheelHoldAlone = 16f;

        [Tooltip("The water takes so long from low to high (s).")]
        [Min(0.1f)] public float RiseTime = 9f;

        [Tooltip("Deeper than this it takes whoever is in it (m).")]
        [Min(0f)] public float WadeDepth = 0.75f;

        [Tooltip("Once the water is up it takes them from this depth on (m), except where the old roads run down into it: what lies under it is no floor for the feet.")]
        [Min(0f)] public float SwimDepth = 0.22f;

        [Tooltip("Firm ground reaches at least this far round whoever stands on it (m).")]
        [Min(0f)] public float FirmReach = 0.6f;

        [Tooltip("A float dips so far under whoever stands on it (m), and goes down after so long (s); 0: it never does.")]
        [Min(0f)] public float FloatDip = 0.16f;

        [Header("One alone")]
        [Tooltip("Share of all this damage that somebody playing alone takes.")]
        [Range(0f, 1f)] public float AloneDamage = 0.7f;
    }
}
