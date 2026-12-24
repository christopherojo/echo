using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The two Hounds of the Lost Valley (docs/design/levels/lost-valley.md). Lengths in metres, times in seconds.</summary>
    [CreateAssetMenu(menuName = "Echo/Valley Hounds Config", fileName = "ValleyHounds")]
    public sealed class HoundsConfig : ScriptableObject
    {
        [Header("Health, each of them")]
        [Min(1f)] public float MaxHealth = 300f;

        [Tooltip("Added to each for a second player.")]
        [Min(0f)] public float PartnerHealth = 260f;

        [Tooltip("Woken by the other, it is up again with this share of its health.")]
        [Range(0.05f, 1f)] public float WakeHealth = 0.45f;

        [Header("Against one player")]
        [Tooltip("Their blows do this share of their damage.")]
        [Range(0f, 1f)] public float AloneDamage = 0.7f;

        [Header("Where a blow counts: the open ribs in each flank")]
        [Tooltip("This far from straight aside at most (degrees); front and back are plated and only ring.")]
        [Range(0f, 90f)] public float FlankAngle = 50f;
        [Min(0f)] public float FlankShare = 0.65f;

        [Tooltip("While the flank is wide open: a run that carries it past, a leap's landing, a reel, a tug.")]
        [Min(0f)] public float WideShare = 1.4f;

        [Header("The entrance")]
        [Tooltip("The second leaps in so long after the first; then both run round the party once, so far from it, in so long.")]
        [Min(0f)] public float ArriveGap = 0.6f;
        [Min(0.2f)] public float ArriveLeap = 1.2f;
        [Min(1f)] public float CircleReach = 6.5f;
        [Min(0.5f)] public float CircleTime = 2.6f;

        [Tooltip("They lie this far from the party, and rise once somebody moves this far, or after so long anyway.")]
        [Min(1f)] public float LieReach = 6f;
        [Min(0.05f)] public float RiseStep = 0.6f;
        [Min(0f)] public float LieMost = 9f;
        [Min(0.1f)] public float RiseTime = 1.3f;

        [Header("Between attacks")]
        [Min(0f)] public float TrotSpeed = 5.2f;
        [Min(0f)] public float RunSpeed = 11f;
        [Min(0f)] public float TurnSpeed = 360f;

        [Tooltip("Each keeps about this far from its player while it waits for its turn.")]
        [Min(0.5f)] public float StalkReach = 4.2f;

        [Tooltip("Between two attacks of the pair, together and alone (s).")]
        [Min(0f)] public float PairEvery = 5.5f;
        [Min(0f)] public float PairEveryAlone = 7f;

        [Header("Bite: a snap from close by")]
        [Min(0.1f)] public float BiteReach = 2.1f;
        [Min(0.1f)] public float BiteTime = 1.2f;
        [Min(0f)] public float BiteHit = 0.53f;
        [Range(0f, 180f)] public float BiteAngle = 70f;
        [Min(0f)] public float BiteDamage = 12f;
        [Min(0f)] public float BiteKnockback = 7f;

        [Tooltip("A bite is ready again so long after the last one (s).")]
        [Min(0f)] public float BiteRest = 2.4f;

        [Header("Tug: it creeps up low, takes a player by the cloak and drags them")]
        [Min(0f)] public float CreepSpeed = 2.2f;
        [Min(0.5f)] public float CreepMost = 4f;
        [Min(0.1f)] public float GrabReach = 1.9f;
        [Min(0.1f)] public float GrabTime = 0.67f;
        [Min(0f)] public float GrabHit = 0.37f;
        [Min(0f)] public float GrabDamage = 4f;

        [Tooltip("It lets go by itself after so long (attacks let go of you, D62); it drags at this speed and takes this much a second.")]
        [Min(0.1f)] public float TugTime = 2.4f;
        [Min(0f)] public float TugSpeed = 2.6f;
        [Min(0f)] public float TugDamage = 7f;
        [Min(0.1f)] public float LetGoTime = 0.6f;

        [Tooltip("Between two tugs (s).")]
        [Min(0f)] public float TugRest = 9f;

        [Header("Herding: both run round you in a ring that closes")]
        [Min(1f)] public float HerdFrom = 7.5f;
        [Min(0.3f)] public float HerdTo = 1.4f;
        [Min(0.1f)] public float HerdSet = 1.1f;
        [Min(0.5f)] public float HerdTime = 2.8f;

        [Tooltip("How far round each runs in that time (turns).")]
        [Min(0.1f)] public float HerdTurns = 0.9f;
        [Min(0.1f)] public float BodyReach = 1.15f;
        [Min(0f)] public float HerdDamage = 14f;
        [Min(0f)] public float HerdKnockback = 9f;

        [Header("Crossing: both cut through from two sides at once")]
        [Min(1f)] public float CrossFrom = 6.5f;
        [Min(0.1f)] public float CrossSet = 1.4f;
        [Min(0.1f)] public float CrossTell = 0.9f;
        [Min(1f)] public float CrossSpeed = 15f;
        [Min(0f)] public float CrossDamage = 16f;
        [Min(0f)] public float CrossKnockback = 10f;

        [Tooltip("They skid to a stop after it, flanks wide open, for so long.")]
        [Min(0f)] public float CrossOpen = 1.2f;

        [Header("Over the back: one ducks, the other leaps off it")]
        [Min(0.1f)] public float DuckTime = 1.1f;
        [Min(0.1f)] public float LeapTime = 1.2f;
        [Min(0f)] public float LeapHeight = 3.2f;
        [Min(0.3f)] public float LandReach = 2.4f;
        [Min(0f)] public float LandDamage = 18f;
        [Min(0f)] public float LandKnockback = 9f;
        [Min(0f)] public float LandOpen = 1.5f;

        [Header("From behind: whoever stays with one has the other in their back")]
        [Tooltip("So many blows on one in a row, with none on the other, and the other comes from behind.")]
        [Min(1)] public int FocusHits = 4;
        [Min(0.1f)] public float FocusWindow = 5f;
        [Min(0.3f)] public float BehindReach = 2.6f;
        [Min(0.1f)] public float PounceTime = 1f;
        [Min(0f)] public float PounceHit = 0.63f;
        [Min(0f)] public float PounceReach = 2.2f;
        [Min(0f)] public float PounceDamage = 14f;
        [Min(0f)] public float PounceKnockback = 9f;
        [Min(0f)] public float RushMost = 2.2f;

        [Header("A reel: a parried grab, a broken guard")]
        [Min(0.1f)] public float ReelTime = 1.7f;

        [Header("Down, and woken by the other")]
        [Min(0.1f)] public float DownTime = 1.2f;

        [Tooltip("The one standing wakes the fallen one in so long, beside it, with two players and alone.")]
        [Min(0.1f)] public float WakeTime = 4.5f;
        [Min(0.1f)] public float WakeTimeAlone = 7f;
        [Min(0.3f)] public float WatchReach = 1.6f;

        [Tooltip("So much damage on the one who watches breaks its guard; a blow on the fallen one's side sets the waking back by this share.")]
        [Min(1f)] public float GuardBreak = 40f;
        [Range(0f, 1f)] public float SideSetBack = 0.18f;
        [Min(0.1f)] public float WakeAnimTime = 1.5f;

        [Header("The howl, twice in the fight")]
        [Tooltip("At these shares of the health of both together.")]
        public float[] Howls = { 0.66f, 0.33f };
        [Min(0.1f)] public float HowlTime = 3f;

        [Tooltip("Afterwards only one of them is solid for so long: the dark one at night, the pale one by day.")]
        [Min(0f)] public float HowlSolo = 12f;

        [Header("The end")]
        [Tooltip("Both beaten, they walk to the pear tree at this speed and lie down.")]
        [Min(0.1f)] public float WalkSpeed = 1.5f;
        [Min(0f)] public float RestDelay = 1.6f;
    }
}
