using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The Lantern Heron's numbers. Lengths in metres, times in seconds.</summary>
    [CreateAssetMenu(menuName = "Echo/Lantern Heron Config", fileName = "LanternHeron")]
    public sealed class HeronConfig : ScriptableObject
    {
        [Header("Health")]
        [Min(1f)] public float MaxHealth = 580f;

        [Tooltip("Added for a second player.")]
        [Min(0f)] public float PartnerHealth = 580f;

        [Tooltip("Below the first of these shares of its health the water repeats its strikes; after each it is quicker and strikes more often.")]
        public float[] Stages = { 0.62f, 0.3f };

        [Header("Against one player")]
        [Tooltip("Its blows do this share of their damage.")]
        [Range(0f, 1f)] public float AloneDamage = 0.8f;

        [Header("What a blow does to it")]
        [Tooltip("A blow on its stilts, from the ground (share). One from the air only rings.")]
        [Min(0f)] public float LegShare = 0.3f;

        [Tooltip("What a blow does while its bill is stuck.")]
        [Min(0f)] public float StuckShare = 1.35f;

        [Tooltip("After this much damage to its stilts it beats its wings at once.")]
        [Min(1f)] public float Temper = 48f;

        [Header("On its feet, between attacks")]
        [Min(0f)] public float WalkSpeed = 3.4f;
        [Min(0f)] public float TurnSpeed = 170f;

        [Tooltip("It walks about for this long, whole and nearly beaten.")]
        [Min(0f)] public float StalkTime = 0.9f;
        [Min(0f)] public float StalkTimeLate = 0.35f;

        [Tooltip("How far from its target it likes to walk.")]
        [Min(0f)] public float Round = 8f;

        [Header("Spear: at one player after the other")]
        [Tooltip("From its middle to where its bill meets the floor (Art/Blender/Claude/LanternHeron/reach.json).")]
        [Min(0f)] public float Reach = 7.99f;

        [Tooltip("Its light gathers for this long before the first strike of a round, and before each one after it.")]
        [Min(0f)] public float SpearWindup = 1.05f;
        [Min(0f)] public float SpearNext = 0.62f;

        [Tooltip("So much shorter after each of its stages (a factor).")]
        [Range(0.5f, 1f)] public float SpearQuicker = 0.92f;

        [Tooltip("The light follows whoever it is meant for this fast (m/s; a player runs 7), and stands still this long before the strike.")]
        [Min(0f)] public float LightSpeed = 4.6f;
        [Min(0f)] public float LightStands = 0.32f;

        [Tooltip("Whoever was this near to the light when it stopped, and is not struck, has answered the strike.")]
        [Min(0f)] public float CloseRadius = 0.95f;
        [Min(0f)] public float SpearRadius = 1.3f;
        [Min(0f)] public float SpearHeight = 3f;
        [Min(0f)] public float SpearDamage = 28f;
        [Min(0f)] public float SpearKnockback = 12f;

        [Tooltip("The bill stays in the floor this long before it goes on.")]
        [Min(0f)] public float SpearHold = 0.13f;

        [Tooltip("It strikes at everybody once, and against two so many times more; and more again after each of its stages, against two and against one.")]
        [Min(0)] public int ExtraStrikes = 1;
        [Min(0)] public int MoreStrikes = 1;
        [Min(0)] public int MoreStrikesAlone = 1;

        [Tooltip("A glint shows this long before its bill can be parried.")]
        [Min(0f)] public float ParryCueTime = 0.5f;

        [Header("Stuck")]
        [Tooltip("With no more strikes left unanswered than this, its bill sits fast in the floor for long; if only the last one was answered, not for long.")]
        [Min(0)] public int Misses = 1;
        [Min(0f)] public float StuckTime = 2.9f;
        [Min(0f)] public float StuckBriefly = 1.4f;

        [Header("The water repeats a strike, in the same place")]
        [Min(0f)] public float RepeatDelay = 0.9f;
        [Min(0f)] public float RepeatRadius = 1.25f;
        [Min(0f)] public float RepeatHeight = 2.4f;
        [Min(0f)] public float RepeatDamage = 16f;
        [Min(0f)] public float RepeatKnockback = 7f;

        [Tooltip("While it flies, or while a partner is down, the water strikes at everybody left, this long after the last time (s).")]
        [Min(0.1f)] public float WaterEvery = 1.1f;

        [Tooltip("Its bill comes free, and the water strikes there so long before (seconds of warning).")]
        [Min(0f)] public float FreedWarning = 0.7f;

        [Header("Buffet: for whoever stays under it")]
        [Min(0f)] public float UnderRange = 3.4f;
        [Min(0f)] public float UnderTime = 0.85f;
        [Min(0f)] public float BuffetReach = 5.4f;

        [Tooltip("Feet this high are clear of it.")]
        [Min(0f)] public float BuffetHeight = 1f;
        [Min(0f)] public float BuffetDamage = 16f;
        [Min(0f)] public float BuffetKnockback = 16f;

        [Header("Skim: across the court, one wing low over the water")]
        [Min(1f)] public float FlySpeed = 17f;
        [Min(1f)] public float SkimSpeed = 14.5f;

        [Tooltip("How high it flies between passes; over the court it comes down to the water.")]
        [Min(0f)] public float FlyHeight = 4f;

        [Tooltip("The low wing reaches from here to there beside its way.")]
        [Min(0f)] public float WingFrom = 0.9f;
        [Min(0f)] public float WingTo = 6.8f;

        [Tooltip("Feet this high are clear of the wing.")]
        [Min(0f)] public float WingHeight = 0.95f;
        [Min(0f)] public float WingDamage = 22f;
        [Min(0f)] public float WingKnockback = 15f;

        [Tooltip("So many times in one go, against one and against two; from its last stage on once more.")]
        [Min(1)] public int Passes = 1;
        [Min(1)] public int PassesTogether = 2;

        [Header("Dark: with every lantern out")]
        [Min(1)] public int DarkStrikes = 6;
        [Min(1)] public int DarkStrikesAlone = 4;
        [Min(0f)] public float DarkWindup = 0.66f;

        [Tooltip("So many answers while it is dark hold its bill.")]
        [Min(1)] public int DarkAnswers = 3;
        [Min(1)] public int DarkAnswersAlone = 2;

        [Tooltip("A lantern shows its light in the water this far round.")]
        [Min(0f)] public float LampReach = 10.5f;

        [Header("Its body")]
        [Tooltip("Nobody stands nearer than this to one of its feet.")]
        [Min(0f)] public float FootRadius = 0.5f;

        [Tooltip("Its middle stays this far from the court's edge while it is on its feet.")]
        [Min(0f)] public float EdgeKeep = 1.6f;
    }
}
