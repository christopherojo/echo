using UnityEngine;

namespace Echo.Capital
{
    /// <summary>The Old Capital: what its three roots hold on to, and how the last choice is made.</summary>
    [CreateAssetMenu(menuName = "Echo/Capital Config", fileName = "OldCapital")]
    public sealed class CapitalConfig : ScriptableObject
    {
        [Header("The isle")]
        [Tooltip("How high it hangs above its place: at first, and after each root (m). It comes down a step in so long (s).")]
        public float[] Hangs = { 36f, 24f, 12f, 0f };
        [Min(0.1f)] public float SinkTime = 6f;

        [Header("The scales")]
        [Tooltip("What somebody weighs: a player, an ordinary guest, a heavy one.")]
        [Min(0f)] public float PlayerWeight = 1f;
        [Min(0f)] public float GuestWeight = 1f;
        [Min(0f)] public float HeavyWeight = 2f;

        [Tooltip("A pan rises this much for each point the other one is heavier (m), at most so far (m), this fast (m/s).")]
        [Min(0f)] public float RisePerWeight = 1f;
        [Min(0f)] public float MostRise = 3f;
        [Min(0.1f)] public float PanSpeed = 0.9f;

        [Tooltip("The knot behind a pan is within reach once the pan has risen so far; alone, so far (m). It has so many strands.")]
        [Min(0f)] public float KnotRise = 1.85f;
        [Min(0f)] public float KnotRiseAlone = 0.85f;
        [Min(1)] public int Strands = 6;

        [Header("The runner on the round bridge")]
        [Tooltip("How fast it runs, and while the bell rings (m/s). A player runs 7.")]
        [Min(0.1f)] public float RunnerSpeed = 7.5f;
        [Min(0.1f)] public float RunnerSpeedInBell = 9f;

        [Tooltip("It turns round for somebody this near ahead of it, and goes easy once everybody is this far away (m along the ring).")]
        [Min(0.1f)] public float ShyOf = 6.5f;
        [Min(0.1f)] public float AtEase = 15f;
        [Min(0f)] public float EasySpeed = 2.4f;

        [Tooltip("With somebody this near on both sides it stands at bay (m).")]
        [Min(0.1f)] public float BayReach = 4.6f;

        [Tooltip("At bay it draws back for so long before it strikes, stays open so long after it (s), and the blow costs so much.")]
        [Min(0.05f)] public float BayTime = 0.8f;
        [Min(0.05f)] public float OpenTime = 1.1f;
        [Min(0f)] public float RunnerDamage = 14f;

        [Tooltip("Caught, it reels so long (s), and then leaps so far over them (m along the ring) in so long (s).")]
        [Min(0f)] public float ReelTime = 1.3f;
        [Min(0f)] public float LeapFar = 9f;
        [Min(0.05f)] public float LeapTime = 0.75f;
        [Min(1)] public int Coils = 3;

        [Tooltip("From the second time on it leaps over whoever has stood still for so long (s).")]
        [Min(0f)] public float TooStill = 0.7f;

        [Tooltip("Alone, it stops for breath every so often, for so long (s).")]
        [Min(0.1f)] public float BreathEvery = 7f;
        [Min(0f)] public float BreathTime = 1.7f;

        [Header("The hand")]
        [Tooltip("Blows until a pillar in the water falls, and until the ring under its finger breaks. A finger needs so long to curl up (s).")]
        [Min(1)] public int PillarBlows = 4;
        [Min(1)] public int RingBlows = 3;
        [Min(0f)] public float FingerTime = 1.6f;

        [Tooltip("Whoever is in the water comes up again after standing in the well for so long (s). Just passing through it, they stay down.")]
        [Min(0f)] public float TurnTime = 1.1f;

        [Header("The hall")]
        [Tooltip("How near the camera comes while the double fights here, and while the Keeper does (m). It draws back by itself when they spread out.")]
        [Min(1f)] public float DoubleNear = 14.5f;
        [Min(1f)] public float KeeperNear = 16f;

        [Tooltip("From the end of the first fight until the second one can begin (s).")]
        [Min(0f)] public float Breath = 3f;

        [Tooltip("The crown lies before the Keeper for so long, and takes so long to its stand between the throne and the tree (s).")]
        [Min(0f)] public float CrownLies = 1.8f;
        [Min(0.1f)] public float CrownFlies = 2.8f;

        [Header("The choice")]
        [Tooltip("Whoever stands on a side for so long has chosen it (s).")]
        [Min(0.1f)] public float ChoiceTime = 2f;

        [Tooltip("In the duel a blow costs the other one this share of what it would cost an enemy, and pushes so hard (m/s). A parried one costs whoever struck it so much.")]
        [Range(0f, 1f)] public float DuelShare = 0.4f;
        [Min(0f)] public float DuelPush = 5f;
        [Min(0f)] public float DuelParryDamage = 6f;

        [Tooltip("The loser gets up again after so long (s). From the decision, or from there, it is so long until the last page (s).")]
        [Min(0f)] public float DuelRise = 1.8f;
        [Min(0f)] public float EndAfter = 2f;
    }
}
