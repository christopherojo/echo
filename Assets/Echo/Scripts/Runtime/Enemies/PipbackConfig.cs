using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>The Pipback: a porcelain beetle that is a closed egg when it wants to be, and a ball when somebody hits it hard.</summary>
    [CreateAssetMenu(menuName = "Echo/Pipback Config", fileName = "Pipback")]
    public sealed class PipbackConfig : EnemyConfig
    {
        [Header("Trotting")]
        [Tooltip("Ground speed at which its walking take keeps pace (m/s).")]
        [Min(0.1f)] public float Stride = 1.72f;

        [Tooltip("It trots round whoever it is after at about this distance (m), at this speed (m/s), until it leaps.")]
        [Min(0f)] public float WaitDistance = 3.8f;
        [Min(0f)] public float CircleSpeed = 3f;

        [Tooltip("After a leap or an opening it waits this long before it may leap again (s); before its first, half as long.")]
        [Min(0f)] public float RestTime = 0.9f;

        [Header("Curled up")]
        [Tooltip("Somebody who starts a swing this near makes it curl up (m).")]
        [Min(0f)] public float CurlRadius = 2.3f;
        [Min(0.05f)] public float CurlTime = 0.3f;

        [Tooltip("It stays an egg this long (s), or only this long when it closes over an opening that is at its end.")]
        [Min(0f)] public float EggTime = 0.9f;
        [Min(0f)] public float ShortEggTime = 0.35f;
        [Min(0.05f)] public float UncurlTime = 0.45f;

        [Tooltip("Once it has unfolded, swings near it don't frighten it for this long (s).")]
        [Min(0f)] public float BoldTime = 1.8f;

        [Header("Knocked away")]
        [Tooltip("A heavy blow sends it off at this speed; each blow while it rolls adds so much, up to the last (m/s).")]
        [Min(0f)] public float RollSpeed = 11f;
        [Min(0f)] public float RollSpeedUp = 2.5f;
        [Min(0f)] public float TopRollSpeed = 16f;

        [Tooltip("It slows down by this much each second, and stops rolling at this speed (m/s).")]
        [Min(0.1f)] public float RollSlowing = 6.5f;
        [Min(0.1f)] public float RollEndSpeed = 2.5f;

        [Tooltip("The share of its speed that is left after a wall, and after another enemy.")]
        [Range(0f, 1f)] public float WallBounce = 0.8f;
        [Range(0f, 1f)] public float FoeBounce = 0.55f;

        [Tooltip("What it does to an enemy it rolls into. Knocked away it never hurts a player.")]
        [Min(0f)] public float RollDamage = 25f;

        [Tooltip("Afterwards it is dizzy and open (s).")]
        [Min(0f)] public float DizzyTime = 2f;

        [Header("Leap")]
        [Tooltip("It leaps at somebody no further off than this (m), at most so far (m).")]
        [Min(0f)] public float LeapRange = 5.6f;
        [Min(0f)] public float LeapDistance = 5f;

        [Tooltip("It gets up on its spring before (s), and stops turning this long before the leap (s).")]
        [Min(0f)] public float ReadyTime = 0.7f;
        [Min(0f)] public float ReadyLockTime = 0.2f;
        [Min(0.05f)] public float LeapTime = 0.53f;
        [Min(0f)] public float LeapDamage = 14f;
        [Min(0f)] public float LeapKnockbackSpeed = 6f;

        [Tooltip("Its point hits within this distance (m).")]
        [Min(0f)] public float PointRadius = 0.32f;

        [Tooltip("Its point glints gold this long before it gets to whoever it is after (s).")]
        [Min(0f)] public float ParryCueTime = 0.3f;

        [Tooltip("Every third time it comes down on its spring and leaps once more, after only this long (s).")]
        [Min(0f)] public float SecondReadyTime = 0.42f;

        [Header("Rolling at somebody")]
        [Tooltip("It rolls at somebody no further off than this (m).")]
        [Min(0f)] public float BowlRange = 7f;

        [Tooltip("It shuts, turns its side to them and rocks to and fro this long before (s).")]
        [Min(0.05f)] public float RockTime = 0.85f;

        [Tooltip("How fast it sets off (m/s) and how much it slows down each second. It comes off walls and rolls on.")]
        [Min(0.1f)] public float BowlSpeed = 9.5f;
        [Min(0.1f)] public float BowlSlowing = 4.5f;
        [Min(0f)] public float BowlDamage = 12f;
        [Min(0f)] public float BowlKnockbackSpeed = 7f;

        [Tooltip("When it has rolled out it is dizzy and open this long (s).")]
        [Min(0f)] public float BowlDizzyTime = 1.3f;

        [Header("Open")]
        [Tooltip("Its point sticks in the ground this long (s).")]
        [Min(0f)] public float StuckTime = 1.2f;

        [Tooltip("Parried out of the air it lies on its back this long (s); hit while it gets ready it has fallen over this long (s).")]
        [Min(0f)] public float OnItsBackTime = 2.6f;
        [Min(0f)] public float FallenOverTime = 1.8f;
    }
}
