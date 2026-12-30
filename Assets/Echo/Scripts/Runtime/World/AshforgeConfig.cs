using UnityEngine;

namespace Echo.World
{
    /// <summary>Ashforge's works: the slag and its valves, the casting ladle, the presses, the new gear's way and the hoist.</summary>
    [CreateAssetMenu(menuName = "Echo/Ashforge Config", fileName = "Ashforge")]
    public sealed class AshforgeConfig : ScriptableObject
    {
        [Header("Slag")]
        [Tooltip("Standing this near a valve holds it open (m).")]
        [Min(0.1f)] public float ValveReach = 1.7f;

        [Tooltip("With the quay's water on: once nobody holds a valve, the channels beside it stay cold this long (s). Two have to leapfrog, one has to run.")]
        [Min(0f)] public float HoldTogether = 2.6f;
        [Min(0f)] public float HoldAlone = 5f;

        [Tooltip("Without it a valve only spits: a channel turns hard for so long, too short for anybody to cross, and then not again for so long (s).")]
        [Min(0f)] public float SpitTime = 0.4f;
        [Min(0f)] public float SpitRest = 1.3f;

        [Tooltip("The last part of that, in which a channel glows and gives (s).")]
        [Min(0f)] public float ThawTime = 0.9f;

        [Tooltip("Firm ground reaches at least this far round whoever stands on it (m).")]
        [Min(0f)] public float FirmReach = 0.7f;

        [Header("Columns of metal in the lake")]
        [Tooltip("How high one climbs over the lake (m).")]
        [Min(0f)] public float ColumnHeight = 3.5f;

        [Tooltip("It rests this long between two climbs, against two and against one (s).")]
        [Min(0f)] public float ColumnRest = 3f;
        [Min(0f)] public float ColumnRestAlone = 5.5f;

        [Tooltip("Somebody has to be this near to where it can come down (m).")]
        [Min(0f)] public float ColumnReach = 9f;

        [Tooltip("It climbs for so long; its first drops fly for so long (s).")]
        [Min(0.1f)] public float ColumnSwell = 1.3f;
        [Min(0.05f)] public float ColumnDropFlight = 0.5f;

        [Tooltip("The first drops lie there this long before the rest comes down on them; the rest is in the air for so long of that (s).")]
        [Min(0.1f)] public float ColumnWarning = 1.3f;
        [Min(0.1f)] public float ColumnFlight = 0.6f;

        [Tooltip("What comes down reaches this far (m), and stays hot for so long (s). A channel is 3.5 m wide.")]
        [Min(0f)] public float SplashRadius = 1.2f;
        [Min(0f)] public float SplashHot = 2.4f;
        [Min(0f)] public float SplashDamage = 20f;
        [Min(0f)] public float SplashKnockback = 5f;

        [Tooltip("Every step into it while it is hot, and what it does to an enemy as it comes down.")]
        [Min(0f)] public float SplashBurn = 8f;
        [Min(0f)] public float SplashCrush = 30f;

        [Header("Side wheels")]
        [Tooltip("Someone has to stay at one this long (s).")]
        [Min(0.1f)] public float WheelTime = 2.4f;

        [Header("Ladle")]
        [Tooltip("How fast a blow sends it round (degrees a second).")]
        [Min(0f)] public float LightPush = 34f;
        [Min(0f)] public float HeavyPush = 82f;
        [Min(0f)] public float FastestSpin = 130f;

        [Tooltip("What it loses of its speed: a share each second, and a fixed part (degrees a second, each second).")]
        [Min(0f)] public float Friction = 0.42f;
        [Min(0f)] public float Drag = 7f;

        [Tooltip("Alone, both are this many times as strong.")]
        [Min(0f)] public float AloneBrake = 1.6f;

