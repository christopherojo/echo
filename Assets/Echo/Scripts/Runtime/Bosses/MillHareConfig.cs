using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The Mill Hare's numbers (docs/gameplay/opening/CLAUDE_NEXT.md, Art/Blender/OrchardCrossing/MillRun).</summary>
    [CreateAssetMenu(menuName = "Echo/Mill Hare Config")]
    public sealed class MillHareConfig : ScriptableObject
    {
        [Header("Body")]
        [Min(1f)] public float MaxHealth = 240f;

        [Header("Arena")]
        [Tooltip("Court radius (m) round its centre.")]
        [Min(1f)] public float ArenaRadius = 9.1f;

        [Tooltip("Landings are kept this far inside the court edge (m), so the whole warning is on the floor.")]
        [Min(0f)] public float ArenaMargin = 1.6f;

        [Header("Leap (Idle, Tell, Leap, Recover takes at 30 fps)")]
        [Tooltip("Idle before each Tell (s): the Hare picks a player.")]
        [Min(0f)] public float IdlePause = 0.6f;

        [Tooltip("Tell (s): the marker appears at once and follows the target until the lock.")]
        [Min(0.1f)] public float TellDuration = 30f / 30f;

        [Tooltip("When the landing point locks (s into the Tell): the ears have folded.")]
        [Min(0f)] public float LockTime = 21f / 30f;

        [Tooltip("Flight time (s); launch is at the end of the Tell.")]
        [Min(0.1f)] public float LeapDuration = 24f / 30f;

        [Min(0f)] public float LeapHeight = 2.4f;

        [Tooltip("Safe window after touchdown (s) before anything else is chosen.")]
        [Min(0f)] public float RecoverDuration = 44f / 30f;

        [Tooltip("Warning and hit radius (m): always the same.")]
        [Min(0.1f)] public float LandingRadius = 2.6f;

        [Min(0f)] public float LandingDamage = 20f;
        [Min(0f)] public float LandingKnockback = 6f;

        [Header("Back kick")]
        [Min(0f)] public float KickRange = 2.8f;

        [Tooltip("Half the rear cone (degrees): 45 is a 90-degree cone straight behind.")]
        [Range(0f, 180f)] public float KickHalfAngle = 45f;

        [Min(0.1f)] public float KickDuration = 54f / 30f;

        [Tooltip("When the kick lands (s into the take).")]
        [Min(0f)] public float KickHitTime = 22f / 30f;

        [Min(0f)] public float KickDamage = 16f;
        [Min(0f)] public float KickKnockback = 8f;

        [Header("Echo landing (below half health)")]
        [Tooltip("Every this many leaps below half health leaves an echo at touchdown.")]
        [Min(1)] public int EchoEvery = 2;

        [Tooltip("The echo repeats the impact this long after touchdown (s).")]
        [Min(0f)] public float EchoDelay = 0.9f;

        [Tooltip("Extra recovery after a leap that leaves an echo (s), so players can come back and attack.")]
        [Min(0f)] public float EchoRecoveryBonus = 0.9f;

        [Min(0f)] public float EchoDamage = 20f;

        [Header("Defeat")]
        [Min(0f)] public float DefeatDuration = 50f / 30f;

        [Tooltip("The crown shard appears this long after defeat (s).")]
        [Min(0f)] public float ShardDelay = 1f;

        [Tooltip("How close a player must come to take the shard (m).")]
        [Min(0.1f)] public float ShardPickupRadius = 1.3f;
    }
}
