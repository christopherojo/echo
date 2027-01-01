using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The Mirror Ray's numbers. Lengths in metres, times in seconds.</summary>
    [CreateAssetMenu(menuName = "Echo/Mirror Ray Config", fileName = "MirrorRay")]
    public sealed class MirrorRayConfig : ScriptableObject
    {
        [Header("The relays on its flanks")]
        [Tooltip("What both relays hold together against one player.")]
        [Min(1f)] public float MaxCharge = 320f;

        [Tooltip("Added for a second player.")]
        [Min(0f)] public float PartnerCharge = 560f;

        [Tooltip("One relay takes this much in one opening, then its lid falls shut: with two players both flanks are needed.")]
        [Min(1f)] public float RelayRoom = 105f;
        [Min(1f)] public float RelayRoomTogether = 85f;

        [Tooltip("With three or more who stand a rake opens both relays, so that there is room for all of them. Each then takes this share of what it usually does.")]
        [Range(0f, 1f)] public float RakeRoomMany = 0.6f;

        [Tooltip("What is left of its charge when it begins to rake twice, and when it hurries.")]
        public float[] Stages = { 0.6f, 0.3f };

        [Header("Gliding, between attacks")]
        [Min(0f)] public float GlideSpeed = 9f;
        [Min(0f)] public float GlideHeight = 2.7f;
        [Min(0f)] public float TurnSpeed = 115f;

        [Tooltip("It glides at least this long, whole and nearly spent.")]
        [Min(0f)] public float GlideTime = 1f;
        [Min(0f)] public float GlideTimeLate = 0.4f;

        [Tooltip("After this long it attacks from wherever it is.")]
        [Min(0f)] public float GlideMost = 2.8f;

        [Tooltip("How often it comes at once for somebody who begins to drink where it has room for a run at them (share). The run has its whole warning.")]
        [Range(0f, 1f)] public float DrinkAnswer = 0.5f;

        [Header("Rake: one wing low past its target")]
        [Tooltip("From the banking to the strike.")]
        [Min(0f)] public float RakeTell = 0.9f;

        [Tooltip("The second of two.")]
        [Min(0f)] public float SecondTell = 0.95f;

        [Tooltip("From its second part on so many of its rakes (share) are held back so much longer (s), the wing raised higher still.")]
        [Range(0f, 1f)] public float RakeHeld = 0.25f;
        [Min(0f)] public float RakeHold = 0.4f;

        [Tooltip("So long before a strike it stops aiming.")]
        [Min(0f)] public float AimLock = 0.28f;
        [Min(0.1f)] public float RakeSpeed = 18f;

        [Tooltip("It ends about this far past its target.")]
        [Min(0f)] public float RakeBeyond = 4.5f;

        [Tooltip("Where along the wing it wants to catch its target, from the middle of its body.")]
        [Min(0f)] public float RakeAim = 4.3f;

        [Tooltip("How far out the low wing reaches.")]
        [Min(0f)] public float RakeReach = 7.1f;
        [Min(0f)] public float RakeHalfDepth = 0.75f;

        [Tooltip("Feet this high clear the wing: even a short hop does, at the right moment.")]
        [Min(0f)] public float RakeHeight = 0.62f;
        [Min(0f)] public float RakeDamage = 24f;
        [Min(0f)] public float RakeKnockback = 13f;

        [Tooltip("The scraped relay stays open this long.")]
        [Min(0f)] public float RakeOpen = 2.5f;

        [Tooltip("So many of its wing's blows have to be parried, by one or by both, until one brings it down. The others only take the blow away: it flies on (N305).")]
        [Min(1)] public int ParriesToCrash = 2;

        [Tooltip("Then both relays stay open this long.")]
        [Min(0f)] public float CrashOpen = 4f;

        [Tooltip("Brought down by echoes against one player, a relay takes so much of its usual room: an opening costs no more than about a third of the charge.")]
        [Range(0f, 1f)] public float StrainRoomAlone = 0.5f;

        [Header("Breach: down into the water and up under its target")]
        [Min(0f)] public float DiveTime = 0.55f;

        [Tooltip("Under water it follows this fast, toward where its target will be so much later.")]
        [Min(0f)] public float UnderSpeed = 7.4f;
        [Min(0f)] public float UnderLead = 0.32f;
        [Min(0f)] public float UnderLeast = 1.1f;
        [Min(0f)] public float UnderMost = 2.4f;

        [Tooltip("The water swells this long before it bursts out; it follows no more.")]
        [Min(0f)] public float SwellTime = 0.48f;
        [Min(0f)] public float BurstRadius = 2.7f;

        [Tooltip("In the air this long, and this far.")]
        [Min(0.1f)] public float BreachTime = 0.95f;
        [Min(0f)] public float BreachDistance = 3.4f;
        [Min(0f)] public float BreachHeight = 3.6f;
        [Min(0f)] public float LandRadius = 3f;
        [Min(0f)] public float BreachDamage = 28f;
        [Min(0f)] public float BreachKnockback = 12f;
        [Min(0f)] public float BreachOpen = 2.5f;

        [Header("Plunge: so deep that nothing shows of it, then out of the water and down on a place it chooses only up there (N308)")]
        [Tooltip("Nothing at all is to be seen of it for so long, least and most, never twice about the same (s).")]
        public Vector2 PlungeDeep = new Vector2(0.5f, 1.6f);

        [Tooltip("It bursts out about so far from whom it is after (m), and is at the top of its leap after so long (s), so high (m).")]
        [Min(0f)] public float PlungeFrom = 6.5f;
        [Min(0.05f)] public float PlungeUp = 0.28f;
        [Min(0f)] public float PlungeHigh = 4.2f;

        [Tooltip("Only there it chooses its place, and is down on it after so long (s): its shadow grows there. A roll begun in time carries just out of its reach (m).")]
        [Range(0.35f, 0.8f)] public float PlungeFalls = 0.5f;
        [Min(0f)] public float PlungeRadius = 2.5f;

        [Tooltip("How often it comes down where somebody is about to be, where they are, and somewhere else round them (weights). The kind it chose last counts half.")]
        [Min(0f)] public float PlungeAhead = 0.4f;
        [Min(0f)] public float PlungeHere = 0.35f;
        [Min(0f)] public float PlungeAside = 0.25f;

        [Tooltip("Ahead: where they will be in so long (s), or so far from it for somebody who stands still (m). Aside: between so far and so far from them (m).")]
        [Min(0f)] public float PlungeLead = 0.42f;
        [Min(0f)] public float PlungeStep = 2.3f;
        public Vector2 PlungeOff = new Vector2(2.8f, 5f);

        [Tooltip("The water heaps up round it for so long before its ring runs out (s): whoever has just rolled out of its way is on their feet by then.")]
        [Min(0f)] public float PlungeHeap = 0.35f;

        [Tooltip("How often it goes down again at once instead of lying there, whole and after each of its stages (share). The second time is for the other one.")]
        public float[] PlungeAgain = { 0f, 0.5f, 0.85f };

        [Header("Skip: across the whole pool through whoever keeps to its edge")]
        [Min(0f)] public float SkipTell = 1f;
        [Min(0.1f)] public float SkipSpeed = 16f;

        [Tooltip("It touches the water about this often.")]
        [Min(1f)] public float SkipStep = 5.6f;
        [Min(0f)] public float SkipHalfWidth = 2f;
        [Min(0f)] public float SkipDamage = 28f;
        [Min(0f)] public float SkipKnockback = 15f;
        [Min(0f)] public float SkipOpen = 2.4f;

        [Tooltip("A player this long at the pool's edge draws it.")]
        [Min(0f)] public float CampTime = 3f;

        [Tooltip("With three or more who stand it sets off where it goes over a second one on its way, if it has so much room there (m).")]
        [Min(0f)] public float ThroughRoom = 11f;

        [Header("Tail: for whoever stays behind it")]
        [Min(0f)] public float LashTell = 0.5f;
        [Min(0.05f)] public float LashTime = 0.34f;
        [Min(0f)] public float LashRest = 0.3f;

        [Tooltip("It strikes whoever is so near to the middle of the tail as that is drawn, all along it (m): half a player and half the tail.")]
        [Min(0f)] public float LashWide = 0.65f;

        [Tooltip("To either side of straight behind (degrees). Its body turns with it.")]
        [Range(0f, 170f)] public float LashAngle = 115f;
        [Min(0f)] public float LashHeight = 0.6f;
        [Min(0f)] public float LashDamage = 18f;
        [Min(0f)] public float LashKnockback = 11f;

        [Tooltip("With three or more who stand its tail also comes round once while it lies open: it draws back so long after it has come to rest (s).")]
        [Min(0f)] public float SweepAfter = 0.8f;

        [Tooltip("And swings this far to either side (degrees): its body lies still then, and its end has to get round to those at the relays.")]
        [Range(0f, 170f)] public float SweepAngle = 150f;

        [Header("Slap: both wings on the water, once its relays have given all they could, or for whoever lingers at its flanks")]
        [Tooltip("Its wings go up this long before.")]
        [Min(0f)] public float SlapTell = 0.55f;
        [Min(0f)] public float SlapRest = 0.2f;

        [Tooltip("A straight wave runs out to its left and one to its right, as far as the ring of a skip: half as long as this to either side (m) of a line so far behind its middle (m). The relays lie there.")]
        [Min(0f)] public float SlapHalf = 3f;
        [Min(0f)] public float SlapBack = 1f;

        [Header("Several attacks in a row; how many is in BossChains (N351)")]
        [Tooltip("For a rake or a skip it wants this much room between itself and whom that is for: nearer, it slides back first (m).")]
        [Min(0f)] public float RowRoom = 6.5f;

        [Tooltip("If it doesn't get to its next attack within so long, it dives instead, or lies down (s).")]
        [Min(0f)] public float RowMost = 1f;

        [Tooltip("How often a rake, a skip, a breach and its tail come next, as far as they fit (weights). What it did last counts half, and not at all after twice; its tail never comes twice running.")]
        [Min(0f)] public float RowRake = 0.4f;
        [Min(0f)] public float RowSkip = 0.2f;
        [Min(0f)] public float RowBreach = 0.2f;
        [Min(0f)] public float RowTail = 0.4f;

        [Header("Waves: rings where its body comes down, straight fronts from its wings")]
        [Min(0.1f)] public float WaveSpeed = 7.5f;
        [Min(0f)] public float WaveHalfWidth = 0.3f;

        [Tooltip("Feet this high are clear of them: a jump, or a shelf of salt.")]
        [Min(0f)] public float WaveHeight = 0.45f;

        [Tooltip("How far the ring of a breach runs, and those of its skips.")]
        [Min(0f)] public float WaveReach = 26f;
        [Min(0f)] public float RippleReach = 7f;

        [Tooltip("The low wing of a rake touches the water this long after it sets off (s) ...")]
        [Min(0f)] public float DipTime = 0.16f;

        [Tooltip("... the water heaps up there for so long (s): with less, the wave comes before anyone is down from their jump over the wing ...")]
        [Min(0.01f)] public float DipRise = 0.45f;

        [Tooltip("... and one straight wave runs on along its flight, this fast (m/s) ...")]
        [Min(0.1f)] public float DipSpeed = 6.5f;

        [Tooltip("... this far (m) ...")]
        [Min(0f)] public float DipReach = 15f;

        [Tooltip("... and this far to either side of where the wing dipped (m): as wide as the wing cuts.")]
        [Min(0f)] public float DipHalf = 2.9f;
        [Min(0f)] public float WaveDamage = 12f;
        [Min(0f)] public float WaveKnockback = 8f;

        [Header("Its reflection, which repeats its last attack from the other side")]
        [Tooltip("From this much charge left, against one player and against two. Never above the first of its stages: it belongs to the second part (N308).")]
        [Range(0f, 1f)] public float EchoFrom = 0.5f;
        [Range(0f, 1f)] public float EchoFromTogether = 0.6f;

        [Tooltip("Against two, from here on it strikes almost together with it.")]
        [Range(0f, 1f)] public float TogetherFrom = 0.45f;

        [Tooltip("It rises for this long before it strikes.")]
        [Min(0f)] public float EchoTell = 1.15f;

        [Tooltip("Its blows, as a share of the Ray's own.")]
        [Min(0f)] public float EchoDamage = 0.75f;

        [Header("A player's own echo stirs the water too")]
        [Tooltip("So often while it moves or stands there (s), and after so much of its way (m).")]
        [Min(0.05f)] public float WadeEvery = 0.7f;
        [Min(0.1f)] public float WadeStride = 2.2f;

        [Tooltip("How far these rings run. They hurt nobody: they draw the Ray, and break its reflection.")]
        [Min(0f)] public float WadeReach = 8f;

        [Tooltip("It lies open this long after it has come up under an echo's waves instead of a player.")]
        [Min(0f)] public float LureOpen = 3.3f;

        [Header("Its body")]
        [Tooltip("While it is down nobody can stand closer to its middle line, from its rear to its brow.")]
        [Min(0f)] public float BodyRadius = 1.25f;
        [Min(0f)] public float BodyFront = 3.4f;
        [Min(0f)] public float BodyBack = 3f;

        [Tooltip("0: no gold sign on its low wing and its tail. Anything else: the usual one, whose times are the same everywhere.")]
        [Min(0f)] public float ParryCueTime = 0.5f;

        [Header("Its end")]
        [Tooltip("When its charge is spent it drops onto the water in this time (s).")]
        [Min(0.05f)] public float FallTime = 0.65f;

        [Tooltip("And bursts into pieces so long after its last blow (s).")]
        [Min(0.1f)] public float BurstTime = 1.7f;
    }
}