        [Tooltip("With three or four players: so many of them have the ladle and the guards to see to. Each of the others is wanted at a place of their own beside the tap, to hold it open while it runs, and then beside the right mould, to hold it still. Such a place is this wide (m), and lies this far inside the ring and this far from the next (m, degrees).")]
        [Min(1)] public int LadleHands = 2;
        [Min(0.1f)] public float HandReach = 1.25f;
        [Min(0f)] public float HandInside = 3.1f;
        [Min(0f)] public float HandApart = 32f;

        [Tooltip("Slower than this (degrees a second) and this near (degrees) to a place that wants it, it settles there (degrees a second).")]
        [Min(0f)] public float SettleSpeed = 17f;
        [Min(0f)] public float SettleAngle = 15f;

        [Tooltip("A mould of the wrong shape only takes it from this near (degrees).")]
        [Min(0f)] public float WrongAngle = 8f;
        [Min(0f)] public float SettlePull = 12f;

        [Tooltip("It hangs still this long before it pours (s).")]
        [Min(0f)] public float PourDelay = 0.8f;
        [Min(0.1f)] public float FillTime = 1.8f;
        [Min(0.1f)] public float PourTime = 1.6f;

        [Tooltip("So many ladles fill the mould.")]
        [Min(1)] public int Pours = 2;
        [Min(1)] public int PoursAlone = 2;

        [Tooltip("Going at least this fast it throws whoever is in its way (m/s).")]
        [Min(0f)] public float LadleBites = 3.2f;
        [Min(0f)] public float LadleRadius = 1.15f;
        [Min(0f)] public float LadleDamage = 14f;
        [Min(0f)] public float LadleKnockback = 11f;

        [Tooltip("What it does to an enemy.")]
        [Min(0f)] public float LadleCrush = 60f;

        [Header("Presses")]
        [Tooltip("From one blow to the next (s).")]
        [Min(0.5f)] public float PressPeriod = 3.3f;
        [Min(0.5f)] public float PressPeriodAlone = 4.2f;

        [Tooltip("It shivers, falls, rests and rises (s).")]
        [Min(0f)] public float PressShiver = 0.55f;
        [Min(0.01f)] public float PressFall = 0.16f;
        [Min(0f)] public float PressRest = 0.5f;
        [Min(0.01f)] public float PressRise = 0.8f;
        [Min(0f)] public float PressDamage = 38f;
        [Min(0f)] public float PressKnockback = 9f;

        [Header("The new gear")]
        [Tooltip("How fast it rolls (m/s), and how far it runs ahead of the party before it waits (m).")]
        [Min(0.1f)] public float GearSpeed = 6.5f;
        [Min(1f)] public float GearLead = 13f;

        [Tooltip("It lies in the bath this long (s).")]
        [Min(0f)] public float QuenchTime = 2.2f;

        [Tooltip("What it does to an enemy on its rail.")]
        [Min(0f)] public float GearDamage = 45f;

        [Header("Hoist")]
        [Tooltip("How fast it climbs (m/s), and what is left of that while enemies stand on it.")]
        [Min(0.1f)] public float HoistSpeed = 3.4f;
        [Range(0f, 1f)] public float CrowdedShare = 0.3f;

        [Tooltip("What is left of it with the smithy's counterweight.")]
        [Range(0f, 1f)] public float WeightedShare = 0.8f;

        [Tooltip("Never more enemies on it at once than this, alone and with two: the platform is small. The next one waits until there is room.")]
        [Min(1)] public int HoistMost = 2;
        [Min(1)] public int HoistMostForTwo = 4;

        [Tooltip("Between one who comes aboard and the next (s).")]
        [Min(0f)] public float HoistBoardsEvery = 0.9f;

        [Tooltip("It goes once everybody has stood on it this long (s).")]
        [Min(0f)] public float HoistHold = 0.8f;

        [Header("One alone")]
        [Tooltip("Share of all this damage that somebody playing alone takes.")]
        [Range(0f, 1f)] public float AloneDamage = 0.7f;
    }
}
